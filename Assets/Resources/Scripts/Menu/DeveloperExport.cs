#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

// Карта талантов и макеты древа используют один снимок карточек тестового профиля.
internal static class DeveloperExport
{
    [MenuItem("Tools/Викинг/Обновить справочник талантов")]
    private static void Refresh()
    {
        AssetDatabase.Refresh();
        var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Planes/Talents24"));
        Write(directory, Export());
        Debug.Log($"Данные талантов выгружены в {Path.Combine(directory, "talents.js")}");
    }

    private static string Text(string value) => Regex.Replace(value ?? "", "<[^>]*>", "");

    private static object Rank(DeveloperTalent talent, int rank)
    {
        var card = talent.Card(rank);
        return new
        {
            id = card.Id,
            effect = Text(card.Effect),
            description = Text(card.Description),
            duration = Text(card.Duration),
            technical = DeveloperRules.Explain(talent, rank),
            rarity = talent.RarityName(rank),
            weight = talent.Weight(rank)
        };
    }

    internal static string Export()
    {
        DataBook.Reload();
        var paths = from archer in new[] { false, true }
                    from path in TalentTree.Paths(archer)
                    let card = VikingRewardsManager.PathInfo(path)
                    select new
                    {
                        id = path.ToString(),
                        name = Text(card.Name),
                        hero = PathGuide.PathName(HeroPath.None, archer),
                        effect = Text(card.Effect),
                        description = Text(card.Description),
                        warning = Text(card.Warning)
                    };
        var talents = DeveloperTalent.All.Select(t => new
        {
            id = t.Id,
            name = t.Title,
            icon = t.Icon,
            path = t.Path.ToString(),
            group = t.Group,
            requirement = t.Availability,
            excluded = paths.Where(p => t.Excluded(System.Enum.Parse<HeroPath>(p.id))).Select(p => p.id),
            ranks = Enumerable.Range(1, t.Max).Select(rank => Rank(t, rank))
        });
        return JsonConvert.SerializeObject(new { paths, talents }, Formatting.Indented);
    }

    internal static void Write(string directory, string json)
    {
        Directory.CreateDirectory(directory);
        var data = "window.TALENTS = " + json.Replace("\r\n", "\n") + ";\n";
        File.WriteAllText(Path.Combine(directory, "talents.js"), data, new UTF8Encoding(false));
    }
}
#endif
