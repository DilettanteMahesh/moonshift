using System;

namespace MoonshiftAI
{
    [Serializable]
    public sealed class AiWeights
    {
        public float variation = 3.3f;
        public float memory = 1.4f;
        public float priorVote = 1.4f;
        public float accusation = 2.1f;
        public float pressure = .36f;
        public float playerTalk = .9f;
        public float npcTalk = .32f;
        public float ownStance = 1.9f;
        public float wolfCrowd = .55f;
        public float villageCaution = 1.15f;
        public double defendChance = .21;
        public double retaliation = .8;
        public double checkedPenalty = 6;

        public AiWeights Snapshot()
        {
            // A fixed range keeps ordinary suspicion below confirmed seer evidence.
            foreach (double value in new double[] { variation, memory, priorVote, accusation,
                pressure, playerTalk, npcTalk, ownStance, wolfCrowd, villageCaution })
                if (!(value >= 0 && value <= 4)) throw new FormatException("Scoring weights must be 0 to 4.");
            if (!(defendChance >= 0 && defendChance <= 1 && retaliation >= 0 && retaliation <= 4
                  && checkedPenalty >= 0 && checkedPenalty <= 10))
                throw new FormatException("Invalid defence probability or night weight.");
            return (AiWeights)MemberwiseClone();
        }
    }
}
