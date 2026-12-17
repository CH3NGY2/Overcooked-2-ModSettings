using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed class ModPin : MonoBehaviour, IPointerClickHandler
    {
        internal T17Button Owner;
        internal T17Text Title;
        internal string Guid, Category;
        internal bool CanToggle { get { return Category != null || !PinnedMods.IsFixed(Guid); } }
        internal bool IsSelected { get { return page.IsActiveNavigation(Guid, Category); } }
        internal bool IsPinned { get { return page.IsPinned(Guid, Category); } }
        private static readonly Color PinnedColor = new Color(1, .83f, .28f);
        private NativePage page;
        private Image selectedMark, pinnedMark;
        private Color titleColor;

        internal static ModPin Create(NativePage page, T17Button owner, string guid)
        { return Create(page, owner, guid, null); }
        internal static ModPin Create(NativePage page, T17Button owner, string guid, string category)
        {
            ModPin row = owner.gameObject.AddComponent<ModPin>();
            row.page = page; row.Owner = owner; row.Guid = guid; row.Category = category;
            row.Title = owner.GetComponentInChildren<T17Text>(true);
            row.titleColor = row.Title.color;
            row.selectedMark = CreateMark(owner.transform, "SelectedMark", 2);
            row.pinnedMark = CreateMark(owner.transform, "PinnedMark", 7);
            return row;
        }

        private static Image CreateMark(Transform parent, string name, float x)
        {
            RectTransform rect = NativeUi.Rect(parent, name, new Vector2(0, .5f), new Vector2(0, .5f));
            rect.sizeDelta = new Vector2(4, 28); rect.anchoredPosition = new Vector2(x, 0);
            Image image = rect.gameObject.AddComponent<Image>(); image.raycastTarget = false;
            return image;
        }

        internal void Refresh()
        {
            bool pinned = !CanToggle || IsPinned;
            selectedMark.enabled = IsSelected;
            selectedMark.color = page.Palette.Highlight;
            pinnedMark.enabled = pinned;
            pinnedMark.color = PinnedColor;
            Title.color = pinned ? PinnedColor : titleColor;
            SettingsControlFeedback feedback = Owner.GetComponent<SettingsControlFeedback>();
            if (feedback != null) feedback.RefreshState();
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Right && CanToggle)
                page.OpenPinMenu(this, data.position);
        }
    }
}
