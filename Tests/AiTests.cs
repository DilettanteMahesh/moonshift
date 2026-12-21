using System.Collections;
using System.Text.Json;
using MoonshiftAI;
using Outcome = DialogueRouter.Outcome;

internal static partial class Program
{
    static void Configuration()
    {
        var loaded = MoonConfig.Load(out var error);
        Check(loaded != null && error == null, "Bundled configuration");
        var old = MoonConfig.Parse("""{"model":"test:9b","port":12345}""");
        Check(old.Api("tags") == "http://127.0.0.1:12345/api/tags" && old.provider == "ollama"
            && old.temperature == .42f && old.timeoutSeconds == 34 && old.maxTokens == 96,
            "Legacy config defaults");
        foreach (var json in new[] { """{"provider":"cloud"}""", """{"port":0}""",
            """{"temperature":-1}""", """{"timeoutSeconds":35}""", """{"maxTokens":513}""",
            """{"weights":{"memory":-1}}""", """{"weights":{"defendChance":1.01}}""",
            """{"model":"other:cloud"}""" })
        {
            try { MoonConfig.Parse(json); }
            catch (FormatException) { continue; }
            throw new Exception("Accepted invalid config " + json);
        }
    }

    static void PolicyWeights()
    {
        var c = MoonConfig.Parse("""{"provider":"rules","weights":{"variation":0,"memory":3}}""");
        var policy = new NpcPolicy(c.weights);
        c.weights.memory = 0;
        var targets = new[] { new Candidate { Seat = 1, Doubt = 1 },
                              new Candidate { Seat = 2, VotedAgainstMe = true } };
        var rank = policy.Rank(targets, false, 0, 1, new Random(7));
        Check(rank[0].seat == 1 && rank[0].score == 3 && rank[1].score == 1.4f, "Snapshot");
        var changed = new NpcPolicy(c.weights).Rank(targets, false, 0, 1, new Random(7));
        Check(changed[0].seat == 2, "Weight had no effect");
    }

    static void Drain(IEnumerator routine)
    {
        while (routine.MoveNext())
            if (routine.Current is IEnumerator nested) Drain(nested);
            else Thread.Sleep(1);
    }

    static Outcome Turn(IDialogueProvider provider, MoonMatch m, bool local = true,
                        bool whisper = false, Func<bool> current = null)
    {
        Outcome? result = null;
        Drain(new DialogueRouter(provider).Respond(m, 1, whisper ? "synthetic" : "", whisper,
            local, current ?? (() => true), value => result = value));
        return result ?? throw new Exception("No outcome");
    }

    static void ProviderRouting()
    {
        var m = new MoonMatch(21);
        int before = m.Feed.Count;
        var offline = new OllamaProvider(new MoonConfig(), (_, _, _) => throw new Exception("Unexpected HTTP"));
        Check(Turn(offline, m, false) == Outcome.Scripted && m.Feed.Count == before + 1, "Rules mode");
        var failed = new OllamaProvider(new MoonConfig(), (_, _, _) => Task.FromResult("bad data"));
        Check(Turn(failed, m) == Outcome.Scripted && m.Feed.Count == before + 2, "Fallback");
        Check(Turn(failed, m, whisper: true) == Outcome.Unavailable && m.Feed.Count == before + 2,
              "Failed whisper became public");
        var slow = new OllamaProvider(new MoonConfig { timeoutSeconds = 1 },
            async (_, _, token) => { await Task.Delay(5000, token); return ""; });
        Check(Turn(slow, m) == Outcome.Scripted, "Timeout failed");
        Check(Turn(null, m) == Outcome.Scripted, "Missing provider");
        Check(Turn(new RulesProvider(), m) == Outcome.Scripted, "Provider substitution");
    }

    static void OllamaRequests()
    {
        const string tags = """{"models":[{"name":"test:1","size":4}]}""";
        Check(!OllamaProvider.IsInstalled(tags, "test:2"), "Wrong model");
        Check(!OllamaProvider.IsInstalled(
            """{"models":[{"name":"test:1","size":4,"remote_host":"remote"}]}""", "test:1"), "Remote");
        var config = new MoonConfig { model = "test:1", temperature = .7f, maxTokens = 48 };
        var model = new OllamaProvider(config, (url, body, token) =>
        {
            if (url == "http://127.0.0.1:11434/api/tags") return Task.FromResult(tags);
            Check(url == "http://127.0.0.1:11434/api/generate", "Generation destination");
            using var json = JsonDocument.Parse(body);
            var options = json.RootElement.GetProperty("options");
            Check(options.GetProperty("num_predict").GetInt32() == 48 &&
                  options.GetProperty("temperature").GetSingle() == .7f, "Options ignored");
            return Task.FromResult(JsonSerializer.Serialize(new {
                response = """{"line":"Check the table again.","move":"WAIT|0","basis":"NONE"}""" }));
        });
        var m = new MoonMatch(41);
        int calls = 0;
        Check(Turn(model, m, current: () => ++calls == 1) == Outcome.Stale && m.DecisionCount == 0,
              "Stale model result");
        Check(Turn(model, m, whisper: true) == Outcome.Generated && m.DecisionCount == 1 &&
              m.WhisperFeed(1).Single().Text == "Check the table again.", "Private response");
    }
}
