using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed partial class NativePage
    {
        private const float GroupStep = 64;
        private const float ListFadeDuration = .15f;
        private RectTransform groupView;
        private ScrollColumn groupList;
        private T17Button backToMods;
        private T17Text groupModName;
        private CanvasGroup modsFade, groupsFade, fadingList;
        private float fadeStarted, modsScroll;
        private string groupsRequestedFor, groupOwner;
        private List<SettingRow> groups = new List<SettingRow>();
        private readonly List<T17Button> groupButtons = new List<T17Button>();
        private bool GroupsOpen { get { return groupView.gameObject.activeSelf; } }
        private void BuildGroupNavigation(Transform area, Vector2 leftMax)
        {
            groupView = NativeUi.Rect(area, "ModGroups", Vector2.zero, leftMax);
            modsFade = Left.Scroll.gameObject.AddComponent<CanvasGroup>();
            groupsFade = groupView.gameObject.AddComponent<CanvasGroup>();
            backToMods = NativeUi.CloneButton(ButtonTemplate, groupView, "BackToMods", Texts.BackToMods, BackToMods, this);
            const float backWidth = 144;
            NativeUi.Box((RectTransform)backToMods.transform, ModTabInset, 8, backWidth, 36);
            T17Text backLabel = backToMods.GetComponentInChildren<T17Text>();
            backLabel.resizeTextMinSize = 13; backLabel.resizeTextMaxSize = 18;
            backToMods.SetEventSystem(Domain);
            backToMods.gameObject.AddComponent<RowFocus>().Selected = delegate { onRight = false; };

            RectTransform heading = NativeUi.Rect(groupView, "Heading", new Vector2(0, 1), Vector2.one);
            heading.offsetMin = new Vector2(ModTabInset + backWidth + 4, -52); heading.offsetMax = new Vector2(-ModTabInset, 0);
            groupModName = NativeUi.Text(BodyTextTemplate, heading, "ModName", "", 24);
            groupModName.color = Color.black;
            groupModName.resizeTextForBestFit = true; groupModName.resizeTextMinSize = 16; groupModName.resizeTextMaxSize = 24;

            groupList = new ScrollColumn(groupView, "Groups", Vector2.zero, Vector2.one);
            ((RectTransform)groupList.Scroll.transform).offsetMax = new Vector2(0, -60);
            groupList.AddScrollbar(ScrollbarTemplate, Palette.Normal); groupList.Bar.SetEventSystem(Domain);
            groupView.gameObject.SetActive(false);
        }
        private void RebuildGroupNavigation()
        {
            List<SettingRow> available = new List<SettingRow>();
            HashSet<string> seen = new HashSet<string>(System.StringComparer.Ordinal);
            if (active != null) foreach (SettingRow row in active.Rows)
                if (row.Matches(string.Empty, PageMemory.Advanced) && seen.Add(GroupKey(row))) available.Add(row);

            ModMemory memory = active == null ? null : PageMemory.For(active.Guid);
            if (memory != null && !seen.Contains(memory.Category ?? string.Empty))
            {
                memory.Category = available.Count == 0 ? null : GroupKey(available[0]);
                memory.Scroll = 0; memory.Focus = null; memory.Control = null;
            }
            else if (memory != null && memory.Category == null && available.Count > 0) memory.Category = GroupKey(available[0]);

            bool show = available.Count > 1 && active.Guid == groupsRequestedFor;
            if (!show) groupsRequestedFor = null;
            SetGroupView(show);
            if (!show) return;
            bool reuse = groupOwner == active.Guid && groupButtons.Count == available.Count;
            for (int i = 0; reuse && i < available.Count; i++) reuse = GroupKey(groups[i]) == GroupKey(available[i]);
            groupOwner = active.Guid; groups = available;
            if (!reuse)
            {
                NativeUi.ClearChildren(groupList.Content); groupButtons.Clear();
                groupList.Content.anchoredPosition = Vector2.zero;
                float height = groups.Count * GroupStep - 4;
                groupList.Height(height);
                groupList.SetVerticalScrolling(height > groupList.Viewport.rect.height);
                for (int i = 0; i < groups.Count; i++)
                {
                    SettingRow group = groups[i]; string key = GroupKey(group);
                    T17Button button = NativeUi.CloneButton(ButtonTemplate, groupList.Content, "Group_" + key, group.DisplayCategory,
                        delegate { SelectCategory(key); }, this);
                    RectTransform rect = (RectTransform)button.transform;
                    T17Text label = button.GetComponentInChildren<T17Text>();
                    label.alignment = TextAnchor.MiddleLeft; label.resizeTextMaxSize = 22; label.color = Color.white;
                    label.rectTransform.offsetMin = new Vector2(15, 3);
                    ModPin.Create(this, button, groupOwner, key);
                    button.SetEventSystem(Domain); groupButtons.Add(button);
                    RowFocus focus = button.gameObject.AddComponent<RowFocus>(); focus.Column = groupList; focus.Row = rect;
                    focus.Selected = delegate { onRight = false; };
                }
                LayoutGroupOrder();
            }
            RefreshGroupLabels();
        }
        private void LayoutGroupOrder()
        {
            // Keep the MOD's category order within the pinned and unpinned sets.
            int index = 0; float width = groupList.Viewport.rect.width - 2 * ModTabInset;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < groups.Count; i++)
                {
                    if (pinned.ContainsGroup(groupOwner, GroupKey(groups[i])) != (pass == 0)) continue;
                    RectTransform row = (RectTransform)groupButtons[i].transform;
                    row.SetSiblingIndex(index); NativeUi.Box(row, ModTabInset, index * GroupStep, width, GroupStep - 4);
                    index++;
                }
        }
        private static string GroupKey(SettingRow row) { return row.Metadata.Category ?? string.Empty; }
        private void RefreshGroupLabels()
        {
            if (!GroupsOpen) return;
            groupModName.SetNonLocalizedText(Catalog.GetDisplayName(active));
            for (int i = 0; i < groupButtons.Count; i++) NativeUi.Label(groupButtons[i].transform, groups[i].DisplayCategory);
        }
        private void SetGroupView(bool show)
        {
            if (GroupsOpen == show) return;
            if (show) modsScroll = Left.Content.anchoredPosition.y;
            if (fadingList != null) fadingList.alpha = 1;
            fadingList = show ? groupsFade : modsFade; fadingList.alpha = .35f; fadeStarted = Time.realtimeSinceStartup;
            Left.Scroll.gameObject.SetActive(!show); groupView.gameObject.SetActive(show);
            if (!show) RestoreModsScroll();
        }
        private void UpdateListFade()
        {
            if (fadingList == null) return;
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - fadeStarted) / ListFadeDuration);
            fadingList.alpha = 1f - .65f * (1f - t) * (1f - t);
            if (t >= 1) fadingList = null;
        }
        private void RestoreModsScroll()
        {
            Left.Content.anchoredPosition = new Vector2(0, Mathf.Clamp(modsScroll, 0, Mathf.Max(0, Left.Content.rect.height - Left.Viewport.rect.height)));
        }
        private void BackToMods()
        {
            if (!GroupsOpen || rebuilding) return;
            T17Button previousMod = ActiveTab();
            Remember();
            active = null; PageMemory.Selected = null; query = string.Empty;
            RebuildSettings(false);
            FocusReturnedMod(previousMod);
            StartCoroutine(RestoreModFocus(previousMod));
        }
        private void FocusReturnedMod(T17Button previousMod)
        {
            onRight = false;
            Domain.SetSelectedGameObject((previousMod ?? shortcutButton).gameObject);
            RestoreModsScroll();
        }
        private System.Collections.IEnumerator RestoreModFocus(T17Button previousMod)
        {
            // Native pointer dispatch can keep the outgoing selection until the current event ends.
            yield return null;
            if (!ownedState || GroupsOpen) yield break;
            GameObject selected = Domain.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy) yield break;
            Domain.ForceDeselectSelectionObject(); FocusReturnedMod(previousMod);
        }
        private void SelectCategory(string category)
        {
            if (!GroupsOpen || rebuilding) return;
            if (!string.IsNullOrEmpty(query))
            {
                query = string.Empty;
                RebuildSettings(false);
            }
            int index = HeadingIndex(category);
            if (index < 0) return;
            // Do not let the delayed ScrollRect event replace the explicitly chosen group.
            SetSettingsOffset(HeadingTop(index));
            ModMemory memory = PageMemory.For(active.Guid);
            memory.Scroll = trackedSettingsOffset;
            SetCurrentGroup(memory, category);
        }
        private float trackedSettingsOffset;
        private void SetSettingsOffset(float offset)
        {
            trackedSettingsOffset = Mathf.Clamp(offset, 0, Mathf.Max(0, Right.Content.rect.height - Right.Viewport.rect.height));
            Right.Content.anchoredPosition = new Vector2(0, trackedSettingsOffset);
        }
        private int HeadingIndex(string category)
        {
            for (int i = 0; i < categoryLabels.Count; i++) if (GroupKey(categoryLabels[i].Value) == category) return i;
            return -1;
        }
        private RectTransform Heading(int index) { return (RectTransform)categoryLabels[index].Key.transform.parent; }
        private float HeadingTop(int index) { return -Heading(index).anchoredPosition.y; }
        private float HeadingBottom(int index) { return HeadingTop(index) + Heading(index).rect.height; }
        private void UpdateScrolledGroup(Vector2 ignored)
        {
            if (!ownedState || rebuilding || !GroupsOpen || !string.IsNullOrEmpty(query) || categoryLabels.Count == 0) return;
            float offset = Right.Content.anchoredPosition.y;
            if (Mathf.Abs(offset - trackedSettingsOffset) < .1f) return;
            bool down = offset > trackedSettingsOffset;
            trackedSettingsOffset = offset;
            ModMemory memory = PageMemory.For(active.Guid);
            int index = Mathf.Max(0, HeadingIndex(memory.Category));
            float bottom = offset + Right.Viewport.rect.height;
            if (down)
                while (index + 1 < categoryLabels.Count && HeadingBottom(index + 1) <= bottom) index++;
            else if (offset <= .1f) index = 0;
            else
                while (index > 0 && HeadingBottom(index) > bottom) index--;
            SetCurrentGroup(memory, GroupKey(categoryLabels[index].Value));
        }
        private void SetCurrentGroup(ModMemory memory, string category)
        {
            if (memory.Category == category) return;
            memory.Category = category;
            foreach (T17Button group in groupButtons) group.GetComponent<ModPin>().Refresh();
        }
        private T17Button ActiveLeft()
        {
            if (!GroupsOpen) return ActiveTab() ?? (tabs.Count == 0 ? null : tabs[0]);
            return GroupButton(PageMemory.For(active.Guid).Category) ?? backToMods;
        }
        private T17Button GroupButton(string category)
        {
            for (int i = 0; i < groups.Count; i++) if (GroupKey(groups[i]) == category) return groupButtons[i];
            return null;
        }
        private T17Button GroupButtonAt(int index) { return groupList.Content.GetChild(index).GetComponent<T17Button>(); }
        private void WireGroupNavigation(Selectable right)
        {
            Dictionary<string, Selectable> firstInGroup = new Dictionary<string, Selectable>();
            foreach (EditorRow editor in editors)
            {
                string key = GroupKey(editor.Row);
                if (editor.First != null && !firstInGroup.ContainsKey(key)) firstInGroup.Add(key, editor.First);
            }
            backToMods.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = GroupButtonAt(0), selectOnRight = right };
            for (int i = 0; i < groupButtons.Count; i++)
            {
                T17Button button = GroupButtonAt(i);
                Selectable first;
                firstInGroup.TryGetValue(button.GetComponent<ModPin>().Category, out first);
                button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = first ?? right,
                    selectOnUp = i > 0 ? GroupButtonAt(i - 1) : backToMods,
                    selectOnDown = i + 1 < groupButtons.Count ? GroupButtonAt(i + 1) : shortcutButton };
            }
        }
    }
}
