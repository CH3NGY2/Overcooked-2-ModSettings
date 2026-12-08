using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed class ModPin : MonoBehaviour, IPointerClickHandler
    {
        internal T17Button Owner;
        internal T17Text Title;
        internal string Guid;
        private NativePage page;
        private Image selectedMark, pinnedMark;
        private Color titleColor;

        internal static ModPin Create(NativePage page, T17Button owner, string guid)
        {
            ModPin row = owner.gameObject.AddComponent<ModPin>();
            row.page = page; row.Owner = owner; row.Guid = guid;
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

        internal void Refresh(bool selected, bool pinned)
        {
            if (selectedMark != null)
            {
                selectedMark.enabled = selected;
                selectedMark.color = page.Palette.Highlight;
                pinnedMark.enabled = pinned || PinnedMods.IsFixed(Guid);
                pinnedMark.color = new Color(1, .83f, .28f);
            }
            Title.color = pinned || PinnedMods.IsFixed(Guid) ? new Color(1, .83f, .28f) : titleColor;
            SettingsControlFeedback feedback = Owner.GetComponent<SettingsControlFeedback>();
            if (feedback != null) feedback.RefreshState();
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Right && !PinnedMods.IsFixed(Guid))
                page.OpenPinMenu(Guid, data.position);
        }
    }
}
