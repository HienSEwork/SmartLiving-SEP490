using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SmartLiving.Api.Common.Localization;

/// <summary>
/// Vietnamese is the language of every message the API writes. When the client asks for English
/// (<c>Accept-Language: en</c>, sent by the web app's language switch), response messages are translated with the
/// catalog <c>messages.en.json</c> (Vietnamese text or template → English). Templates hold <c>{0}</c>, <c>{1}</c>, …
/// where the code inserts values; an inserted value that is itself a catalog text (a record name, a field label) is
/// translated too. A message built from several catalog texts is translated piece by piece. Anything not in the
/// catalog stays Vietnamese, so a new message never breaks a response. Regenerate the catalog with
/// <c>Server/tools/i18n/update_catalog.py</c> when messages change.
/// </summary>
public static partial class MessageLocalizer
{
    private sealed record Entry(string Vi, string En, Regex? Whole, Regex? Inside);

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly Lazy<(Dictionary<string, string> Exact, List<Entry> Templates, List<Entry> Fragments)> Catalog = new(Load);

    /// <summary>True when the first language the request accepts is English.</summary>
    public static bool WantsEnglish(HttpContext? context)
    {
        if (context is null)
        {
            return false;
        }
        var header = context.Request.Headers.AcceptLanguage.ToString();
        if (string.IsNullOrWhiteSpace(header))
        {
            return false;
        }
        var first = header.Split(',')[0].Split(';')[0].Trim();
        return first.StartsWith("en", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The message in the language the request asked for (Vietnamese unless it asked for English).</summary>
    public static string? Localize(string? message, HttpContext? context) =>
        message is null || !WantsEnglish(context) ? message : ToEnglish(message);

    public static string ToEnglish(string message)
    {
        var (exact, templates, fragments) = Catalog.Value;
        if (exact.TryGetValue(message, out var english))
        {
            return english;
        }
        foreach (var entry in templates)
        {
            var match = entry.Whole!.Match(message);
            if (match.Success)
            {
                return Fill(entry.En, match, exact);
            }
        }

        // Built from several catalog texts (e.g. a sentence plus an advice sentence): translate each piece found.
        var result = message;
        foreach (var entry in fragments)
        {
            if (entry.Inside is null)
            {
                if (result.Contains(entry.Vi, StringComparison.Ordinal))
                {
                    result = result.Replace(entry.Vi, entry.En, StringComparison.Ordinal);
                }
            }
            else
            {
                result = entry.Inside.Replace(result, m => Fill(entry.En, m, exact));
            }
        }
        return result;
    }

    private static string Fill(string template, Match match, Dictionary<string, string> exact) =>
        Hole().Replace(template, h =>
        {
            var value = match.Groups["h" + h.Groups[1].Value].Value;
            return exact.TryGetValue(value, out var translated) ? translated : value;
        });

    private static (Dictionary<string, string>, List<Entry>, List<Entry>) Load()
    {
        using var stream = typeof(MessageLocalizer).Assembly.GetManifestResourceStream("SmartLiving.Api.Localization.messages.en.json")
            ?? throw new InvalidOperationException("The English message catalog is not embedded.");
        var rows = JsonSerializer.Deserialize<List<CatalogRow>>(stream, JsonOptions) ?? [];

        var exact = new Dictionary<string, string>(StringComparer.Ordinal);
        var templates = new List<Entry>();
        var fragments = new List<Entry>();
        foreach (var row in rows.Where(r => !string.IsNullOrEmpty(r.Vi) && !string.IsNullOrEmpty(r.En)))
        {
            if (!Hole().IsMatch(row.Vi))
            {
                exact.TryAdd(row.Vi, row.En);
                fragments.Add(new Entry(row.Vi, row.En, null, null));
                continue;
            }
            var body = Pattern(row.Vi);
            // A template must start and end with literal text to be searched inside longer messages; otherwise "{0} đ"
            // would swallow any text before " đ", and a trailing hole would capture a single character.
            var bounded = !row.Vi.StartsWith('{') && !row.Vi.EndsWith('}');
            var inside = bounded ? new Regex(body, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)) : null;
            var entry = new Entry(row.Vi, row.En, new Regex("^" + body + "$", RegexOptions.CultureInvariant | RegexOptions.Singleline,
                TimeSpan.FromMilliseconds(100)), inside);
            templates.Add(entry);
            if (inside is not null)
            {
                fragments.Add(entry);
            }
        }
        // Most specific first: longer literal text wins over a shorter template that would also match.
        static int Literal(Entry e) => Hole().Replace(e.Vi, string.Empty).Length;
        templates.Sort((a, b) => Literal(b).CompareTo(Literal(a)));
        fragments.Sort((a, b) => Literal(b).CompareTo(Literal(a)));
        return (exact, templates, fragments);
    }

    /// <summary>"Phòng {0} đã đủ {1} người." → <c>Phòng\ (?&lt;h0&gt;.+?)\ đã\ đủ\ (?&lt;h1&gt;.+?)\ người\.</c></summary>
    private static string Pattern(string template)
    {
        var builder = new StringBuilder();
        var last = 0;
        foreach (Match hole in Hole().Matches(template))
        {
            builder.Append(Regex.Escape(template[last..hole.Index]));
            builder.Append("(?<h").Append(hole.Groups[1].Value).Append(">.+?)");
            last = hole.Index + hole.Length;
        }
        builder.Append(Regex.Escape(template[last..]));
        return builder.ToString();
    }

    [GeneratedRegex(@"\{(\d+)\}")]
    private static partial Regex Hole();

    private sealed record CatalogRow(string Vi, string En);
}
