#requires -Version 7.0
param(
    [string]$Motion = (Join-Path $PSScriptRoot '../../../../../Assets/Resources/Saga/Motion/Motion.bytes')
)

$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../../../../..'
$file = Join-Path $root 'Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/BossAtlas.cs'
$atlas = [IO.File]::ReadAllText($file)
$blend = [IO.File]::ReadAllText((Join-Path (Split-Path $file) 'BossAtlas.Blend.cs'))

# Test the installed FX-03 sampler in memory with its binary reader and Layer definition.
# Leave out Unity-only texture, material and Sprite accessors. Use System.Math for three scalar helpers.
function Get-AtlasSection([string]$begin, [string]$end) {
    $a = $atlas.IndexOf($begin, [StringComparison]::Ordinal)
    if ($a -lt 0) { throw "Missing $begin in BossAtlas.cs" }
    $b = $atlas.IndexOf($end, $a, [StringComparison]::Ordinal)
    if ($b -lt 0) { throw "Missing $end in BossAtlas.cs" }
    return $atlas.Substring($a, $b - $a)
}

$part = Get-AtlasSection 'internal Part(BinaryReader' 'internal Sprite Sprite'
$layer = (Get-AtlasSection 'internal readonly partial struct Layer' 'private BossAtlas()')
$reader = Get-AtlasSection 'Parts = new Part[' 'Drops = ReadRows'
$frame = Get-AtlasSection 'internal Layer[] Frame(' 'internal Material Material('
$source = @"
using System;
using System.IO;
using System.Collections.Generic;
$blend

namespace UnityEngine
{
    internal static class Mathf
    {
        internal static float Clamp(float x, float a, float b) => Math.Clamp(x, a, b);
        internal static int Clamp(int x, int a, int b) => Math.Clamp(x, a, b);
        internal static int FloorToInt(float x) => (int)Math.Floor(x);
        internal static float Abs(float x) => Math.Abs(x);
        internal static float Sqrt(float x) => MathF.Sqrt(x);
    }

    internal struct Rect
    {
        internal Rect(int x, int y, int w, int h) { }
    }
}

internal sealed partial class BossAtlas
{
    private readonly Dictionary<string, Part> _parts = new();
    internal readonly Dictionary<int, Layer[][]> _clips = new();
    internal readonly Part[] Parts;
    internal sealed class Part
    {
        internal readonly string Name, Sheet;
        internal readonly float Width, Height, PivotX, PivotY;
        internal readonly bool Add;
        internal readonly int Span;
        internal readonly Rect[] Frames;
        private readonly float[] _times;
        private readonly float _interval;
        $part
    }

    $layer
    $frame

    internal BossAtlas(BinaryReader r)
    {
        $reader
    }
}
"@

$source += @'

public static class PoseVerification
{
    private static double checksum;

    private static float Det(BossAtlas.Layer v) => v.A * v.D - v.B * v.C;

    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidDataException(reason);
    }

    private static void Sweep(BossAtlas atlas)
    {
        double total = 0;
        foreach (var clip in atlas._clips)
        {
            for (int n = 0; n < clip.Value.Length * 2; n++)
            {
                var view = atlas.SamplePose(clip.Key, n / 60f);
                for (int i = 0; i < view.Count; i++)
                {
                    var v = view[i];
                    total += v.X + v.Y + v.A + v.B + v.C + v.D + v.Length + v.Alpha;
                }
            }
        }

        checksum = total;
    }

    public static string Run(string path)
    {
        using var r = new BinaryReader(File.OpenRead(path));
        var atlas = new BossAtlas(r);
        int keys = 0, rows = 0, max = 0, changes = 0, flips = 0, moving = 0, blended = 0, duplicates = 0;
        foreach (var clip in atlas._clips)
        {
            var frames = clip.Value;
            for (int i = 0; i < frames.Length; i++)
            {
                var left = frames[i];
                var right = frames[Math.Min(i+1, frames.Length-1)];
                var key = atlas.SamplePose(clip.Key, i/30f);
                var mid = atlas.SamplePose(clip.Key, (i+.5f)/30f);
                Check(key.Count == left.Length && mid.Count == left.Length, "key size");
                keys++;
                rows += left.Length;
                max = Math.Max(max, left.Length);
                var set = new HashSet<(int, BossAtlas.Part)>();
                var unique = new HashSet<string>();
                bool same = left.Length == right.Length;
                for (int j = 0; j < left.Length; j++)
                {
                    Check(key[j].Equals(left[j]), "source key");
                    if (!set.Add((left[j].Role, left[j].Art))) duplicates++;
                    string name = left[j].Art.Name;
                    if (left[j].Alpha > 0 && name is "Warden/Axe" or "Warden/Grip" or
                        "Jarl/Axe" or "Jarl/Plate4" or "Crown/Diadem" or "Lord/Axe")
                        Check(unique.Add(name), "duplicate weapon or attachment");
                    same &= j < right.Length && left[j].Art == right[j].Art && left[j].Role == right[j].Role;
                }
                if (clip.Key == 6)
                {
                    Check(unique.Contains("Warden/Grip"), "throwing hand");
                    Check(unique.Contains("Warden/Axe") == (i < 20 || i >= 48), "axe hand-off");
                }
                if (clip.Key == 102 || clip.Key == 107)
                {
                    string side = clip.Key == 102 ? "Lord/Left" : "Lord/Right";
                    var horns = Array.FindAll(left, x => x.Art.Name == side + "Horn");
                    Check(horns.Length == (i < 60 ? 1 : 0), "horn fragment");
                    Check(Array.Exists(left, x => x.Art.Name == side + "Stump") == (i >= 26), "helmet");
                    if (horns.Length > 0)
                    {
                        Check(horns[0].Role == (i < 26 ? 1 : 7), "attached or falling");
                        if (i >= 58) Check(horns[0].Alpha < .04f, "fragment opacity");
                    }
                }

                if (!same) changes++;
                for (int j = 0; j < left.Length; j++)
                {
                    var a = left[j];
                    var p = mid[j];
                    Check(a.Art == p.Art && a.Role == p.Role, "slot identity");
                    if (!same)
                    {
                        Check(a.Equals(p), "changed slots");
                        continue;
                    }

                    var b = right[j];
                    if (Det(a) * Det(b) < 0f)
                    {
                        flips++;
                        Check(a.Equals(p), "reflection");
                    }

                    if (Det(a) != 0f) Check(Det(a) * Det(p) > 0f, "singular affine blend");
                    if (!a.Equals(b)) moving++;
                    if (p.Equals(a)) continue;
                    blended++;
                    Check(Math.Abs(p.X - (a.X+b.X)*.5f) < .02f && Math.Abs(p.Y - (a.Y+b.Y)*.5f) < .02f, "trajectory");
                    float Size(BossAtlas.Layer v) => MathF.Sqrt(v.A*v.A + v.B*v.B);
                    Check(Math.Abs(Size(p) - (Size(a) + Size(b))*.5f) < .001f, "width");
                    Check(p.Alpha >= 0f && p.Alpha <= 1f && p.Length >= 0f, "visible bounds");
                }
            }
        }

        // Two simultaneous consumers, a separate lunge lookup, and a return to the first view.
        var first = atlas.SamplePose(110, .612f);
        var saved = first[0];
        var second = atlas.SamplePose(109, 1.24f);
        var rest = atlas.Frame(1, 0)[0];
        Check(second.Count > 0 && rest.Art != null && first[0].Equals(saved), "view overwritten");
        Check(Has(atlas, 6, .63f, "Warden/Axe") && !Has(atlas, 6, 1.04f, "Warden/Axe")
            && Has(atlas, 6, 1.60f, "Warden/Axe"), "throw");
        Check(Has(atlas, 109, 2f, "Crown/Diadem") && Has(atlas, 110, 0f, "Lord/Axe")
            && atlas.SamplePose(113, 1.95f).Count == 0, "split and defeat");
        Check(moving > 0 && blended > .88 * moving, "too few intermediate poses");

        Sweep(atlas);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 5; k++) Sweep(atlas);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(bytes == 0 && double.IsFinite(checksum), "non-finite sample or GC allocation");
        return $"file={r.BaseStream.Length} B, clips={atlas._clips.Count}, keys={keys}, rows={rows}, peak={max}, " +
            $"duplicates={duplicates}, transitions={changes}, mirrors={flips}, in-between={blended}/{moving}, " +
            $"Pose={System.Runtime.CompilerServices.Unsafe.SizeOf<BossAtlas.Pose>()} B, " +
            $"Layer={System.Runtime.CompilerServices.Unsafe.SizeOf<BossAtlas.Layer>()} B, allocated={bytes} B / {keys*10} poses";
    }

    private static bool Has(BossAtlas atlas, int id, float t, string name)
    {
        var pose = atlas.SamplePose(id, t);
        for (int i = 0; i < pose.Count; i++) if (pose[i].Art.Name == name) return true;
        return false;
    }
}
'@

Add-Type -TypeDefinition $source -CompilerOptions '/optimize+'
[PoseVerification]::Run((Resolve-Path -LiteralPath $Motion).Path)
