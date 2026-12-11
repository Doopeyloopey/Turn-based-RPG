namespace OOP_final_project.Core
{
    // Admin test mode where nothing is saved
    internal static class SandboxSession
    {
        public static bool Active { get; private set; }
        public static int Wins { get; private set; }
        public static int Defeats { get; private set; }
        public static int TotalRounds { get; private set; }
        public static int HighestStage { get; private set; }

        public static void Start()
        {
            Active = true;
        }

        public static void End()
        {
            Active = false;
        }

        public static void Reset()
        {
            Active = false;
            Wins = 0;
            Defeats = 0;
            TotalRounds = 0;
            HighestStage = 0;
        }

        public static void RecordBattle(bool won, int rounds, int stage)
        {
            if (won) Wins++;
            else Defeats++;

            TotalRounds += rounds;
            if (stage > HighestStage) HighestStage = stage;
        }
    }
}
