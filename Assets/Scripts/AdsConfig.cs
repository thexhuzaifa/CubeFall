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
    // Home screen (build index 0): no banner.
    // Game screen (build index 1): banner at the bottom the whole time. The
    // play area and the left/right touch areas move up so the game starts
    // just above the banner, and the game's background fills the space behind
    // it (see BannerSpace.cs).
    public const int HomeSceneIndex = 0;
    public const int GameSceneIndex = 1;
    // Small gap between the banner and the game, in inches (about 1.5 mm).
    public const float BannerGapInches = 0.06f;

    // ---- Interstitial ----
    // Shown on the game over screen, on every Nth game over, and never sooner
    // than this many seconds after the last full-screen ad.
    public const int InterstitialEveryNGameOvers = 2;
    public const float MinSecondsBetweenInterstitials = 30f;

    // ---- Rewarded ----
    // "Continue" button with an AD icon on the game over screen, once per run.
    // It sits right under the score; Restart, Home and Exit move down while it
    // shows, and the whole game over box shrinks to fit small screens.
    // The icon is Assets/Resources/AdIcon.png.
    public const string ContinueButtonLabel = "Continue";
    public const string ContinueIconResource = "AdIcon";
    // How far the score on the game over box moves up (canvas units).
    public const float GameOverScoreRaise = 35f;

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
