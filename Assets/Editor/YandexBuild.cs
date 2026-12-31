using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class YandexBuild
{
    private const long MaxArchiveContentBytes = 100_000_000;

    internal static bool Packaging { get; private set; }

    public static void Build() => BuildPlayer(false);

    public static void Playtest() => BuildPlayer(true);

    private static void BuildPlayer(bool playtest)
    {
        string output = OutputDirectory(playtest);
        if (playtest != string.Equals(Path.GetFileName(output), "Playtest35", StringComparison.OrdinalIgnoreCase))
        {
            throw new BuildFailedException("Use Builds/Playtest35 only for YandexBuild.Playtest.");
        }
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled && scene.path != "Assets/Scenes/Tavern.unity")
            .Select(scene => scene.path).ToArray();
        if (scenes.Length == 0 || scenes[0] != "Assets/Scenes/Menu.unity")
        {
            throw new BuildFailedException("Menu must be the first enabled scene.");
        }

        string previousTemplate = PlayerSettings.WebGL.template;
        var previousCompression = PlayerSettings.WebGL.compressionFormat;
        bool previousFallback = PlayerSettings.WebGL.decompressionFallback;
        try
        {
            PlayerSettings.WebGL.template = "PROJECT:Yandex";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            Packaging = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                extraScriptingDefines = playtest ? new[] { "VIKING_PLAYTEST" } : Array.Empty<string>(),
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"WebGL build failed with {report.summary.totalErrors} errors.");
            }

            Package(output);
        }
        finally
        {
            Packaging = false;
            PlayerSettings.WebGL.template = previousTemplate;
            PlayerSettings.WebGL.compressionFormat = previousCompression;
            PlayerSettings.WebGL.decompressionFallback = previousFallback;
        }
    }

    private static string OutputDirectory(bool playtest)
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-buildOutput");
        string path = at >= 0 && at + 1 < args.Length ? args[at + 1] : playtest ? "Builds/Playtest35" : "Builds/Yandex";
        string output = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!Regex.IsMatch(Path.GetFileName(output), "^[A-Za-z0-9_-]+$"))
        {
            throw new BuildFailedException("Use an ASCII WebGL build folder name without spaces.");
        }

        return output;
    }

    private static void Package(string output)
    {
        string html = File.ReadAllText(Path.Combine(output, "index.html"));
        if (!html.Contains("platform.js") || !html.Contains("autoSyncPersistentDataPath") || html.Contains("{{{"))
        {
            throw new BuildFailedException("Yandex WebGL template was not processed.");
        }

        // Include only assets referenced by this build, excluding previous runs and Unity diagnostics.
        var files = Regex.Matches(html, "Build/[A-Za-z0-9_.-]+").Cast<Match>()
            .Select(match => match.Value).Distinct().ToList();
        if (files.Count != 4)
        {
            throw new BuildFailedException("Expected loader, data, framework and WebAssembly files.");
        }

        files.Add("index.html");
        files.Add("platform.js");
        long bytes = files.Sum(file => new FileInfo(Path.Combine(output, file)).Length);
        if (bytes > MaxArchiveContentBytes)
        {
            throw new BuildFailedException($"Unpacked archive exceeds 100 MB ({bytes} bytes).");
        }

        string destination = output + ".zip";
        string temporary = destination + ".tmp";
        using (var stream = File.Create(temporary))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (string file in files)
            {
                zip.CreateEntryFromFile(Path.Combine(output, file), file, System.IO.Compression.CompressionLevel.Optimal);
            }
        }

        if (File.Exists(destination))
        {
            File.Replace(temporary, destination, null);
        }
        else
        {
            File.Move(temporary, destination);
        }
        Debug.Log($"Yandex Games package: {destination} ({bytes} bytes before ZIP).");
    }
}

// Unity Performance Testing generates these two resources at order 0 even for non-test builds.
// Remove its temporary output before Unity serializes Resources into the public data file.
internal sealed class YandexReleaseResources : IPreprocessBuildWithReport
{
    public int callbackOrder => 10;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (!YandexBuild.Packaging || report.summary.platform != BuildTarget.WebGL) return;
        foreach (var name in new[] { "PerformanceTestRunInfo", "PerformanceTestRunSettings" })
        {
            string path = "Assets/Resources/" + name + ".json";
            if (!File.Exists(path)) continue;
            if (AssetDatabase.LoadMainAssetAtPath(path))
            {
                if (!AssetDatabase.DeleteAsset(path)) throw new BuildFailedException(path);
            }
            else File.Delete(path); // generated since the last asset refresh
        }
    }
}
