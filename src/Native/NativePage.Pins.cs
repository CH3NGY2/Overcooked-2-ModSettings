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
        { TogglePin(guid, null); }
        internal void TogglePin(string guid, string category)
        {
            if (category == null && PinnedMods.IsFixed(guid)) return;
            CommitResult result = category == null ? pinned.Toggle(guid) : pinned.ToggleGroup(guid, category);
            ReorderPinnedTabs();
            if (!result.Success) ShowError(result.Error);
        }
        internal bool IsActiveMod(string guid) { return active != null && active.Guid == guid; }
        internal bool IsActiveNavigation(string guid, string category)
        { return IsActiveMod(guid) && (category == null || (GroupsOpen && PageMemory.For(guid).Category == category)); }
        internal bool IsPinned(string guid, string category)
        { return category == null ? pinned.Contains(guid) : pinned.ContainsGroup(guid, category); }
        internal void OpenPinMenu(ModPin row, Vector2 position)
        {
            if (pinMenu != null) pinMenu.Close();
            pinMenu = PinContextMenu.Open(this, row, position);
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
            if (GroupsOpen) LayoutGroupOrder();
            WireNavigation(); UpdateSelectionMarker(); RefreshPins();
        }
        internal void RefreshPins()
        {
            foreach (T17Button tab in tabs) tab.GetComponent<ModPin>().Refresh();
            if (GroupsOpen) foreach (T17Button group in groupButtons) group.GetComponent<ModPin>().Refresh();
            if (pinMenu != null) pinMenu.RefreshLanguage();
        }
    }
}
