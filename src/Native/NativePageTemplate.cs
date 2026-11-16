using System;
using UnityEngine;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal static class NativePageTemplate
    {
        private static GameObject storage;
        internal static Transform Source { get; private set; }
        internal static void Capture(FrontendRootMenu root)
        {
            if (Source != null || root == null) return;
            Transform source = root.transform.Find("FixedAspectRootCanvas/ScreenSpaceCanvas/GameOptions");
            if (source == null) throw new MissingMemberException("Native GameOptions frame unavailable.");
            storage = new GameObject("ModSettingsNativeTemplate", typeof(RectTransform));
            storage.SetActive(false); UnityEngine.Object.DontDestroyOnLoad(storage);
            try
            {
                GameObject copy = UnityEngine.Object.Instantiate(source.gameObject, storage.transform, false);
                copy.SetActive(false); NativeUi.Strip(copy); NativeTemplateComponents.Rebuild(copy); Source = copy.transform;
            }
            catch { Dispose(); throw; }
        }
        internal static Transform Host(RootMenu root)
        {
            Transform native = root.transform.Find("FixedAspectRootCanvas/ScreenSpaceCanvas");
            if (native != null) return native;
            // Lobby UI uses a world/camera canvas. An overlay nested beneath it inherits that
            // canvas's transforms and clipping; keep the scene-owned overlay at scene root.
            RectTransform rect = NativeUi.Rect(null, "ModSettingsCanvas", Vector2.zero, Vector2.one);
            Canvas canvas = rect.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            CanvasScaler scaler = rect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            rect.gameObject.AddComponent<GraphicRaycaster>(); return rect;
        }
        internal static void Dispose()
        { if (storage != null) UnityEngine.Object.Destroy(storage); storage = null; Source = null; }
    }
}
