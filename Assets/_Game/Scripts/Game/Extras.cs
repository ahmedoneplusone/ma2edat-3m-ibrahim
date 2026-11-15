namespace Maeda
{
    /// <summary>Things outside the levels: daily reward, daily challenges, outfits and cart decorations.</summary>
    public static partial class Extras
    {
        /// <summary>Registers the extras' saved values with the cloud save.</summary>
        public static void TrackCloud() { TrackDaily(); TrackLooks(); TrackAchievements(); }

        static partial void TrackDaily();
        static partial void TrackLooks();
        static partial void TrackAchievements();
    }
}
