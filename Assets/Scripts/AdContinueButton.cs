using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Continue" button with an AD icon on the game over panel (rewarded ad).
///
/// The button is made at runtime by copying the panel's Restart button, so no
/// scene edit is needed. It takes Restart's place right under the score, and
/// Restart, Home and Exit move down while it shows. It is visible only while a
/// rewarded ad is ready (it appears by itself if the ad loads while the panel
/// is open).
///
///   AdContinueButton.Offer(gameOverUI, "restart", Revive);   // offer it
///   AdContinueButton.Withdraw(gameOverUI);                    // hide it
/// </summary>
public class AdContinueButton : MonoBehaviour
{
    struct Moved
    {
        public RectTransform rect;
        public Vector2 position;
    }

    Button button;
    Action onReward;
    bool offered;
    bool waitingForAd;
    bool layoutOpen;
    float shift;
    readonly List<Moved> movedButtons = new List<Moved>();

    static Sprite iconSprite;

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
        SetLayout(show);
    }

    // Restart, Home and Exit move down to make room while Continue shows.
    void SetLayout(bool open)
    {
        if (open == layoutOpen) return;
        layoutOpen = open;
        foreach (var m in movedButtons)
            if (m.rect != null)
                m.rect.anchoredPosition = open ? m.position - new Vector2(0f, shift) : m.position;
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

        var templateRect = template.GetComponent<RectTransform>();
        float height = templateRect != null && templateRect.rect.height > 1f ? templateRect.rect.height : 54f;
        self.shift = height * 1.4f;

        // Restart and every button under it (Home, Exit) move down while Continue shows.
        if (templateRect != null)
        {
            foreach (Transform sibling in template.transform.parent)
            {
                var r = sibling as RectTransform;
                if (r == null || sibling.GetComponent<Button>() == null) continue;
                if (r.anchoredPosition.y <= templateRect.anchoredPosition.y + 0.5f)
                    self.movedButtons.Add(new Moved { rect = r, position = r.anchoredPosition });
            }
        }

        GameObject copy = Instantiate(template.gameObject, template.transform.parent);
        copy.name = "AdContinueButton";
        var rect = copy.GetComponent<RectTransform>();
        if (rect != null && templateRect != null) rect.anchoredPosition = templateRect.anchoredPosition;

        AddIconAndLabel(copy, height);

        self.button = copy.GetComponent<Button>();
        // Drop the copied Restart click (persistent calls can't be removed, so
        // the whole event is replaced).
        self.button.onClick = new Button.ButtonClickedEvent();
        self.button.onClick.AddListener(self.OnClick);
        copy.SetActive(false);
        return self;
    }

    static void AddIconAndLabel(GameObject buttonObject, float height)
    {
        Sprite icon = LoadIcon();
        float iconHeight = height * 0.62f;
        float iconWidth = icon != null ? iconHeight * icon.rect.width / icon.rect.height : 0f;
        float pad = height * 0.18f;

        if (icon != null)
        {
            var go = new GameObject("AdIcon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(buttonObject.transform, false);
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
            r.pivot = new Vector2(0f, 0.5f);
            r.sizeDelta = new Vector2(iconWidth, iconHeight);
            r.anchoredPosition = new Vector2(pad, 0f);
            var image = go.GetComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        // The label sits to the right of the icon.
        float left = icon != null ? pad + iconWidth + pad * 0.5f : 0f;
        foreach (var t in buttonObject.GetComponentsInChildren<TMP_Text>(true))
        {
            t.text = AdsConfig.ContinueButtonLabel;
            t.enableAutoSizing = true;
            ShiftLeftEdge(t.rectTransform, left);
        }
        foreach (var t in buttonObject.GetComponentsInChildren<Text>(true))
        {
            t.text = AdsConfig.ContinueButtonLabel;
            t.resizeTextForBestFit = true;
            ShiftLeftEdge(t.rectTransform, left);
        }
    }

    static void ShiftLeftEdge(RectTransform r, float left)
    {
        if (r == null || left <= 0f) return;
        // Works for stretched and fixed-size labels: move the left edge right.
        r.offsetMin = new Vector2(r.offsetMin.x + left, r.offsetMin.y);
    }

    static Sprite LoadIcon()
    {
        if (iconSprite != null) return iconSprite;
        var texture = Resources.Load<Texture2D>(AdsConfig.ContinueIconResource);
        if (texture == null)
        {
            Debug.LogWarning("[AdsManager] Ad icon not found in Resources");
            return null;
        }
        iconSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                                   new Vector2(0.5f, 0.5f), 100f);
        return iconSprite;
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
