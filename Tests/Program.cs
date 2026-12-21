using UnityEngine;
using static MoonMatch;

internal static partial class Program
{
    static readonly int[] Seats = Enumerable.Range(0, 6).ToArray();

    static int Main()
    {
        Action[] tests = { HiddenRoles, IllegalMoves, Transcript, WhisperIsolation, TraceReader, Simulations,
                           Configuration, PolicyWeights, ProviderRouting, OllamaRequests };
        int failed = 0;
        foreach (var test in tests)
        {
            try
            {
                test();
                Console.WriteLine($"PASS {test.Method.Name}");
            }
            catch (Exception error)
            {
                Console.Error.WriteLine($"FAIL {test.Method.Name}: {error}");
                failed++;
            }
        }
        Console.WriteLine($"{tests.Length - failed}/{tests.Length} groups passed");
        return failed == 0 ? 0 : 1;
    }

    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static void HiddenRoles()
    {
        var m = new MoonMatch(12, first: true);
        Check(m.ShownRole(0) == Role.Villager, "Intro role");
        foreach (int i in Seats.Skip(1))
        {
            Check(!m.KnownRole(i), $"Seat {i} marked visible");
            try { m.ShownRole(i); }
            catch (InvalidOperationException) { continue; }
            throw new Exception($"Role visible for seat {i}");
        }
    }

    static void IllegalMoves()
    {
        var m = new MoonMatch(22);
        int count = m.Feed.Count;
        foreach (var move in new[] { "", "SUSPECT|1", "DEFEND|-1", "WAIT|3", "PICK|2",
                                     "SUSPECT|6", "SUSPECT|2|3", "DEFEND|x" })
            Check(!m.Apply(1, move), $"Accepted {move}");
        Check(!m.Apply(0, "SUSPECT|2") && !m.Apply(6, "DEFEND|2"), "Invalid NPC");
        Check(!m.Vote(0) && !m.OpenNight() && !m.ResolveNight(-1), "Invalid transition");
        Check(m.Stage == Phase.Day && m.DecisionCount == 0 && m.Feed.Count == count,
              "Rejected move changed match");
        Check(m.Apply(1, "SUSPECT|2") && m.DecisionCount == 1, "Valid NPC move");
        Check(m.BeginBallot() && !m.BeginBallot() && !m.CastPlayer(0), "Ballot guard");
        Check(!m.PlayerWhispers(1, "late") && !m.PlayerSays(1, "late"), "Chat after day");
    }

    static void Transcript()
    {
        var m = new MoonMatch(160);
        Check(!m.PlayerSays(0, "hello") && !m.PlayerWhispers(6, "hello"), "Invalid recipient");
        Check(!m.PlayerWhispers(1, new string('x', 149)), "Oversize whisper");
        var messages = Enumerable.Range(0, 103).Select(i => $"Synthetic message {i}").ToArray();
        foreach (var message in messages) Check(m.PlayerSays(1, message), "Chat rejected");
        Check(m.Feed.Where(x => x.Kind == "CHAT").Select(x => x.Text).SequenceEqual(messages),
              "Transcript lost or reordered messages");
    }

    static void WhisperIsolation()
    {
        var temp = Directory.CreateTempSubdirectory("moon-tests-");
        Application.persistentDataPath = temp.FullName;
        try
        {
            var trace = new MoonTrace(41);
            var m = new MoonMatch(41, trace: trace);
            const string question = "silver lantern", reply = "copper bell";
            Check(m.PlayerWhispers(1, question) && m.ApplyWhisper(1, "WAIT|0", reply, ""),
                  "Whisper exchange failed");
            var thread = m.WhisperView(1, "");
            Check(thread.Contains(question) && thread.Contains(reply), "Recipient missing context");
            bool Clean(string text) => !text.Contains(question) && !text.Contains(reply);
            Check(m.Feed.All(line => Clean(line.Text)), "Public transcript leak");
            foreach (int i in Seats.Skip(1))
            {
                Check(Clean(m.DialogueView(i, "")) && Clean(m.PrivateView(i)), $"Prompt leak {i}");
                if (i != 1) Check(m.WhisperFeed(i).Count == 0 && Clean(m.WhisperView(i, "")),
                                  $"Whisper leaked to {i}");
            }
            var logs = temp.GetFiles("*.log", SearchOption.AllDirectories);
            Check(trace.Available && logs.Length == 6, "Expected six real trace files");
            Check(logs.All(f => Clean(File.ReadAllText(f.FullName))), "Whisper leaked into trace");
        }
        finally
        {
            Application.persistentDataPath = string.Empty;
            temp.Delete(true);
        }
    }

    static void TraceReader()
    {
        var temp = Directory.CreateTempSubdirectory("moon-reader-");
        Application.persistentDataPath = temp.FullName;
        try
        {
            var trace = new MoonTrace(123);
            trace.Agent(2, "decision_vote", "Synthetic decision");
            for (int i = 0; i < 20; i++) trace.Agent(2, "observe", $"Event {i}");
            var latest = trace.ReadRecent(2, false);
            Check(latest.Length == 15 && latest[0].EndsWith("Event 19")
                  && latest[14].EndsWith("Event 5"), "Recent events out of order");
            Check(trace.ReadRecent(2, true).Single().EndsWith("Synthetic decision"), "Filter failed");
            Check(trace.ReadRecent(0, false).Single().Contains("match-start"), "Coordinator log");
            Check(!trace.ReadRecent(1, false).Any(x => x.Contains("Event")), "Cross-seat log read");
        }
        finally
        {
            Application.persistentDataPath = string.Empty;
            temp.Delete(true);
        }
    }

    static void Simulations()
    {
        var coverage = new HashSet<string>();
        for (int seed = 0; seed < 340; seed++)
        {
            try { Play(seed, coverage); }
            catch (Exception ex) { throw new Exception($"Seed {seed}", ex); }
        }
        foreach (string item in new[] { "Village", "Wolves", "tie", "split", "deflection",
                                        "partial ballot", "seer check", "protected night" })
            Check(coverage.Contains(item), $"Missing coverage: {item}");
        Console.WriteLine("340 matches covered " + string.Join(", ", coverage.Order()));
    }

    static void Play(int seed, HashSet<string> coverage)
    {
        var role = (Role)(seed % 4);
        var m = new MoonMatch(seed, requested: role);
        Check(m.MyRole == role, "Requested role");
        var checks = new List<(int seat, int alignment)>();
        for (int round = 1; round <= 8 && m.Stage != Phase.End; round++)
        {
            Check(m.Round == round && m.Stage == Phase.Day, "Unexpected round");
            int before = m.AliveCount;
            Check(m.BeginBallot(), "Ballot failed");
            m.RevealVotes(.45f);
            if (m.LivingBallots > 0 && m.LivingBallots < before) coverage.Add("partial ballot");
            if (m.Living(0) && seed % 3 != 0)
                Check(m.CastPlayer(Seats.Skip(1).First(m.Living)), "Player vote");
            m.RevealVotes(.86f);
            if (Seats.Count(i => m.Count(i) > 0) > 1) coverage.Add("split");
            if (m.Count(0) > 0 && m.DefendMe() && m.Deflected > 0) coverage.Add("deflection");
            Check(m.FinishBallot(), "Tally failed");
            if (m.Tied)
            {
                Check(m.Eliminated == -1 && m.AliveCount == before, "Tie eliminated someone");
                coverage.Add("tie");
            }
            if (m.Stage == Phase.End) break;
            Check(m.OpenNight() && !m.ResolveNight(6), "Night guard");
            int target = Seats.FirstOrDefault(m.ValidNightTarget, -1);
            Check(m.ResolveNight(target), "Night failed");
            if (role == Role.Seer && target >= 0)
            {
                checks.Add((target, m.PrivateCheck(target)));
                coverage.Add("seer check");
            }
            if (role == Role.Doctor && target >= 0)
            {
                Check(m.Living(target), "Doctor's target died");
                if (m.NightVictim < 0) coverage.Add("protected night");
            }
        }
        Check(m.Stage == Phase.End, "Did not terminate");
        Check(Seats.Count(i => m.ShownRole(i) == Role.Wolf) == 1, "Invalid wolf count");
        foreach (var (seat, alignment) in checks)
            Check(alignment == (m.ShownRole(seat) == Role.Wolf ? 1 : -1), "Wrong seer result");
        bool wolfAlive = Seats.Any(i => m.Living(i) && m.ShownRole(i) == Role.Wolf);
        var expected = !wolfAlive ? Winner.Village : m.AliveCount <= 2 ? Winner.Wolves : Winner.Draw;
        Check(m.Result == expected && (expected != Winner.Draw || m.Round == 8), "Wrong winner");
        Check(!m.BeginBallot() && !m.ResolveNight(-1), "Match reopened");
        coverage.Add(m.Result.ToString());
    }
}
