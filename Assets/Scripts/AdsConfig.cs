/// <summary>
/// AdMob settings for Cube Fall (AdMob app "Cube Fall",
/// ca-app-pub-6028427207205871~3195526006). The App ID itself is set in
/// Assets > Google Mobile Ads > Settings.
/// </summary>
public static class AdsConfig
{
    // ---- Real ad units (all under the Cube Fall AdMob app) ----
    public const string AndroidBannerId = "ca-app-pub-6028427207205871/3860561096";
    public const string AndroidInterstitialId = "ca-app-pub-6028427207205871/4188063531";
    public const string AndroidRewardedId = "ca-app-pub-6028427207205871/3812459631";

    // ---- Start-up ----
    // Ads start loading as soon as the SDK says it is ready, or after this many
    // seconds even if it never answers. Consent (UMP) never holds ads back.
    public const float SdkInitTimeoutSeconds = 5f;

    // ---- Banner ----
    // Home screen (build index 0): banner at the top, always.
    // Game screen (build index 1): no banner while playing (it would cover the
    // top spikes or the left/right touch areas); a bottom banner shows only on
    // the game over and pause screens.
    public const int HomeSceneIndex = 0;
    public const int GameSceneIndex = 1;

    // ---- Interstitial ----
    // Shown on the game over screen, on every Nth game over, and never sooner
    // than this many seconds after the last full-screen ad.
    public const int InterstitialEveryNGameOvers = 2;
    public const float MinSecondsBetweenInterstitials = 30f;

    // ---- Rewarded ----
    // "Continue (Watch Ad)" on the game over screen, once per run.
    public const string ContinueButtonLabel = "Continue (Watch Ad)";
    // Where the Continue button goes, measured up from the Restart button
    // (between the "Game Over" title and the score).
    public const float ContinueButtonOffsetY = 148f;

    // ---- Testing ----
    // Devices listed here always get Google test ads (real ad units, marked
    // "Test Ad"), so the developer can check every ad without risk to the
    // AdMob account. Every other phone gets real ads. The id is the one the
    // SDK prints in logcat ("Use RequestConfiguration.Builder().setTestDeviceIds").
    public const bool RegisterTestDevices = true;
    public static readonly string[] TestDeviceIds =
    {
        "502AE7752B379BBA8EC6D033FCC8FA22", // developer's phone
    };

    // true = use Google's sample ad units on every phone. Keep false for the
    // store. Development Builds use the sample units automatically.
    public const bool ForceSampleAdUnits = false;
}
