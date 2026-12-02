namespace ChillMusicInformationSync.SMTC
{
    public static class SMTCStatus
    {
        public static string CurrentTitle { get;  set; } = string.Empty;


        public static string CurrentArtist { get; set; } = string.Empty;

        public static bool IsPlaying { get; set; } = false;
        internal static bool IsPausedInGame { get; set; }
        public static bool IsControlledByMod { get; set; } = false;
        public static bool IsSwitchingToBuiltIn { get; set; } = false;

        public static float CurrentProgress { get; set; } = 0f;
        public static int PlayAttemptId { get; set; } = 0;
    }
}

