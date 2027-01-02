using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Game screen only (AdsManager adds it when the Game scene loads).
///
/// Keeps the game above the bottom banner so the banner never covers the
/// play area or the controls, without any black strip:
///   - the camera zooms out a little and moves down, so the whole level
///     (top spikes included) fits in the part of the screen above the banner;
///   - the scrolling background grows by the same amount, so the game's own
///     background fills the whole screen, behind the banner too;
///   - UI anchored to the bottom of the screen (the left/right touch areas)
///     moves up by the banner height.
/// When there is no banner (not loaded, no fill), everything is as before.
/// </summary>
public class BannerSpace : MonoBehaviour
{
    struct BottomUi
    {
        public RectTransform rect;
        public Vector2 position;
        public Canvas canvas;
    }

    Camera gameCamera;
    float originalSize;
    Vector3 originalCameraPosition;

    Transform background;
    Vector3 originalBackgroundScale;
    Vector3 originalBackgroundPosition;

    readonly List<BottomUi> bottomUi = new List<BottomUi>();
    int appliedPx = -1;
    int appliedScreenHeight;

    void Start()
    {
        gameCamera = Camera.main;
        if (gameCamera != null)
        {
            originalSize = gameCamera.orthographicSize;
            originalCameraPosition = gameCamera.transform.position;
        }

        var scroller = FindFirstObjectByType<BGscroll>();
        if (scroller != null)
        {
            background = scroller.transform;
            originalBackgroundScale = background.localScale;
            originalBackgroundPosition = background.position;
        }

        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            foreach (Transform child in canvas.transform)
            {
                var rect = child as RectTransform;
                if (rect == null) continue;
                bool bottomAnchored = rect.anchorMin.y < 0.01f && rect.anchorMax.y < 0.01f;
                if (bottomAnchored)
                    bottomUi.Add(new BottomUi { rect = rect, position = rect.anchoredPosition, canvas = canvas });
            }
        }
        Debug.Log("[AdsManager] BannerSpace ready: " + bottomUi.Count + " bottom UI items, background " +
                  (background != null ? "found" : "not found"));
    }

    /// <summary>Banner height plus a small gap, in screen pixels (0 = no banner).</summary>
    public static int ReservedPixels
    {
        get
        {
            int px = AdsManager.BannerHeightPixels;
            if (px <= 0) return 0;
            float dpi = Screen.dpi > 0 ? Screen.dpi : 320f;
            return px + Mathf.RoundToInt(dpi * AdsConfig.BannerGapInches);
        }
    }

    void LateUpdate()
    {
        int px = ReservedPixels;

        // UI: applied every frame because a canvas' scale can change after start.
        foreach (var ui in bottomUi)
        {
            if (ui.rect == null) continue;
            float scale = ui.canvas != null && ui.canvas.scaleFactor > 0f ? ui.canvas.scaleFactor : 1f;
            ui.rect.anchoredPosition = ui.position + new Vector2(0f, px / scale);
        }

        if (px == appliedPx && Screen.height == appliedScreenHeight) return;
        appliedPx = px;
        appliedScreenHeight = Screen.height;

        float cut = Mathf.Clamp(px / (float)Mathf.Max(1, Screen.height), 0f, 0.3f);
        float zoom = 1f / (1f - cut);

        if (gameCamera != null && gameCamera.orthographic)
        {
            float size = originalSize * zoom;
            // Keep the top edge where it was; the extra view goes at the bottom, under the banner.
            Vector3 p = originalCameraPosition;
            p.y = originalCameraPosition.y + originalSize - size;
            gameCamera.orthographicSize = size;
            gameCamera.transform.position = p;

            if (background != null)
            {
                background.localScale = new Vector3(originalBackgroundScale.x * zoom,
                                                    originalBackgroundScale.y * zoom,
                                                    originalBackgroundScale.z);
                Vector3 b = originalBackgroundPosition;
                b.y += p.y - originalCameraPosition.y;
                background.position = b;
            }
        }

        Debug.Log("[AdsManager] Game area moved up by " + px + " px for the banner");
    }

    void OnDestroy()
    {
        if (gameCamera != null)
        {
            gameCamera.orthographicSize = originalSize;
            gameCamera.transform.position = originalCameraPosition;
        }
        if (background != null)
        {
            background.localScale = originalBackgroundScale;
            background.position = originalBackgroundPosition;
        }
    }
}
