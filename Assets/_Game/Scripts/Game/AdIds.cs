namespace Maeda
{
    /// <summary>
    /// The one place for the AdMob ids. Fill in the six lines below for the store build only, from admob.google.com:
    /// the app id has a «~» in it (Apps > App settings), an ad unit id a «/» (Apps > Ad units, one Interstitial and one
    /// Rewarded for each phone system). They are not secrets: every published app carries them.
    ///
    /// While any of a phone system's three lines is empty, that system runs on Google's own published test ids: real loading and
    /// showing, with ads marked «Test Ad», no account needed and no money. Every build that Ahmed or a tester plays stays
    /// on those: Google closes accounts for taps on real ads by their owner.
    /// </summary>
    public static class AdIds
    {
        // ------------------------------------------------------------ fill in from AdMob, for the store build only
        const string AndroidApp = "";                // ca-app-pub-0000000000000000~0000000000
        const string AndroidInterstitial = "";       // ca-app-pub-0000000000000000/0000000000
        const string AndroidVideo = "";              // ca-app-pub-0000000000000000/0000000000   (Rewarded)
        const string IosApp = "";                    // ca-app-pub-0000000000000000~0000000000
        const string IosInterstitial = "";           // ca-app-pub-0000000000000000/0000000000
        const string IosVideo = "";                  // ca-app-pub-0000000000000000/0000000000   (Rewarded)
        // ------------------------------------------------------------------------------

        // Google's test ids (developers.google.com/admob/unity/test-ads)
        const string TestAndroidApp = "ca-app-pub-3940256099942544~3347511713";
        const string TestAndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        const string TestAndroidVideo = "ca-app-pub-3940256099942544/5224354917";
        const string TestIosApp = "ca-app-pub-3940256099942544~1458002511";
        const string TestIosInterstitial = "ca-app-pub-3940256099942544/4411468910";
        const string TestIosVideo = "ca-app-pub-3940256099942544/1712485313";

        /// <summary>All three real ids are filled in (one without the others would mix a real app with test ads, or the other way round).</summary>
        public static bool Real(bool android) => android
            ? AndroidApp.Length > 0 && AndroidInterstitial.Length > 0 && AndroidVideo.Length > 0
            : IosApp.Length > 0 && IosInterstitial.Length > 0 && IosVideo.Length > 0;

        /// <summary>The app id, written into the built app by Editor/AdSetup.</summary>
        public static string App(bool android) => android
            ? (Real(true) ? AndroidApp : TestAndroidApp)
            : (Real(false) ? IosApp : TestIosApp);

        /// <summary>The full-screen ad between two days.</summary>
        public static string Interstitial(bool android) => android
            ? (Real(true) ? AndroidInterstitial : TestAndroidInterstitial)
            : (Real(false) ? IosInterstitial : TestIosInterstitial);

        /// <summary>The videos a player chooses to watch for a reward.</summary>
        public static string Video(bool android) => android
            ? (Real(true) ? AndroidVideo : TestAndroidVideo)
            : (Real(false) ? IosVideo : TestIosVideo);
    }
}
