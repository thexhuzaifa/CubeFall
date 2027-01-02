using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Continue" button with an AD icon on the game over box (rewarded ad), and
/// the layout of that box.
///
/// The button is made at runtime by copying the box's Restart button, so no
/// scene edit is needed. Layout, top to bottom: title, score (moved up a
/// little), Continue, then Restart, Home and Exit (moved down while Continue
/// shows). The whole box shrinks to fit the screen above the banner, so
/// nothing is cut off on small or short screens. Continue is visible only
/// while a rewarded ad is ready (it appears by itself if the ad loads while
/// the box is open).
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

    RectTransform box;          // the game over box (parent of Restart)
    RectTransform boxParent;    // the full-screen canvas area around it
    Canvas canvas;
    Vector3 boxScale = Vector3.one;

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
        FitBoxToScreen();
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

    // Shrinks the whole box (never grows it) so it fits the screen above the banner.
    void FitBoxToScreen()
    {
        if (box == null || boxParent == null) return;

        float scaleFactor = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        float bannerUnits = BannerSpace.ReservedPixels / scaleFactor;

        Rect area = boxParent.rect;
        float availableWidth = area.width * 0.94f;
        float availableHeight = (area.height - 2f * bannerUnits) * 0.94f;

        // Content height: the box itself, plus whatever sticks out below it.
        float top = box.rect.height * 0.5f;
        float bottom = -box.rect.height * 0.5f;
        foreach (var m in movedButtons)
        {
            if (m.rect == null) continue;
            float y = m.rect.anchoredPosition.y - m.rect.rect.height * 0.5f;
            if (y < bottom) bottom = y;
        }
        float contentHeight = top - bottom;
        float contentWidth = box.rect.width;
        if (contentHeight <= 1f || contentWidth <= 1f) return;

        float fit = Mathf.Min(1f, availableWidth / contentWidth, availableHeight / contentHeight);
        box.localScale = new Vector3(boxScale.x * fit, boxScale.y * fit, boxScale.z);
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
        self.box = template.transform.parent as RectTransform;
        self.boxParent = self.box != null ? self.box.parent as RectTransform : null;
        self.canvas = panel.GetComponentInParent<Canvas>();
        if (self.canvas != null) self.canvas = self.canvas.rootCanvas;
        if (self.box != null) self.boxScale = self.box.localScale;

        float templateHeight = templateRect != null && templateRect.rect.height > 1f ? templateRect.rect.height : 54f;
        float height = templateHeight * 1.18f;
        float boxWidth = self.box != null && self.box.rect.width > 1f ? self.box.rect.width : 346f;
        float width = Mathf.Min(boxWidth * 0.78f, Mathf.Max(templateRect != null ? templateRect.rect.width : 180f, 250f));
        self.shift = height;

        // Score moves up a little.
        if (self.box != null)
        {
            foreach (Transform child in self.box)
            {
                if (!child.name.ToLowerInvariant().Contains("score")) continue;
                var r = child as RectTransform;
                if (r != null) r.anchoredPosition += new Vector2(0f, AdsConfig.GameOverScoreRaise);
            }
        }

        // Restart and every button under it (Home, Exit) move down while Continue shows.
        if (templateRect != null && self.box != null)
        {
            foreach (Transform sibling in self.box)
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
        if (rect != null && templateRect != null)
        {
            rect.sizeDelta = new Vector2(width, height);
            // Between the raised score and where Restart was.
            rect.anchoredPosition = templateRect.anchoredPosition + new Vector2(0f, templateHeight * 0.75f);
        }

        AddIconAndLabel(copy, width, height);

        self.button = copy.GetComponent<Button>();
        // Drop the copied Restart click (persistent calls can't be removed, so
        // the whole event is replaced).
        self.button.onClick = new Button.ButtonClickedEvent();
        self.button.onClick.AddListener(self.OnClick);
        copy.SetActive(false);
        return self;
    }

    static void AddIconAndLabel(GameObject buttonObject, float width, float height)
    {
        Sprite icon = LoadIcon();
        float pad = height * 0.16f;
        float iconHeight = height * 0.6f;
        float iconWidth = icon != null ? iconHeight * icon.rect.width / icon.rect.height : 0f;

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

        float left = icon != null ? pad * 2f + iconWidth : pad;
        foreach (var t in buttonObject.GetComponentsInChildren<TMP_Text>(true))
        {
            t.text = AdsConfig.ContinueButtonLabel;
            t.enableAutoSizing = true;
            t.fontSizeMin = 8f;
            t.alignment = TextAlignmentOptions.Center;
            PlaceLabel(t.rectTransform, left, pad, height);
        }
        foreach (var t in buttonObject.GetComponentsInChildren<Text>(true))
        {
            t.text = AdsConfig.ContinueButtonLabel;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 8;
            t.resizeTextMaxSize = Mathf.Max(t.fontSize, 26);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.alignment = TextAnchor.MiddleCenter;
            PlaceLabel(t.rectTransform, left, pad, height);
        }
    }

    // The label fills the button to the right of the icon.
    static void PlaceLabel(RectTransform r, float left, float right, float height)
    {
        if (r == null) return;
        r.anchorMin = new Vector2(0f, 0f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.offsetMin = new Vector2(left, height * 0.1f);
        r.offsetMax = new Vector2(-right, -height * 0.1f);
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
