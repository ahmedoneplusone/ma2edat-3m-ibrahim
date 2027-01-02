namespace Maeda
{
    /// <summary>
    /// The one number that Google Play Games saved games need. It is there once the game is in Play Console:
    /// Grow users > Play Games Services > Setup and management > Configuration, under the game's name («Project ID», digits only).
    /// It is not a secret: every published game carries it. Steps: README, «Progress backup on Android».
    ///
    /// While it is empty, the game runs without Google Play Games. The phone's own two backups (Block Store and Android's
    /// daily backup) work all the same: they need no account of ours.
    /// </summary>
    public static class GoogleIds
    {
        // ------------------------------------------------------------ fill in from Play Console
        const string Project = "";                  // 123456789012
        // ------------------------------------------------------------

        /// <summary>Also read by Editor/AndroidBackup, which writes it into the app.</summary>
        public static string Games() => Project;
    }
}
