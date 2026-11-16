using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed class ModPin : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal T17Button Owner, Button;
        internal string Guid;
        private NativePage page;
        private CanvasGroup visibility;
        private Image icon;
        private static Sprite outline, filled;
        internal static ModPin Create(NativePage page, T17Button owner, string guid)
        {
            ModPin pin = owner.gameObject.AddComponent<ModPin>(); pin.page = page; pin.Owner = owner; pin.Guid = guid;
            RectTransform root = NativeUi.Rect(owner.transform, "Pin", new Vector2(1, .5f), new Vector2(1, .5f));
            root.sizeDelta = new Vector2(42, 42); root.anchoredPosition = new Vector2(-27, 0);
            Image hit = NativeUi.Backer(root, Color.white);
            pin.Button = root.gameObject.AddComponent<T17Button>(); pin.Button.targetGraphic = hit;
            pin.Button.SetEventSystem(page.Domain); pin.Button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = pin.Button.colors;
            colors.normalColor = Color.clear; colors.highlightedColor = new Color(.12f, .28f, .40f, .9f);
            colors.pressedColor = new Color(.08f, .22f, .33f, 1); colors.fadeDuration = .08f; pin.Button.colors = colors;
            pin.visibility = root.gameObject.AddComponent<CanvasGroup>();
            pin.visibility.interactable = true;
            RectTransform image = NativeUi.Rect(root, "Icon", new Vector2(.5f, .5f), new Vector2(.5f, .5f));
            image.sizeDelta = new Vector2(28, 28); pin.icon = image.gameObject.AddComponent<Image>();
            pin.icon.raycastTarget = false; pin.icon.preserveAspect = true;
            if (outline == null) outline = Load("PinOutline"); if (filled == null) filled = Load("PinFilled");
            pin.Button.onClick.AddListener(delegate { page.TogglePin(guid); });
            pin.Button.OnButtonSelect += delegate { page.RefreshPins(); };
            owner.OnButtonSelect += delegate { page.RefreshPins(); };
            RowFocus focus = root.gameObject.AddComponent<RowFocus>(); focus.Row = owner.GetComponent<RectTransform>(); focus.Column = page.Left;
            focus.Selected = page.PinSelected;
            return pin;
        }
        internal void Show(bool visible, bool pinned)
        {
            visibility.alpha = visible ? 1 : 0; visibility.blocksRaycasts = visible;
            icon.sprite = pinned ? filled : outline; icon.color = pinned ? new Color(1, .83f, .28f) : Color.white;
        }
        public void OnPointerEnter(PointerEventData data) { page.HoverPin(this); }
        public void OnPointerExit(PointerEventData data)
        {
            GameObject hit = data.pointerCurrentRaycast.gameObject;
            if (hit == null || !hit.transform.IsChildOf(transform)) page.LeavePin(this);
        }
        private static Sprite Load(string name)
        {
            byte[] data;
            using (Stream stream = typeof(ModPin).Assembly.GetManifestResourceStream("OC2ModSettings.Assets." + name + ".png"))
            {
                if (stream == null) throw new InvalidOperationException("Missing pin icon: " + name);
                using (BinaryReader reader = new BinaryReader(stream)) data = reader.ReadBytes((int)stream.Length);
            }
            Texture2D texture = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            if (!ImageConversion.LoadImage(texture, data, true)) { Destroy(texture); throw new InvalidOperationException("Invalid pin icon: " + name); }
            texture.name = "ModSettings_" + name; texture.filterMode = FilterMode.Bilinear; texture.wrapMode = TextureWrapMode.Clamp;
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            DontDestroyOnLoad(texture); DontDestroyOnLoad(sprite); return sprite;
        }
        internal static void DisposeIcons()
        {
            foreach (Sprite sprite in new Sprite[] { outline, filled }) if (sprite != null) { Destroy(sprite.texture); Destroy(sprite); }
            outline = filled = null;
        }
    }
}
