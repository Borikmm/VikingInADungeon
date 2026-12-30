using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[ScriptedImporter(6, "xlsx")]
public sealed class BalanceWorkbookImporter : ScriptedImporter
{
    private const string Folder = "Assets/Resources/Баланс/";
    private static readonly string[] Books = { "Тексты", "Противники", "Баланс" };
    private static readonly XNamespace X = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly string[] WaveFields =
        { "count", "ii", "iii", "tank", "archer", "mag", "killer", "brute", "tank2", "archer2" };


    public override void OnImportAsset(AssetImportContext context)
    {
        if (!context.assetPath.StartsWith(Folder, StringComparison.Ordinal) ||
            !Books.Contains(Path.GetFileNameWithoutExtension(context.assetPath)))
        {
            return;
        }
        try
        {
            var book = ScriptableObject.CreateInstance<DataBook>();
            var data = Read(context.assetPath, out bool legacy);
            if (legacy)
            {
                context.LogImportWarning("Прежний формат Баланс.xlsx. Параметры загружены. Для редактирования описаний талантов обновите книги «Баланс» и «Тексты» вместе.");
            }
            book.Fill(data);
            context.AddObjectToAsset("data", book);
            context.SetMainObject(book);
        }
        catch (Exception exception)
        {
            context.LogImportError(context.assetPath + " — " + exception.Message);
        }
    }


    [MenuItem("Tools/Викинг/Проверить книги")]
    public static void Validate()
    {
        var all = new Dictionary<string, string>();
        foreach (string name in Books)
        {
            string path = Folder + name + ".xlsx";
            var rows = Read(path);
            var asset = AssetDatabase.LoadAssetAtPath<DataBook>(path);
            if (!asset || asset.Count != rows.Count)
            {
                throw new BuildFailedException("Проверьте импорт " + path);
            }
            foreach (var row in rows)
            {
                all.Add(row.Key, row.Value);
            }
        }
        DataBook.Reload();
        foreach (var row in all)
        {
            if (DataBook.Text(row.Key, null) != row.Value)
            {
                throw new BuildFailedException("Повторите импорт Excel. Не совпала запись " + row.Key);
            }
        }
        foreach (var boss in new[] { "boss", "frost", "fire" })
        {
            if (int.Parse(all[boss + ".shield"]) >= int.Parse(all[boss + ".hp"]) ||
                int.Parse(all[boss + ".fury"]) >= int.Parse(all[boss + ".shield"]))
            {
                throw new BuildFailedException(boss + " — здоровье должно быть выше порога щита, затем идёт порог ярости.");
            }
        }
        int split = int.Parse(all["fire.split"]);
        if (split % 2 != 0 || split >= int.Parse(all["fire.fury"]))
        {
            throw new BuildFailedException("Порог разделения Владыки должен быть чётным и ниже порога ярости.");
        }
        for (int floor = 1; floor <= Campaign.Last; floor++)
        {
            if (!Campaign.IsBoss(floor) && !all.ContainsKey("wave." + floor + ".count"))
            {
                throw new BuildFailedException("Нет состава этажа " + floor);
            }
        }
        Debug.Log("Проверены книги Excel. Записей " + all.Count);
    }

    // Excel may store an inline string or an index into a shared rich text table.
    private static string Content(XElement element)
    {
        return string.Concat(element.Descendants(X + "t").Select(part => part.Value));
    }

    private static XDocument Open(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var xml = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 8_000_000
        });
        return XDocument.Load(xml, LoadOptions.PreserveWhitespace);
    }

    public static Dictionary<string, string> Read(string path) => Read(path, out _);

    private static Dictionary<string, string> Read(string path, out bool legacy)
    {
        legacy = false;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var strings = zip.GetEntry("xl/sharedStrings.xml");
        string[] shared = strings == null ? Array.Empty<string>() :
            Open(strings).Root.Elements(X + "si").Select(Content).ToArray();
        var rows = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var sheet in zip.Entries.Where(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal)
            && e.FullName.EndsWith(".xml", StringComparison.Ordinal)))
        {
            string format = null;
            bool legacyTalents = false;
            foreach (var row in Open(sheet).Descendants(X + "row"))
            {
                var fields = new string[16];
                foreach (var cell in row.Elements(X + "c"))
                {
                    string address = (string)cell.Attribute("r");
                    if (string.IsNullOrEmpty(address) || !char.IsDigit(address[1]))
                    {
                        continue;
                    }
                    int pos = address[0] - 'A';
                    if (pos < 0 || pos >= fields.Length)
                    {
                        continue;
                    }
                    string value = cell.Element(X + "v")?.Value;
                    fields[pos] = (string)cell.Attribute("t") switch
                    {
                        "s" => shared[int.Parse(value, CultureInfo.InvariantCulture)],
                        "inlineStr" => Content(cell),
                        _ => value
                    };
                }
                string id = fields[0]?.Trim();
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }
                if (id == "Код")
                {
                    format = fields[2];
                    legacyTalents = format switch
                    {
                        "Уровень" => fields[11] == "Источник" && fields[12] == null && fields[13] == null && fields[14] == null,
                        "Редкость" => fields[9] == "Код 2" && fields[10] == null && fields[11] == null && fields[12] == null,
                        _ => false
                    };
                    legacy |= legacyTalents;
                    continue;
                }
                string location = $"{sheet.Name}, строка {row.Attribute("r")?.Value}, {id}";
                int Value(int column, int min, int max)
                {
                    if (!decimal.TryParse(fields[column], NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ||
                        number != decimal.Truncate(number) || number < min || number > max)
                    {
                        throw new InvalidDataException($"{location} — столбец {(char)('A' + column)}, нужно целое от {min} до {max}.");
                    }
                    return (int)number;
                }
                void Put(string key, string value)
                {
                    if (string.IsNullOrWhiteSpace(value) || !rows.TryAdd(key, value))
                    {
                        throw new InvalidDataException(location + " — пустое значение или дубликат.");
                    }
                }
                void Description(string key, string template, int count)
                {
                    // The talent formatter replaces only literal numbered tokens.
                    string rest = template ?? "";
                    for (int i = 0; i < count; i++)
                    {
                        rest = rest.Replace("{" + i + "}", "");
                    }
                    if (rest.Contains("{") || rest.Contains("}"))
                    {
                        throw new InvalidDataException(location + " — проверьте подстановки в описании таланта.");
                    }
                    Put(key, template);
                }
                switch (format)
                {
                    case "С этажа":
                        if (id is not ("event.bjorn" or "event.archer" or "event.roger" or "event.forge"))
                        {
                            throw new InvalidDataException(location + " — неизвестная встреча.");
                        }
                        int first = Value(2, 1, Campaign.Last);
                        Put(id + ".first", first.ToString());
                        Put(id + ".last", Value(3, first, Campaign.Last).ToString());
                        Put(id + ".limit", Value(4, 0, Campaign.Last).ToString());
                        if (id == "event.forge")
                        {
                            Put(id + ".chance", Value(6, 0, 100).ToString());
                            Put(id + ".priority", Value(7, 0, 1).ToString());
                        }
                        else
                        {
                            Put(id + ".weight", Value(5, 0, 10000).ToString());
                        }
                        break;
                    case "Уровень":
                        if (!id.StartsWith("feat.", StringComparison.Ordinal) ||
                            !Enum.TryParse(id.Substring(5), out Feat talent) || !Enum.IsDefined(typeof(Feat), talent) ||
                            Feats.Id(talent) != id)
                        {
                            throw new InvalidDataException(location + " — неизвестный талант.");
                        }
                        int level = Value(2, 1, Feats.Max(talent));
                        bool gift = talent is Feat.CheatDeath or Feat.Thor;
                        int minimum = talent == Feat.Push ? -1 :
                            gift || Feats.Unbounded(talent) || talent == Feat.Gather ? 1 : 0;
                        int uses = talent == Feat.Thor || Feats.Unbounded(talent) ? 1 : 0;
                        Put(id + ".power" + level, Value(3, minimum, talent == Feat.CheatDeath ? 100 : 999).ToString());
                        Put(id + ".uses" + level, Value(4, uses, gift ? uses : 100).ToString());
                        Put(id + ".rarity" + level, Value(5, gift ? 5 : 1, 5).ToString());
                        if (!legacyTalents)
                        {
                            Description(id + ".info" + level, fields[12], 4);
                        }
                        break;
                    case "Кегль":
                        int size = Value(2, 0, 144);
                        if (size is > 0 and < 8)
                            throw new InvalidDataException(location + " — нужен размер 8–144 или 0 для сброса.");
                        if (size > 0) Put("size." + id, size.ToString(CultureInfo.InvariantCulture));
                        string color = fields[3]?.Trim();
                        if (color != "авто")
                        {
                            if (!System.Text.RegularExpressions.Regex.IsMatch(color ?? "", @"^#[0-9A-Fa-f]{6}$"))
                                throw new InvalidDataException(location + " — нужен цвет #RRGGBB или «авто».");
                            Put("color." + id, color.ToUpperInvariant());
                        }
                        break;
                    case "Текст":
                        string text = fields[2];
                        if (int.TryParse(fields[3], out int count) && count > 0)
                        {
                            try
                            {
                                string.Format(text ?? "", new object[count]);
                            }
                            catch (FormatException)
                            {
                                throw new InvalidDataException(location + " — проверьте подстановки в фигурных скобках.");
                            }
                        }
                        Put(id, text);
                        break;
                    case "Значение":
                        Put(id, Value(2, Value(3, 0, 100000), Value(4, 1, 100000)).ToString());
                        break;
                    case "Здоровье":
                        Put(id + ".hp", Value(2, 1, 999).ToString());
                        Put(id + ".damage", Value(3, 1, 99).ToString());
                        Put(id + ".gold", Value(4, 0, 9999).ToString());
                        break;
                    case "Редкость":
                        if (fields[2] == "Путь")
                        {
                            break;
                        }
                        Put("card." + id + ".rarity", Value(2, 1, 5).ToString());
                        // Only talent rows have a substitution guide in M. Other card text stays in Тексты.xlsx.
                        if (!legacyTalents && !string.IsNullOrWhiteSpace(fields[12]))
                        {
                            Description("card." + id + ".info", fields[10], fields[12].Contains("{1}") ? 2 : fields[12].Contains("{0}") ? 1 : 0);
                        }
                        if (!string.IsNullOrWhiteSpace(fields[8]))
                        {
                            Put(fields[8], Value(4, 1, id.StartsWith("fury", StringComparison.Ordinal) ? 6 : 30).ToString());
                        }
                        if (!string.IsNullOrWhiteSpace(fields[9]))
                        {
                            Put(fields[9], Value(5, id.StartsWith("fury", StringComparison.Ordinal) ? 2 : 1, 30).ToString());
                        }
                        break;
                    case "Сердца":
                        Put(id + ".hp", Value(2, 1, 999).ToString());
                        Put(id + ".damage", Value(3, 1, 200).ToString());
                        if (!string.IsNullOrEmpty(fields[4]))
                        {
                            Put(id + ".armor", Value(4, 0, 30).ToString());
                        }
                        if (!string.IsNullOrEmpty(fields[5]))
                        {
                            Put(id + ".cooldown", Value(5, 1, 30).ToString());
                        }
                        if (!string.IsNullOrEmpty(fields[6]))
                        {
                            Put(id + ".gold", Value(6, 0, 100000).ToString());
                            Put(id + ".gems", Value(7, 0, 999).ToString());
                        }
                        break;
                    case "Всего":
                        int countEnemies = Value(2, 1, 15);
                        int assigned = 0;
                        for (int i = 0; i < WaveFields.Length; i++)
                        {
                            int amount = Value(i + 2, 0, i < 3 ? 15 : 3);
                            Put(id + "." + WaveFields[i], amount.ToString());
                            if (i > 0)
                            {
                                assigned += i < 3 ? amount : Math.Min(1, amount);
                            }
                        }
                        if (!string.IsNullOrEmpty(fields[12]))
                        {
                            Put(id + ".hp", Value(12, 0, 100).ToString());
                            Put(id + ".damage", Value(13, 0, 30).ToString());
                        }
                        if (assigned > countEnemies || (fields[10] != "0" && fields[5] == "0") ||
                            (fields[11] != "0" && fields[6] == "0"))
                        {
                            throw new InvalidDataException(location + " — проверьте общее число и ранги противников.");
                        }
                        break;
                    default:
                        throw new InvalidDataException(location + " — неизвестная шапка листа.");
                }
            }
        }
        if (rows.Count == 0)
        {
            throw new InvalidDataException(path);
        }
        if (rows.Keys.Any(key => key.StartsWith("event.", StringComparison.Ordinal)))
        {
            foreach (string key in new[] { "event.bjorn", "event.archer", "event.roger", "event.forge" })
            {
                if (!rows.ContainsKey(key + ".first"))
                {
                    throw new InvalidDataException("Нет строки события " + key);
                }
            }
        }
        if (rows.Keys.Any(key => key.StartsWith("feat.", StringComparison.Ordinal)
            && key.Contains(".rarity")))
        {
            for (int rank = 1; rank <= RunBuild.MaxRank(HeroPath.Berserker, PathTalent.Attack); rank++)
            {
                foreach (string field in new[] { "guard", "hits", "range", "pull" })
                {
                    if (!rows.ContainsKey("berserker." + field + rank))
                    {
                        throw new InvalidDataException("Нет параметра Берсерка " + field + rank);
                    }
                }
            }
            foreach (var feat in Feats.All)
            {
                // The four path talents have dedicated parameter sets on «Новые таланты».
                string[] fields = feat switch
                {
                    Feat.Grit => new[] { "power", "uses", "rarity", "cap" },
                    Feat.Lure => new[] { "arrows", "magic", "barrier", "rarity" },
                    Feat.Giant or Feat.Hunger => new[] { "step", "power", "cap", "rarity" },
                    _ => new[] { "power", "uses", "rarity" }
                };
                for (int level = 1; level <= Feats.Max(feat); level++)
                {
                    foreach (string field in fields)
                    {
                        string key = Feats.Id(feat) + "." + field + level;
                        if (!rows.ContainsKey(key))
                        {
                            throw new InvalidDataException("Нет параметра таланта " + key);
                        }
                    }
                }
            }
        }
        return rows;
    }
}

public sealed class CheckBalanceBeforeBuild : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        BalanceWorkbookImporter.Validate();
    }
}
