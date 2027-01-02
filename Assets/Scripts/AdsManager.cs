using System;
using System.Collections;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// AdMob for Cube Fall: banner, interstitial and rewarded.
///
/// Start-up order (the important part):
///   1. The manager creates itself before the first scene and lives for the
///      whole app (DontDestroyOnLoad).
///   2. The Google Mobile Ads SDK is started right away.
///   3. The consent form (Google UMP / CMP) runs at the same time. Whether it
///      shows, fails, or never answers, it does NOT hold ads back.
///   4. Ads start loading when the SDK says it is ready, or after
///      AdsConfig.SdkInitTimeoutSeconds even if it never answers.
///   5. Failed loads retry by themselves (5 s, 10 s, 20 s, 40 s, then 60 s).
///
/// Every step is logged with the tag [AdsManager]:
///   adb logcat -s Unity | findstr AdsManager      (Windows)
///   adb logcat -s Unity | grep AdsManager         (Mac / Linux)
///
/// Game code calls only:
///   AdsManager.OnGameOver()                 game over screen appeared
///   AdsManager.ShowRewarded(onReward, onFailed)
///   AdsManager.IsRewardedReady
/// </summary>
public class AdsManager : MonoBehaviour
{
    const string Tag = "[AdsManager] ";

    // Google's public sample units (never earn money, always fill).
    const string SampleBannerId = "ca-app-pub-3940256099942544/9214589741";
    const string SampleInterstitialId = "ca-app-pub-3940256099942544/1033173712";
    const string SampleRewardedId = "ca-app-pub-3940256099942544/5224354917";

    static AdsManager instance;

    // ------------------------------------------------------------------ state

    bool sdkInitCalled;
    bool sdkReady;        // SDK answered the init call
    bool loadingStarted;  // ads may load (SDK ready, or timeout passed)

    BannerView banner;
    bool bannerLoaded;
    bool bannerWanted;
    bool bannerShown;
    int bannerHeightPx;
    AdPosition bannerPosition = AdPosition.Top;
    int bannerRetry;

    InterstitialAd interstitial;
    bool interstitialLoading;
    int interstitialRetry;

    RewardedAd rewarded;
    bool rewardedLoading;
    int rewardedRetry;

    bool fullScreenShowing;
    float lastFullScreenClosedAt = -9999f;
    int gameOversSinceInterstitial;

    // --------------------------------------------------------- main thread

    // SDK and consent callbacks can arrive on an Android thread. Everything
    // they do is queued and run here, on Unity's main thread.
    static readonly Queue<Action> queue = new Queue<Action>();

    static void OnMain(Action action)
    {
        if (action == null) return;
        lock (queue) queue.Enqueue(action);
    }

    void Update()
    {
        while (true)
        {
            Action next;
            lock (queue)
            {
                if (queue.Count == 0) return;
                next = queue.Dequeue();
            }
            try { next(); }
            catch (Exception e) { Debug.LogError(Tag + "Callback error: " + e); }
        }
    }

    // ------------------------------------------------------------ lifetime

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CreateOnLaunch()
    {
        if (instance != null) return;
        var go = new GameObject("AdsManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AdsManager>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        Log("Starting. App " + Application.identifier + " v" + Application.version +
            (UseSampleUnits ? " | SAMPLE ad units" : " | real ad units"));

        SafeRun("test devices", ApplyTestDevices);
        SafeRun("SDK init", InitSdk);
        StartCoroutine(InitTimeout());
        SafeRun("consent", StartConsent);   // runs alongside, never blocks ads
    }

    // ------------------------------------------------------------ SDK start

    static bool UseSampleUnits => AdsConfig.ForceSampleAdUnits || Debug.isDebugBuild;

    static string BannerId => UseSampleUnits ? SampleBannerId : AdsConfig.AndroidBannerId;
    static string InterstitialId => UseSampleUnits ? SampleInterstitialId : AdsConfig.AndroidInterstitialId;
    static string RewardedId => UseSampleUnits ? SampleRewardedId : AdsConfig.AndroidRewardedId;

    void ApplyTestDevices()
    {
        if (!AdsConfig.RegisterTestDevices || AdsConfig.TestDeviceIds.Length == 0) return;
        MobileAds.SetRequestConfiguration(new RequestConfiguration
        {
            TestDeviceIds = new List<string>(AdsConfig.TestDeviceIds)
        });
        Log("Test devices registered: " + string.Join(", ", AdsConfig.TestDeviceIds));
    }

    void InitSdk()
    {
        if (sdkInitCalled) return;
        sdkInitCalled = true;
        Log("Initializing Google Mobile Ads SDK");
        MobileAds.Initialize(status => OnMain(() =>
        {
            sdkReady = true;
            int adapters = 0;
            try
            {
                var map = status?.getAdapterStatusMap();
                if (map != null) adapters = map.Count;
            }
            catch { }
            Log("SDK initialized (" + adapters + " adapters)");
            StartLoading("SDK ready");
        }));
    }

    IEnumerator InitTimeout()
    {
        yield return new WaitForSecondsRealtime(AdsConfig.SdkInitTimeoutSeconds);
        if (!sdkReady)
        {
            LogWarn("SDK did not answer in " + AdsConfig.SdkInitTimeoutSeconds +
                    " s, loading ads anyway");
            StartLoading("timeout");
        }
    }

    void StartLoading(string why)
    {
        if (loadingStarted) return;
        loadingStarted = true;
        Log("Loading ads (" + why + ")");
        LoadInterstitial();
        LoadRewarded();
        ApplyBannerForScene(SceneManager.GetActiveScene());
    }

    // -------------------------------------------------------------- consent

    void StartConsent()
    {
        Log("Consent: requesting info");
        ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMain(() =>
        {
            if (updateError != null)
            {
                LogWarn("Consent: info update failed (" + updateError.Message + "). Ads continue.");
                return;
            }

            Log("Consent: status " + ConsentInformation.ConsentStatus);
            ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
            {
                if (formError != null)
                    LogWarn("Consent: form error (" + formError.Message + "). Ads continue.");
                else
                    Log("Consent: done, status " + ConsentInformation.ConsentStatus);
            }));
        }));
    }

    /// <summary>True for users (EEA / UK) who must be able to change their consent.</summary>
    public static bool PrivacyOptionsRequired
    {
        get
        {
            try
            {
                return ConsentInformation.PrivacyOptionsRequirementStatus ==
                       PrivacyOptionsRequirementStatus.Required;
            }
            catch { return false; }
        }
    }

    /// <summary>Opens the consent form again (for a "Privacy settings" button).</summary>
    public static void ShowPrivacyOptions()
    {
        try
        {
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) OnMain(() => LogWarn("Privacy options error: " + error.Message));
            });
        }
        catch (Exception e) { LogWarn("Privacy options failed: " + e.Message); }
    }

    // --------------------------------------------------------------- banner

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        ApplyBannerForScene(scene);

        // Game screen: the play area and the bottom controls move up above the banner.
        if (scene.buildIndex == AdsConfig.GameSceneIndex)
            new GameObject("BannerSpace").AddComponent<BannerSpace>();
    }

    void ApplyBannerForScene(Scene scene)
    {
        if (scene.buildIndex == AdsConfig.HomeSceneIndex) SetBanner(true, AdPosition.Top);
        else if (scene.buildIndex == AdsConfig.GameSceneIndex) SetBanner(true, AdPosition.Bottom);
        else SetBanner(false, bannerPosition);
    }

    /// <summary>
    /// Height of the banner on screen in pixels, or 0 while no banner is showing
    /// (not loaded yet, no fill, or hidden). BannerSpace uses it to keep the game
    /// above the banner.
    /// </summary>
    public static int BannerHeightPixels =>
        instance != null && instance.bannerShown && instance.bannerLoaded ? instance.bannerHeightPx : 0;

    void SetBanner(bool wanted, AdPosition position)
    {
        bannerWanted = wanted;
        if (!loadingStarted) return;   // applied again once loading starts

        SafeRun("banner", () =>
        {
            if (!wanted)
            {
                banner?.Hide();
                bannerShown = false;
                return;
            }

            if (banner == null)
            {
                bannerPosition = position;
                CreateAndLoadBanner();
            }
            else if (position != bannerPosition)
            {
                bannerPosition = position;
                banner.SetPosition(position);
            }
            banner.Show();
            bannerShown = true;
        });
    }

    void CreateAndLoadBanner()
    {
        AdSize size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
        banner = new BannerView(BannerId, size, bannerPosition);

        banner.OnBannerAdLoaded += () => OnMain(() =>
        {
            bannerLoaded = true;
            bannerRetry = 0;
            try { bannerHeightPx = Mathf.RoundToInt(banner.GetHeightInPixels()); }
            catch { bannerHeightPx = 0; }
            Log("Banner loaded (" + bannerHeightPx + " px high)");
            if (!bannerWanted) { banner?.Hide(); bannerShown = false; }
        });
        banner.OnBannerAdLoadFailed += error => OnMain(() =>
        {
            LogLoadError("Banner", error);
            if (!bannerLoaded) Retry(ref bannerRetry, "Banner", ReloadBanner);
        });
        banner.OnAdPaid += value => OnMain(() => Log("Banner paid event"));

        Log("Banner loading " + BannerId + " (" + bannerPosition + ")");
        banner.LoadAd(new AdRequest());
        if (!bannerWanted) { banner.Hide(); bannerShown = false; }
    }

    void ReloadBanner()
    {
        if (banner == null || bannerLoaded) return;
        Log("Banner loading again");
        SafeRun("banner reload", () => banner.LoadAd(new AdRequest()));
    }

    // --------------------------------------------------------- interstitial

    void LoadInterstitial()
    {
        if (!loadingStarted || interstitialLoading) return;
        if (interstitial != null && interstitial.CanShowAd()) return;

        interstitialLoading = true;
        string id = InterstitialId;
        Log("Interstitial loading " + id);

        SafeRun("interstitial load", () =>
            InterstitialAd.Load(id, new AdRequest(), (ad, error) => OnMain(() =>
            {
                interstitialLoading = false;
                if (error != null || ad == null)
                {
                    LogLoadError("Interstitial", error);
                    Retry(ref interstitialRetry, "Interstitial", LoadInterstitial);
                    return;
                }

                interstitialRetry = 0;
                interstitial?.Destroy();
                interstitial = ad;
                Log("Interstitial loaded");

                ad.OnAdFullScreenContentOpened += () => OnMain(() => Log("Interstitial opened"));
                ad.OnAdFullScreenContentClosed += () => OnMain(() =>
                {
                    Log("Interstitial closed");
                    FullScreenFinished();
                    DropInterstitial(ad);
                });
                ad.OnAdFullScreenContentFailed += showError => OnMain(() =>
                {
                    LogError("Interstitial could not show: " + Describe(showError));
                    FullScreenFinished();
                    DropInterstitial(ad);
                });
            })),
            onFail: () => { interstitialLoading = false; Retry(ref interstitialRetry, "Interstitial", LoadInterstitial); });
    }

    void DropInterstitial(InterstitialAd ad)
    {
        ad.Destroy();
        if (interstitial == ad) interstitial = null;
        LoadInterstitial();
    }

    /// <summary>Call when the game over screen appears.</summary>
    public static void OnGameOver()
    {
        if (instance == null) return;
        var self = instance;
        self.gameOversSinceInterstitial++;

        if (self.gameOversSinceInterstitial < AdsConfig.InterstitialEveryNGameOvers)
        {
            Log("Game over " + self.gameOversSinceInterstitial + "/" +
                AdsConfig.InterstitialEveryNGameOvers + ", no interstitial this time");
            return;
        }

        if (self.TryShowInterstitial("game over"))
            self.gameOversSinceInterstitial = 0;
        // If it was not ready, the next game over tries again.
    }

    bool TryShowInterstitial(string reason)
    {
        if (fullScreenShowing) return false;

        float since = Time.realtimeSinceStartup - lastFullScreenClosedAt;
        if (since < AdsConfig.MinSecondsBetweenInterstitials)
        {
            Log("Interstitial skipped (" + reason + "): last ad was " + Mathf.RoundToInt(since) + " s ago");
            return false;
        }

        if (interstitial == null || !interstitial.CanShowAd())
        {
            Log("Interstitial not ready (" + reason + ")" + (interstitialLoading ? ", still loading" : ", loading now"));
            LoadInterstitial();
            return false;
        }

        Log("Interstitial showing (" + reason + ")");
        fullScreenShowing = true;
        try { interstitial.Show(); }
        catch (Exception e)
        {
            LogError("Interstitial show crashed: " + e.Message);
            fullScreenShowing = false;
            return false;
        }
        return true;
    }

    // -------------------------------------------------------------- rewarded

    void LoadRewarded()
    {
        if (!loadingStarted || rewardedLoading) return;
        if (rewarded != null && rewarded.CanShowAd()) return;

        rewardedLoading = true;
        string id = RewardedId;
        Log("Rewarded loading " + id);

        SafeRun("rewarded load", () =>
            RewardedAd.Load(id, new AdRequest(), (ad, error) => OnMain(() =>
            {
                rewardedLoading = false;
                if (error != null || ad == null)
                {
                    LogLoadError("Rewarded", error);
                    Retry(ref rewardedRetry, "Rewarded", LoadRewarded);
                    return;
                }

                rewardedRetry = 0;
                rewarded?.Destroy();
                rewarded = ad;
                Log("Rewarded loaded");
            })),
            onFail: () => { rewardedLoading = false; Retry(ref rewardedRetry, "Rewarded", LoadRewarded); });
    }

    public static bool IsRewardedReady =>
        instance != null && !instance.fullScreenShowing &&
        instance.rewarded != null && instance.rewarded.CanShowAd();

    /// <summary>
    /// Shows a rewarded ad. onReward runs only if the player watched it to the
    /// end; onFailed runs if nothing could be shown or the player closed early.
    /// Both run on the main thread, after the ad is closed.
    /// </summary>
    public static void ShowRewarded(Action onReward, Action onFailed = null)
    {
        if (instance == null) { onFailed?.Invoke(); return; }
        var self = instance;

        if (!IsRewardedReady)
        {
            Log("Rewarded not ready");
            self.LoadRewarded();
            onFailed?.Invoke();
            return;
        }

        var ad = self.rewarded;
        bool earned = false;

        ad.OnAdFullScreenContentOpened += () => OnMain(() => Log("Rewarded opened"));
        ad.OnAdFullScreenContentClosed += () => OnMain(() =>
        {
            Log("Rewarded closed, reward earned: " + earned);
            self.FullScreenFinished();
            self.DropRewarded(ad);
            if (earned) onReward?.Invoke();
            else onFailed?.Invoke();
        });
        ad.OnAdFullScreenContentFailed += showError => OnMain(() =>
        {
            LogError("Rewarded could not show: " + Describe(showError));
            self.FullScreenFinished();
            self.DropRewarded(ad);
            onFailed?.Invoke();
        });

        Log("Rewarded showing");
        self.fullScreenShowing = true;
        try
        {
            ad.Show(reward => OnMain(() =>
            {
                earned = true;
                Log("Reward earned");
            }));
        }
        catch (Exception e)
        {
            LogError("Rewarded show crashed: " + e.Message);
            self.fullScreenShowing = false;
            onFailed?.Invoke();
        }
    }

    void DropRewarded(RewardedAd ad)
    {
        ad.Destroy();
        if (rewarded == ad) rewarded = null;
        LoadRewarded();
    }

    // --------------------------------------------------------------- helpers

    void FullScreenFinished()
    {
        fullScreenShowing = false;
        lastFullScreenClosedAt = Time.realtimeSinceStartup;
    }

    void Retry(ref int count, string format, Action load)
    {
        count++;
        // 5, 10, 20, 40, then every 60 seconds.
        float delay = Mathf.Min(60f, 5f * Mathf.Pow(2f, count - 1));
        Log(format + " retry #" + count + " in " + delay + " s");
        StartCoroutine(RetryAfter(delay, load));
    }

    IEnumerator RetryAfter(float delay, Action load)
    {
        // Realtime: the game pauses with Time.timeScale = 0.
        yield return new WaitForSecondsRealtime(delay);
        SafeRun("retry", load);
    }

    static void SafeRun(string what, Action action, Action onFail = null)
    {
        try { action(); }
        catch (Exception e)
        {
            LogError(what + " failed: " + e);
            try { onFail?.Invoke(); } catch { }
        }
    }

    static void LogLoadError(string format, LoadAdError error)
    {
        if (error == null)
        {
            LogError(format + " load failed: no ad and no error");
            return;
        }
        // Codes: 0 internal, 1 invalid request (wrong ID or app ID),
        // 2 network, 3 no fill (AdMob had no ad: new app, limits, caps).
        string response = "";
        try { response = " | " + error.GetResponseInfo(); } catch { }
        LogError(format + " load failed: code " + error.GetCode() + " " + error.GetMessage() + response);
    }

    static string Describe(AdError error) =>
        error == null ? "unknown" : error.GetCode() + " " + error.GetMessage();

    static void Log(string message) => Debug.Log(Tag + message);
    static void LogWarn(string message) => Debug.LogWarning(Tag + message);
    static void LogError(string message) => Debug.LogError(Tag + message);
}
