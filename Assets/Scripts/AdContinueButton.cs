using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Continue (Watch Ad)" button on the game over panel.
///
/// The button is made at runtime by copying the panel's Restart button, so no
/// scene edit is needed. It is visible only while a rewarded ad is ready (it
/// appears by itself if the ad finishes loading while the panel is open).
///
///   AdContinueButton.Offer(gameOverUI, "restart", Revive);   // offer it
///   AdContinueButton.Withdraw(gameOverUI);                    // hide it
/// </summary>
public class AdContinueButton : MonoBehaviour
{
    Button button;
    Action onReward;
    bool offered;
    bool waitingForAd;

    public static void Offer(GameObject panel, string templateMethod, Action onReward)
    {
        var self = Get(panel, templateMethod);
        if (self == null) return;
        self.onReward = onReward;
        self.offered = true;
        self.waitingForAd = false;
        self.button.interactable = true;
        self.Refresh();
    }

    public static void Withdraw(GameObject panel)
    {
        if (panel == null) return;
        var self = panel.GetComponent<AdContinueButton>();
        if (self == null) return;
        self.offered = false;
        self.Refresh();
    }

    void Update() => Refresh();

    void Refresh()
    {
        if (button == null) return;
        bool show = offered && (waitingForAd || AdsManager.IsRewardedReady);
        if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
    }

    void OnClick()
    {
        if (!offered || waitingForAd) return;
        waitingForAd = true;
        button.interactable = false;

        AdsManager.ShowRewarded(
            onReward: () =>
            {
                waitingForAd = false;
                offered = false;
                button.interactable = true;
                Refresh();
                onReward?.Invoke();
            },
            onFailed: () =>
            {
                // Closed early or no ad: the button comes back when an ad is ready.
                waitingForAd = false;
                button.interactable = true;
                Refresh();
            });
    }

    static AdContinueButton Get(GameObject panel, string templateMethod)
    {
        if (panel == null) return null;
        var self = panel.GetComponent<AdContinueButton>();
        if (self == null) self = panel.AddComponent<AdContinueButton>();
        if (self.button != null) return self;

        Button template = FindButton(panel, templateMethod);
        if (template == null)
        {
            Debug.LogWarning("[AdsManager] No '" + templateMethod + "' button on " + panel.name +
                             ", Continue button not added");
            return null;
        }

        GameObject copy = Instantiate(template.gameObject, template.transform.parent);
        copy.name = "AdContinueButton";

        var rect = copy.GetComponent<RectTransform>();
        var templateRect = template.GetComponent<RectTransform>();
        if (rect != null && templateRect != null)
            rect.anchoredPosition = templateRect.anchoredPosition + new Vector2(0f, AdsConfig.ContinueButtonOffsetY);

        foreach (var t in copy.GetComponentsInChildren<TMP_Text>(true))
        {
            t.text = AdsConfig.ContinueButtonLabel;
            t.enableAutoSizing = true;
        }
        foreach (var t in copy.GetComponentsInChildren<Text>(true))
        {
            t.text = AdsConfig.ContinueButtonLabel;
            t.resizeTextForBestFit = true;
        }

        self.button = copy.GetComponent<Button>();
        // Drop the copied Restart click (persistent calls can't be removed, so
        // the whole event is replaced).
        self.button.onClick = new Button.ButtonClickedEvent();
        self.button.onClick.AddListener(self.OnClick);
        copy.SetActive(false);
        return self;
    }

    static Button FindButton(GameObject panel, string method)
    {
        foreach (var b in panel.GetComponentsInChildren<Button>(true))
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentMethodName(i) == method)
                    return b;
        return null;
    }
}
