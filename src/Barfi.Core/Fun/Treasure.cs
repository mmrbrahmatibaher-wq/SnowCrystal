using System.Globalization;
using System.Text;

namespace Barfi.Core.Fun;

/// <summary>Name matching and beep timing for the treasure detector. Read-only by design.</summary>
public static class Treasure
{
    public static string Normalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            char c = char.ToLowerInvariant(ch);
            c = c switch { 'ي' => 'ی', 'ى' => 'ی', 'ك' => 'ک', 'ة' => 'ه', '_' => ' ', '-' => ' ', '.' => ' ', _ => c };
            sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    static string[] Words(string s) => s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>True when every word of the query appears in the name (case/diacritic/extension-insensitive),
    /// allowing one typo for words of 4+ letters.</summary>
    public static bool NameMatches(string name, string query)
    {
        var q = Words(Normalize(query));
        if (q.Length == 0) return false;
        string n = Normalize(name);
        var nw = Words(n);
        foreach (var w in q)
        {
            if (n.Contains(w, StringComparison.Ordinal)) continue;
            if (w.Length >= 4 && nw.Any(x => Close(x, w))) continue;
            return false;
        }
        return true;
    }

    static bool Close(string a, string b)
    {
        // b (query word) within edit distance 1 of a, or of a prefix of a of the same length
        if (Lev1(a, b)) return true;
        if (a.Length > b.Length) { if (Lev1(a[..b.Length], b) || Lev1(a[..Math.Min(a.Length, b.Length + 1)], b)) return true; }
        return false;
    }

    /// <summary>Optimal-string-alignment distance ≤ 1 (one insert, delete, substitution or adjacent swap).</summary>
    static bool Lev1(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 1) return false;
        int n = a.Length, m = b.Length;
        var d = new int[n + 1, m + 1];
        for (int i = 0; i <= n; i++) d[i, 0] = i;
        for (int j = 0; j <= m; j++) d[0, j] = j;
        for (int i = 1; i <= n; i++)
            for (int j = 1; j <= m; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                int v = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) v = Math.Min(v, d[i - 2, j - 2] + 1);
                d[i, j] = v;
            }
        return d[n, m] <= 1;
    }

    static readonly HashSet<string> TextExt = new(StringComparer.OrdinalIgnoreCase)
        { ".txt", ".md", ".csv", ".log", ".json", ".xml", ".ini", ".html", ".htm", ".cs", ".py", ".js", ".ts", ".css", ".yaml", ".yml" };

    /// <summary>Looks inside small text files (read-only, &lt;512 KB) for the query.</summary>
    public static bool ContentMatches(string? path, string query)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !TextExt.Contains(Path.GetExtension(path))) return false;
            var fi = new FileInfo(path);
            if (!fi.Exists || fi.Length > 512 * 1024) return false;
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs, Encoding.UTF8, true);
            var text = Normalize(sr.ReadToEnd());
            var q = Words(Normalize(query));
            return q.Length > 0 && q.All(w => text.Contains(w, StringComparison.Ordinal));
        }
        catch { return false; }
    }

    /// <summary>Seconds between Geiger clicks for a detector this far (px) from the nearest treasure; 0 = silent.</summary>
    public static float BeepInterval(float dist, float scale)
    {
        float range = 520 * scale;
        if (dist >= range) return 0;
        float near = 1 - dist / range;              // 0 far .. 1 on top
        return 0.95f - 0.88f * MathF.Pow(near, 1.4f);
    }
}
