using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Game screen only (AdsManager adds it when the Game scene loads).
///
/// Keeps the game above the bottom banner so the banner never covers the
/// play area or the controls:
///   - the main camera draws only in the part of the screen above the banner
///     (the whole level stays visible, a little smaller, top spikes included);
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
    Rect originalViewport;
    Camera fillCamera;   // clears the strip under the game to black
    readonly List<BottomUi> bottomUi = new List<BottomUi>();
    int appliedPx = -1;
    int appliedScreenHeight;

    void Start()
    {
        gameCamera = Camera.main;
        if (gameCamera != null) originalViewport = gameCamera.rect;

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
        Debug.Log("[AdsManager] BannerSpace ready: " + bottomUi.Count + " bottom UI items");
    }

    void LateUpdate()
    {
        int px = AdsManager.BannerHeightPixels;
        if (px > 0)
        {
            float dpi = Screen.dpi > 0 ? Screen.dpi : 320f;
            px += Mathf.RoundToInt(dpi * AdsConfig.BannerGapInches);
        }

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

        if (gameCamera != null)
        {
            float cut = Mathf.Clamp(px / (float)Mathf.Max(1, Screen.height), 0f, 0.3f);
            gameCamera.rect = new Rect(originalViewport.x, originalViewport.y + cut,
                                       originalViewport.width, originalViewport.height - cut);
        }

        SetFillCamera(px > 0);
        Debug.Log("[AdsManager] Game area moved up by " + px + " px for the banner");
    }

    void SetFillCamera(bool on)
    {
        if (on && fillCamera == null && gameCamera != null)
        {
            var go = new GameObject("BannerStripCamera");
            go.transform.SetParent(transform, false);
            fillCamera = go.AddComponent<Camera>();
            fillCamera.clearFlags = CameraClearFlags.SolidColor;
            fillCamera.backgroundColor = Color.black;
            fillCamera.cullingMask = 0;
            fillCamera.depth = gameCamera.depth - 1;
            fillCamera.orthographic = true;
        }
        if (fillCamera != null) fillCamera.enabled = on;
    }

    void OnDestroy()
    {
        if (gameCamera != null) gameCamera.rect = originalViewport;
    }
}
