using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[ScriptedImporter(7, "xlsx")]
public sealed class BalanceWorkbookImporter : ScriptedImporter
{
    private const string Folder = "Assets/Resources/Баланс/";
    private const string Translations = "Assets/Resources/Localization/Translations.xlsx";
    private const string WebSource = "Localization/Web.ru.json";
    private const string WebTemplate = "Assets/WebGLTemplates/Yandex/locales.js";
    private static readonly HashSet<string> NonCyrillic = new(
        "en de es fr it tr pt pl nl cs sk fi sv da nb ja ko zh ar hi id vi he el ro hu th".Split(' '));
    private static readonly string[] Books = { "Тексты", "Противники", "Баланс" };
    private static readonly XNamespace X = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly string[] WaveFields =
        { "count", "ii", "iii", "tank", "archer", "mag", "killer", "brute", "tank2", "archer2" };


    public override void OnImportAsset(AssetImportContext context)
    {
        if (context.assetPath != Translations && (!context.assetPath.StartsWith(Folder, StringComparison.Ordinal) ||
            !Books.Contains(Path.GetFileNameWithoutExtension(context.assetPath))))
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
        var originals = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in Books)
        {
            string path = Folder + name + ".xlsx";
            var rows = Read(path, out _, originals);
            CheckImport(path, rows);
            foreach (var row in rows)
            {
                all.Add(row.Key, row.Value);
            }
        }
        originals.Add("LocaleName", "Русский");
        foreach (var field in JObject.Parse(File.ReadAllText(WebSource)).Properties())
        {
            if (!field.Name.StartsWith("web.", StringComparison.Ordinal) || field.Value.Type != JTokenType.String)
            {
                throw new BuildFailedException(WebSource + " — неверная строка " + field.Name);
            }
            originals.Add(field.Name, (string)field.Value);
        }
        var localized = Read(Translations, out _, originals);
        CheckImport(Translations, localized);
        CheckRuntime(all, localized);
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
        Debug.Log($"Проверены книги Excel. Записей {all.Count}, строк в таблице переводов {originals.Count}.");
    }

    private static void CheckImport(string path, Dictionary<string, string> expected)
    {
        var asset = AssetDatabase.LoadAssetAtPath<DataBook>(path);
        if (!asset || !asset.Matches(expected))
        {
            throw new BuildFailedException("Повторите импорт Excel. Устарели данные " + path);
        }
    }

    private static void CheckRuntime(Dictionary<string, string> all, Dictionary<string, string> localized)
    {
        string previous = DataBook.Language;
        try
        {
            DataBook.Reload();
            DataBook.SetLanguage("ru");
            foreach (var row in all)
            {
                if (DataBook.Text(row.Key, null) != row.Value)
                {
                    throw new BuildFailedException("Повторите импорт Excel. Не совпала запись " + row.Key);
                }
            }
            foreach (var language in localized.GroupBy(row => row.Key.Substring(0, row.Key.IndexOf(':'))))
            {
                DataBook.SetLanguage(language.Key);
                foreach (var row in language)
                {
                    string key = row.Key.Substring(language.Key.Length + 1);
                    if (key != "LocaleName" && DataBook.Text(key, null) != row.Value)
                    {
                        throw new BuildFailedException("Проверьте загрузку перевода " + row.Key);
                    }
                }
            }
        }
        finally
        {
            DataBook.SetLanguage(previous);
        }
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

    private static string[] Fields(XElement row, string[] shared, bool textOnly = false)
    {
        var fields = new string[16];
        foreach (var cell in row.Elements(X + "c"))
        {
            string address = (string)cell.Attribute("r");
            string type = (string)cell.Attribute("t");
            string value = cell.Element(X + "v")?.Value;
            if (value == null && type != "inlineStr" && cell.Element(X + "f") == null)
            {
                continue;
            }
            int pos = address?.Length >= 2 && char.IsDigit(address[1]) ? address[0] - 'A' : -1;
            if (textOnly && (pos < 0 || pos >= fields.Length || fields[pos] != null ||
                type is not ("s" or "inlineStr" or "str") || cell.Element(X + "f") != null))
            {
                throw new InvalidDataException($"Переводы, {address} — нужны текстовые ячейки в столбцах A–P.");
            }
            if (pos < 0 || pos >= fields.Length)
            {
                continue;
            }
            fields[pos] = type switch
            {
                "s" => shared[int.Parse(value, CultureInfo.InvariantCulture)],
                "inlineStr" => Content(cell),
                _ => value
            };
        }
        return fields;
    }

    // Excel may renumber worksheet files when sheets are moved or copied.
    private static XElement TranslationSheet(ZipArchive zip)
    {
        XNamespace relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var first = Open(zip.GetEntry("xl/workbook.xml")).Descendants(X + "sheet").FirstOrDefault();
        if ((string)first?.Attribute("name") != "Переводы")
        {
            throw new InvalidDataException(Translations + " — первым должен быть лист «Переводы».");
        }
        string id = (string)first.Attribute(relationships + "id");
        var link = Open(zip.GetEntry("xl/_rels/workbook.xml.rels")).Root.Elements()
            .SingleOrDefault(item => (string)item.Attribute("Id") == id);
        string target = (string)link?.Attribute("Target");
        if (string.IsNullOrEmpty(target))
        {
            throw new InvalidDataException(Translations + " — нет ссылки на лист «Переводы».");
        }
        string path = target.StartsWith("/", StringComparison.Ordinal) ? target.Substring(1) : "xl/" + target;
        return Open(zip.GetEntry(path) ?? throw new InvalidDataException("Нет листа " + path)).Root;
    }

    private static Dictionary<string, string> ReadTranslations(ZipArchive zip, string[] shared,
        Dictionary<string, string> originals)
    {
        var sheet = TranslationSheet(zip).Element(X + "sheetData");
        var header = sheet?.Elements(X + "row").FirstOrDefault();
        if ((string)header?.Attribute("r") != "1")
        {
            throw new InvalidDataException(Translations + " — нет заголовка в первой строке.");
        }
        var titles = Fields(header, shared, true);
        var languages = titles.Skip(2).TakeWhile(code => !string.IsNullOrEmpty(code)).ToArray();
        if (titles[0] != "Key" || titles[1] != "Section" || titles[2] != "ru" || titles[3] != "en" ||
            titles.Skip(2 + languages.Length).Any(code => !string.IsNullOrEmpty(code)) ||
            languages.Distinct(StringComparer.OrdinalIgnoreCase).Count() != languages.Length ||
            languages.Any(code => !Regex.IsMatch(code, @"^[a-z]{2,3}(-[a-zA-Z0-9]{2,8})*$")))
        {
            throw new InvalidDataException("Переводы — нужны Key, Section, ru, en и коды языков без пропусков и повторов.");
        }

        var runtime = new Dictionary<string, string>(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var web = languages.ToDictionary(code => code, _ => new JObject());
        foreach (var row in sheet.Elements(X + "row").Skip(1))
        {
            var fields = Fields(row, shared, true);
            if (fields.All(string.IsNullOrEmpty))
            {
                continue;
            }
            string key = fields[0];
            string location = $"Переводы, строка {row.Attribute("r")?.Value}, {key}";
            if (string.IsNullOrWhiteSpace(key) || key != key.Trim() || key.Contains(":") || !seen.Add(key))
            {
                throw new InvalidDataException(location + " — пустой, повторный или некорректный ключ.");
            }
            if (string.IsNullOrWhiteSpace(fields[1]) || fields.Skip(languages.Length + 2).Any(s => !string.IsNullOrEmpty(s)))
            {
                throw new InvalidDataException(location + " — проверьте раздел и столбцы языков.");
            }
            string russian = fields[2];
            if (originals != null && (!originals.TryGetValue(key, out string expected) || russian != expected))
            {
                throw new InvalidDataException(location + " — лишний ключ или русский текст отличается от источника.");
            }
            for (int i = 0; i < languages.Length; i++)
            {
                string code = languages[i];
                string text = fields[i + 2];
                CheckTranslation(location, code, russian, text);
                if (key.StartsWith("web.", StringComparison.Ordinal))
                {
                    web[code].Add(key, text);
                }
                else if (code != "ru" || key == "LocaleName")
                {
                    runtime.Add(code + ":" + key, text);
                }
            }
        }
        if (!seen.Contains("LocaleName"))
        {
            throw new InvalidDataException("Переводы — нет строки LocaleName.");
        }
        if (originals != null)
        {
            string missing = originals.Keys.FirstOrDefault(key => !seen.Contains(key));
            if (missing != null)
            {
                throw new InvalidDataException("Переводы — нет строки " + missing);
            }
            CheckWebTranslations(web);
        }
        return runtime;
    }

    private static void CheckTranslation(string location, string code, string russian, string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Contains('\uFFFD') || text.Contains("???") ||
            text.Any(c => char.IsControl(c) && c != '\n') ||
            NonCyrillic.Contains(code.Split('-')[0]) && Regex.IsMatch(text, @"[\u0400-\u04FF]"))
        {
            throw new InvalidDataException($"{location}, {code} — пустой текст, повреждённые символы или остатки кириллицы.");
        }
        if (code == "ru")
        {
            return;
        }

        // Arguments can change position, but each must occur exactly as often as in the source.
        IEnumerable<string> Tokens(string value, string pattern) =>
            Regex.Matches(value, pattern).Cast<Match>().Select(match => match.Value);
        IEnumerable<string> Arguments(string value) =>
            Tokens(value, @"\{[^{}]*\}|[{}]").OrderBy(token => token, StringComparer.Ordinal);
        IEnumerable<string> Modifiers(string value) =>
            Tokens(value.Replace('−', '-'), @"(?<!\w)[+\-](?:\{[^{}]*\}|\d+)%?|(?:\{[^{}]*\}|\d+)%")
                .OrderBy(token => token, StringComparer.Ordinal);
        const string tags = @"<[^<>]*>|[<>]";
        if (!Arguments(russian).SequenceEqual(Arguments(text)) ||
            !Modifiers(russian).SequenceEqual(Modifiers(text)) ||
            !Tokens(russian, @"\d+").OrderBy(n => n).SequenceEqual(Tokens(text, @"\d+").OrderBy(n => n)) ||
            !Tokens(russian, tags).SequenceEqual(Tokens(text, tags)) ||
            russian.Count(c => c == '\n') != text.Count(c => c == '\n'))
        {
            throw new InvalidDataException($"{location}, {code} — проверьте подстановки, числа, теги и переносы строк.");
        }
    }

    private static void CheckWebTranslations(Dictionary<string, JObject> web)
    {
        string script = File.ReadAllText(WebTemplate).Trim();
        var assignment = Regex.Match(script, @"^window\.VikingLocales\s*=\s*(\{.*\})\s*;$", RegexOptions.Singleline);
        if (!assignment.Success || !JToken.DeepEquals(JObject.Parse(assignment.Groups[1].Value), JObject.FromObject(web)))
        {
            throw new BuildFailedException("Обновите " + WebTemplate + " из строк web.* листа «Переводы».");
        }
    }

    public static Dictionary<string, string> Read(string path) => Read(path, out _);

    private static Dictionary<string, string> Read(string path, out bool legacy, Dictionary<string, string> originals = null)
    {
        legacy = false;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var strings = zip.GetEntry("xl/sharedStrings.xml");
        string[] shared = strings == null ? Array.Empty<string>() :
            Open(strings).Root.Elements(X + "si").Select(Content).ToArray();
        if (Path.GetFileName(path) == Path.GetFileName(Translations))
        {
            return ReadTranslations(zip, shared, originals);
        }
        var rows = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var sheet in zip.Entries.Where(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal)
            && e.FullName.EndsWith(".xml", StringComparison.Ordinal)))
        {
            string format = null;
            bool legacyTalents = false;
            foreach (var row in Open(sheet).Descendants(X + "row"))
            {
                var fields = Fields(row, shared);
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
                    originals?.Add(key, template);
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
                        originals?.Add(id, text);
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
