using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using UnityEngine;

public sealed class MoonTrace : IMatchTrace
{
    static readonly Encoding Utf8 = new UTF8Encoding(false);
    static readonly string[] SeatNames = { "Jules", "Mina", "Cal", "Inez", "Sol" };
    static readonly string[] Forbidden =
    {
        "prompt", "privateview", "private_view", "private view", "credential", "authorization",
        "password", "api_key", "apikey", "api key", "access_token", "accesstoken", "access token",
        "refresh_token", "refreshtoken", "refresh token", "bearer ", "cookie", "private key",
        "sk-", "ghp_", "github_pat_", "client_secret", "clientsecret", "client secret",
        "session_token", "sessiontoken", "session token", "/api/generate"
    };

    readonly object gate = new object();
    public string Folder { get; private set; }
    public bool Available { get; private set; }

    public MoonTrace(int seed)
    {
        Folder = string.Empty;
        try
        {
            string id = DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ",CultureInfo.InvariantCulture) +
                "-" + Guid.NewGuid().ToString("N");
            string basePath = Application.persistentDataPath;
            if (string.IsNullOrEmpty(basePath)) return;
            var folder = Path.Combine(basePath, "Match-Logs", id);
            Directory.CreateDirectory(folder);
            Folder = folder;
            Available = true;
        }
        catch (Exception e) when (Expected(e)) { Available = false; }
        Main("match-start", "seed=" + seed.ToString(CultureInfo.InvariantCulture));
    }

    public void Main(string evt, string message)
    {
        Write("orchestrator.log",evt,message);
    }

    // Seat 0 is the human. NPC seat IDs are 1–5 and match the replay filenames.
    public void Agent(int seat, string evt, string message)
    {
        if (seat < 1 || seat > SeatNames.Length) return;
        Write(SeatFile(seat),evt,message);
    }

    static string SeatFile(int seat) =>
        seat.ToString("00", CultureInfo.InvariantCulture) + "-" + SeatNames[seat - 1] + ".log";

    public string[] ReadRecent(int seat, bool onlyReasons)
    {
        if (!Available || seat < 0 || seat > SeatNames.Length)
            return new[] { "Logging is unavailable for this match." };
        try
        {
            var path = Path.Combine(Folder, seat == 0 ? "orchestrator.log" : SeatFile(seat));
            if (!File.Exists(path)) return new[] { "No events for this seat yet." };
            var lines = File.ReadAllLines(path);
            if (onlyReasons && seat > 0)
                lines = lines.Where(x => x.Contains("| decision_") || x.Contains("| private_check")
                    || x.Contains("| mood") || x.Contains("| role")).ToArray();
            return lines.Skip(Math.Max(0, lines.Length - 15)).Reverse().ToArray();
        }
        catch (IOException) { return new[] { "Log temporarily unavailable." }; }
        catch (UnauthorizedAccessException) { return new[] { "Log access unavailable." }; }
    }

    void Write(string file, string evt, string message)
    {
        // Use only public or agent-local gameplay summaries at the callsite.
        // Never pass an LLM input, response body, private reasoning, or credential.
        string safeEvent = Clean(evt,64);
        if (safeEvent.Length == 0 || Sensitive(safeEvent)) return;
        for (int i = 0; i < safeEvent.Length; i++)
        {
            char c = safeEvent[i];
            if (!(c >= 'A' && c <= 'Z') && !(c >= 'a' && c <= 'z') &&
                !(c >= '0' && c <= '9') && c != '-' && c != '_' && c != '.') return;
        }
        if (Sensitive(message)) return;
        string safeMessage = Clean(message,480);
        if (Sensitive(safeMessage)) return;
        lock (gate)
        {
            if (!Available) return;
            try
            {
                string stamp = DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);
                File.AppendAllText(Path.Combine(Folder,file),stamp + " | " + safeEvent + " | " + safeMessage + "\n",Utf8);
            }
            catch (Exception e) when (Expected(e)) { Available = false; }
        }
    }

    static bool Expected(Exception error)
    {
        return error is IOException || error is UnauthorizedAccessException || error is SecurityException ||
               error is NotSupportedException || error is ArgumentException;
    }

    static bool Sensitive(string value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        foreach (var term in Forbidden)
            if (value.IndexOf(term,StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    static string Clean(string value, int limit)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var result = new StringBuilder(Math.Min(limit,value.Length));
        for (int i = 0; i < value.Length && result.Length < limit; i++)
        {
            char c = value[i];
            var category = char.GetUnicodeCategory(c);
            if (char.IsControl(c) || category == UnicodeCategory.Format ||
                category == UnicodeCategory.LineSeparator || category == UnicodeCategory.ParagraphSeparator)
            {
                if (result.Length > 0 && result[result.Length-1] != ' ') result.Append(' ');
            }
            else result.Append(c);
        }
        return result.ToString().Trim();
    }
}
