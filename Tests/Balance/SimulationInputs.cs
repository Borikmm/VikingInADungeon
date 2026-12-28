using System.IO.Compression;
using System.Xml.Linq;

// Only numeric combat fields are needed outside Unity. No workbook is written.
internal static class DataBook
{
    private static readonly Dictionary<string, int> Numbers = new();
    public static int Int(string key, int fallback) => Numbers.GetValueOrDefault(key, fallback);

    internal static void Load(string root)
    {
        foreach (string name in new[] { "Противники", "Баланс" })
        {
            // Excel can keep the workbook open while the simulation reads the last saved revision.
            using var file = File.Open(Path.Combine(root, name + ".xlsx"), FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var book = new ZipArchive(file, ZipArchiveMode.Read);
            XNamespace x = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            string Content(XElement element) => string.Concat(element.Descendants(x + "t").Select(t => t.Value));
            XDocument Sheet(ZipArchiveEntry entry)
            {
                using var stream = entry.Open();
                return XDocument.Load(stream);
            }
            var table = book.GetEntry("xl/sharedStrings.xml");
            var strings = table == null ? [] : Sheet(table).Descendants(x + "si").Select(Content).ToArray();
            foreach (var sheet in book.Entries.Where(e => e.FullName.StartsWith("xl/worksheets/sheet")))
            {
                string schema = null;
                foreach (var row in Sheet(sheet).Descendants(x + "row"))
                {
                    var cells = new string[26];
                    foreach (var cell in row.Elements(x + "c"))
                    {
                        string address = (string)cell.Attribute("r");
                        if (!char.IsDigit(address[1])) continue;
                        string value = cell.Element(x + "v")?.Value;
                        cells[address[0] - 'A'] = (string)cell.Attribute("t") switch
                        {
                            "s" => strings[int.Parse(value)],
                            "inlineStr" => Content(cell),
                            _ => value
                        };
                    }
                    var key = cells[0]?.Trim();
                    if (key == "Код")
                    {
                        schema = cells[2];
                        continue;
                    }
                    if (string.IsNullOrEmpty(key)) continue;
                    if (schema == "Редкость" && cells[2] != "Путь")
                    {
                        for (int i = 8; i < 10; i++)
                        {
                            if (!string.IsNullOrEmpty(cells[i])) Numbers.Add(cells[i], int.Parse(cells[i - 4]));
                        }
                    }
                    else if (schema == "Значение")
                    {
                        Numbers.Add(key, int.Parse(cells[2]));
                    }
                    else if (schema == "Здоровье" || schema == "Всего")
                    {
                        string[] fields = schema == "Здоровье" ? ["hp", "damage"] :
                            ["count", "ii", "iii", "tank", "archer", "mag", "killer", "brute", "tank2", "archer2", "hp", "damage"];
                        for (int i = 0; i < fields.Length; i++)
                        {
                            if (int.TryParse(cells[i + 2], out int value)) Numbers.Add(key + "." + fields[i], value);
                        }
                    }
                }
            }
        }
        foreach (string key in new[] { "wave.99.hp", "wave.99.damage", "wave.94.archer2", "archer.3.damage",
            "brute.3.damage", "viking.health", "shop.skin5.bonus", "shop.axe5.bonus", "reward.edgeCap",
            "reward.heartCap", "reward.armorCap", "speed.interval2", "thrower.interval4" })
        {
            Console.Write($"{key}={Numbers[key]} ");
        }
        Console.WriteLine();
    }
}

// Interfaces to parts of the scene deliberately absent from the model. Optional feats
// are off: the baseline cannot depend on finding any one particular rare combination.
public enum EnemyType { warrior, warriorTutor, archer, killer, mag, Boss, tank, brute }
public enum Feat { Charge, Grit, Crowd, Cover }
public sealed class RunSkills
{
    public bool Charged { get; set; }
    public bool Grit { get; set; }
    public bool Covered { get; set; }
    public void OnFloor() { }
    public bool Spend(Feat feat) => false;
    public int Power(Feat feat) => 0;
    public RunSkills Copy() => new();
}
internal static class Campaign
{
    public const int Last = 100;
    public static bool IsBoss(int floor) => floor is 20 or 50 or Last;
    public static int CurrentFloor { get; set; }
}
internal sealed class Descent
{
    public int Floor { get; init; }
    public RunSkills Skills { get; init; }
    public int Attack { get; init; }
    public int Support { get; init; }
    public int Damage { get; init; }
    public int Health { get; init; }
    public int BeerWard { get; init; }
    public int Armor { get; init; }
    public int PowerRunes { get; init; }
    public int ShieldRunes { get; init; }
}
