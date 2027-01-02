# Ads setup (AdMob), Cube Fall v2.0 (11)

Ads were redone from scratch on Jan 2 2027. All ad code is in three files:

- `Assets/Scripts/AdsManager.cs`: start-up, banner, interstitial, rewarded
- `Assets/Scripts/AdsConfig.cs`: ad unit IDs and every rule (edit only this)
- `Assets/Scripts/AdContinueButton.cs`: "Continue" button with the AD icon
- `Assets/Scripts/BannerSpace.cs`: keeps the game above the bottom banner
- `Assets/Resources/AdIcon.png`: the AD icon

## How ads start
1. AdsManager creates itself before the first scene and stays alive.
2. The Google Mobile Ads SDK starts right away.
3. The consent form (Google UMP) runs at the same time. Shown, failed or
   never answering, it does not hold ads back.
4. Ads load as soon as the SDK is ready, or after 5 s even if it never answers.
5. Failed loads retry by themselves: 5 s, 10 s, 20 s, 40 s, then every 60 s.

## Where ads show
| Ad | Where |
|---|---|
| Banner (adaptive) | Game screen only, at the bottom, the whole time (none on Home). The camera zooms out a little so the whole level sits above the banner, the game's own background fills the space behind it, and the left/right touch areas move up. |
| Interstitial | Game over screen, every 2nd game over, at least 30 s after the last full-screen ad. |
| Rewarded | "Continue" button with an AD icon, right under the score on the game over box (score moved up, Restart/Home/Exit move down, the whole box shrinks to fit small screens). Once per run. Revives the player on a safe platform, score kept. Shows only while an ad is ready. |

## Ad units (AdMob app "Cube Fall", ca-app-pub-6028427207205871~3195526006)
- Banner `ca-app-pub-6028427207205871/3860561096`
- Interstitial `ca-app-pub-6028427207205871/4188063531`
- Rewarded `ca-app-pub-6028427207205871/3812459631`

## Testing
- The developer's phone (`502AE7752B379BBA8EC6D033FCC8FA22`) is a test device:
  it gets "Test Ad" ads from the real units. Every other phone gets real ads.
  Add more phones in `AdsConfig.TestDeviceIds`.
- Development Build = Google sample ad units on every phone.
- Logs: `adb logcat -s Unity` and look for `[AdsManager]`.
  Load errors show the code: 0 internal, 1 wrong ID, 2 network, 3 no fill.

## Build
Unity 6000.2.13f1 project (Unity Cloud target uses 6000.3.31f1), Android.
Signing keystore is NOT in this repo. Bump Version / Bundle Version Code
before each upload.
