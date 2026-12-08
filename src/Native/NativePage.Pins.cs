using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed partial class NativePage
    {
        private PinnedMods pinned;
        private int pinRevision;
        private PinContextMenu pinMenu;
        private int CompareMods(ModConfig a, ModConfig b)
        { return pinned.Compare(a, b); }
        internal void TogglePin(string guid)
        {
            if (PinnedMods.IsFixed(guid)) return;
            CommitResult result = pinned.Toggle(guid); ReorderPinnedTabs();
            if (!result.Success) ShowError(result.Error);
        }
        internal bool IsActiveMod(string guid) { return active != null && active.Guid == guid; }
        internal bool IsPinned(string guid) { return pinned.Contains(guid); }
        internal void OpenPinMenu(string guid, Vector2 position)
        {
            if (pinMenu != null) pinMenu.Close();
            pinMenu = PinContextMenu.Open(this, guid, position);
        }
        internal void ClosePinMenu(PinContextMenu menu) { if (pinMenu == menu) pinMenu = null; }
        private void ReorderPinnedTabs()
        {
            float leftScroll = Left.Content.anchoredPosition.y, rightScroll = Right.Content.anchoredPosition.y;
            mods.Sort(CompareMods); pinRevision = pinned.Revision;
            Dictionary<string, int> order = new Dictionary<string, int>();
            for (int i = 0; i < mods.Count; i++) order[mods[i].Guid] = i;
            tabs.Sort(delegate(T17Button a, T17Button b) { return order[a.GetComponent<ModPin>().Guid].CompareTo(order[b.GetComponent<ModPin>().Guid]); });
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].transform.SetSiblingIndex(i);
                NativeUi.Box(tabs[i].GetComponent<RectTransform>(), 4, i * 72, Mathf.Max(100, Left.Viewport.rect.width - 8), 68);
            }
            Left.Content.anchoredPosition = new Vector2(0, leftScroll);
            Right.Content.anchoredPosition = new Vector2(0, rightScroll);
            WireNavigation(); UpdateSelectionMarker(); RefreshPins();
        }
        internal void RefreshPins()
        {
            foreach (T17Button tab in tabs)
            {
                ModPin pin = tab.GetComponent<ModPin>(); bool isPinned = pinned.Contains(pin.Guid);
                pin.Refresh(IsActiveMod(pin.Guid), isPinned);
            }
            if (pinMenu != null) pinMenu.RefreshLanguage();
        }
    }
}
