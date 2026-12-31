/// <summary>
/// AdMob settings for this game. App ID is set in
/// Assets > Google Mobile Ads > Settings (already filled in).
/// Development builds always use Google's test ads.
/// </summary>
public static class AdsConfig
{
    // Real interstitial unit (already existed in the client's AdMob account).
    public const string AndroidInterstitialId = "ca-app-pub-6028427207205871/4188063531";

    // Rewarded unit (created Dec 31 2026).
    public const string AndroidRewardedId = "ca-app-pub-6028427207205871/3812459631";

    // Banner unit (created Dec 31 2026).
    public const string AndroidBannerId = "ca-app-pub-6028427207205871/3860561096";

    // Build Settings scene indexes where a banner is allowed (menus only, never gameplay).
    public static readonly int[] BannerSceneIndexes = { 0 };

    // Interstitial on every Nth game over, never more often than every N seconds.
    public const int InterstitialEveryNGameOvers = 2;
    public const float MinSecondsBetweenInterstitials = 45f;

    // Set true only to test test ads in a release build. Keep false for the store.
    public const bool ForceTestAds = false;
}
