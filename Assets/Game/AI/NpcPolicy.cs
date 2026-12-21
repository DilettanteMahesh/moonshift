using System;
using System.Linq;

namespace MoonshiftAI
{
    // Only one actor's knowledge and public observations for one legal target.
    public struct Candidate
    {
        public int Seat, Evidence, OwnStance;
        public float Doubt, Talk;
        public bool VotedAgainstMe, AccusingMe, HasCrowd;
    }

    public sealed class NpcPolicy
    {
        readonly AiWeights weights;

        public NpcPolicy(AiWeights settings = null)
        {
            weights = (settings ?? new AiWeights()).Snapshot();
        }

        public float TalkWeight(int seat) => seat == 0 ? weights.playerTalk : weights.npcTalk;

        public bool React(bool wolf, int evidence, bool accusation, int actor)
            => evidence != -1 && (wolf || evidence == 1 || accusation && actor % 2 == 0);

        public double NightScore(Random rng, bool alreadyChecked, bool retaliate)
            => (alreadyChecked ? -weights.checkedPenalty : 0) + rng.NextDouble() + (retaliate ? weights.retaliation : 0);

        public (int target, bool defend, string reason) Speak(
            Candidate[] options, bool wolf, float pressure, float caution, Random rng)
        {
            foreach (var option in options)
                if (option.Evidence == 1)
                    return (option.Seat, false, "Raised suspicion from my own seer check.");

            var suspect = options.OrderByDescending(c => Score(c, wolf, pressure, caution, rng, out _)).First();
            int cleared = options.Where(c => c.Evidence == -1).Select(c => c.Seat)
                .DefaultIfEmpty(suspect.Seat).First();
            bool defend = !wolf && cleared != suspect.Seat;
            if (!defend && rng.NextDouble() < weights.defendChance)
            {
                cleared = options.OrderBy(c => c.Doubt).First().Seat;
                defend = true;
            }
            return defend
                ? (cleared, true, "Defended the lowest-doubt candidate.")
                : (suspect.Seat, false, "Raised the leading suspicion from my own memory and public moves.");
        }

        public (int seat, float score, string reason)[] Rank(
            Candidate[] options, bool wolf, float pressure, float caution, Random rng)
        {
            return options.Select(c =>
            {
                float score = Score(c, wolf, pressure, caution, rng, out string reason);
                return (seat: c.Seat, score, reason);
            }).OrderByDescending(item => item.score).ToArray();
        }

        float Score(Candidate c, bool wolf, float pressure, float caution, Random rng, out string reason)
        {
            if (c.Evidence == 1) { reason = "my own seer check confirmed wolf"; return 100; }
            if (c.Evidence == -1) { reason = "my own seer check cleared them"; return -100; }
            float variation = (float)rng.NextDouble() * weights.variation;
            float memory = c.Doubt * weights.memory;
            float prior = c.VotedAgainstMe ? weights.priorVote : 0f;
            float heat = c.AccusingMe ? weights.accusation + pressure * weights.pressure : 0f;
            float talk = c.Talk;
            float own = c.OwnStance * weights.ownStance;
            float crowd = c.HasCrowd ? (wolf ? weights.wolfCrowd : -weights.villageCaution * caution) : 0f;
            reason = FormattableString.Invariant($"memory {memory:+0.0;-0.0;0}, prior vote {prior:0.0}, accusation pressure {heat:0.0}, public talk {talk:+0.0;-0.0;0}, own stance {own:+0.0;-0.0;0}, crowd {crowd:+0.0;-0.0;0}, variation {variation:0.0}");
            return variation + memory + prior + heat + talk + own + crowd;
        }
    }
}
