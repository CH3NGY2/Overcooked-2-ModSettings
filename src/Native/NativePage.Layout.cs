using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed partial class NativePage
    {
        internal void Reload()
        {
            Remember(); CancelEdits();
            mods = Catalog.Snapshot();
            mods.Sort(CompareMods); pinRevision = pinned.Revision; hoveredPin = null;
            revision = Catalog.Revision;
            NativeUi.ClearChildren(Left.Content); tabs.Clear();
            float width = Left.Viewport.rect.width;
            for (int i = 0; i < mods.Count; i++)
            {
                ModConfig mod = mods[i];
                T17Button button = NativeUi.CloneButton(ButtonTemplate, Left.Content, "Mod_" + mod.Guid, mod.Name,
                    delegate { Activate(mod.Guid); });
                NativeUi.Box(button.GetComponent<RectTransform>(), 4, i * 72, Mathf.Max(100, width - 8), 68);
                foreach (T17Text text in button.GetComponentsInChildren<T17Text>(true))
                {
                    text.fontSize = 23; text.resizeTextForBestFit = false; text.lineSpacing = 1; text.verticalOverflow = VerticalWrapMode.Truncate;
                    text.rectTransform.offsetMax = new Vector2(-58, -3);
                }
                button.SetEventSystem(Domain);
                RowFocus focus = button.gameObject.AddComponent<RowFocus>(); focus.Column = Left; focus.Row = button.GetComponent<RectTransform>();
                focus.Selected = delegate { onRight = false; };
                tabs.Add(button);
                ModPin.Create(this, button, mod.Guid);
            }
            Left.Height(mods.Count * 72);
            string selected = PageMemory.Selected;
            active = mods.Find(delegate(ModConfig m) { return m.Guid == selected; });
            if (active == null && mods.Count > 0) active = mods[0];
            if (active != null) PageMemory.Selected = active.Guid;
            BuildSettings(false);
        }
        private void Activate(string guid)
        {
            ModConfig selected = mods.Find(delegate(ModConfig m) { return m.Guid == guid; });
            if (selected == null) return;
            Remember(); CancelEdits(); active = selected; PageMemory.Selected = guid; query = string.Empty;
            BuildSettings(false);
        }
        private void BuildSettings(bool focusRight)
        {
            rebuilding = true; CancelEdits(); DisposeEditors(); rightControls.Clear(); NativeUi.ClearChildren(Right.Content);
            ShowHelp(active == null ? null : active.Description);
            float width = Mathf.Max(300, Right.Viewport.rect.width), y = 0;
            search.SetValue(query); rightControls.Add(search);
            T17Button advanced = ActionButton(Texts.Advanced + (PageMemory.Advanced ? " ✓" : ""), 0, y, width * .45f,
                delegate { PageMemory.Advanced = !PageMemory.Advanced; BuildSettings(true); });
            T17Button defaults = ActionButton(Texts.Defaults, width * .46f, y, width * .31f,
                delegate { RestoreDefaults(); });
            T17Button refresh = ActionButton(Texts.Refresh, width * .78f, y, width * .22f,
                delegate { Catalog.Invalidate(); Reload(); });
            rightControls.Add(advanced); rightControls.Add(defaults); rightControls.Add(refresh); y += 50;
            string category = null;
            if (active != null)
                foreach (SettingRow row in active.Rows)
                {
                    if (!row.Matches(query, PageMemory.Advanced)) continue;
                    if (category != row.Metadata.Category)
                    {
                        category = row.Metadata.Category;
                        if (editors.Count > 0) y += 18;
                        RectTransform header = NativeUi.Rect(Right.Content, "Category", Vector2.zero, Vector2.one);
                        NativeUi.Box(header, 4, y, width - 8, 40);
                        NativeUi.Backer(header, new Color(.12f, .29f, .40f, .23f)).raycastTarget = false;
                        T17Text label = NativeUi.Text(TextTemplate, header, "Label", category, 24);
                        label.alignment = TextAnchor.MiddleCenter; label.color = new Color(.09f, .19f, .25f);
                        label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = 24;
                        RectTransform divider = NativeUi.Rect(header, "Divider", Vector2.zero, new Vector2(1, 0));
                        divider.sizeDelta = new Vector2(0, 2);
                        NativeUi.Backer(divider, new Color(1, 1, 1, .38f)).raycastTarget = false;
                        y += 48;
                    }
                    EditorRow editor = EditorRow.Create(this, row, width - 32);
                    NativeUi.Box(editor.Root, 16, y, width - 32, editor.Height); y += editor.Height + 4;
                    editors.Add(editor); rightControls.AddRange(editor.Controls);
                }
            if (editors.Count == 0)
            {
                RectTransform empty = NativeUi.Rect(Right.Content, "Empty", Vector2.zero, Vector2.one);
                NativeUi.Box(empty, 4, y, width - 8, 58); NativeUi.Text(TextTemplate, empty, "Label", Texts.Empty, 24); y += 64;
            }
            Right.Height(y);
            WireNavigation(); UpdateSelectionMarker();
            RefreshPins();
            StopAllCoroutines(); StartCoroutine(RestoreLayout(focusRight));
            rebuilding = false;
        }
        internal T17Button ActionButton(string label, float x, float y, float width, Action click)
        {
            T17Button button = NativeUi.CloneButton(ButtonTemplate, Right.Content, label, label, click);
            NativeUi.Box(button.GetComponent<RectTransform>(), x + 3, y, Mathf.Max(20, width - 6), 42);
            button.SetEventSystem(Domain);
            foreach (T17Text text in button.GetComponentsInChildren<T17Text>(true))
            { text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = 21; }
            return button;
        }
        private void RestoreDefaults()
        {
            if (active == null) return;
            List<string> names = new List<string>(); names.Add(Texts.Confirm);
            Overlay.Choose(Texts.Defaults, names.ToArray(), delegate(int ignored)
            {
                foreach (SettingRow row in active.Rows)
                {
                    if (row.Metadata.ReadOnly || row.Metadata.Hidden || row.Metadata.HideDefault) continue;
                    CommitResult result = ConfigCommit.Apply(row, row.Entry.DefaultValue);
                    if (!result.Success) { ShowError(row.Metadata.Name + ": " + result.Error); return; }
                }
                foreach (EditorRow editor in editors) editor.Refresh();
                ClearError();
            });
        }
        private void ShowHelp(string description)
        {
            NativeUi.Label(help.transform, string.IsNullOrEmpty(description) ? Texts.Hint : description + "  " + Texts.Hint);
            help.color = Color.white;
        }
        internal void ClearError()
        {
            GameObject selected = Domain == null ? null : Domain.currentSelectedGameObject;
            foreach (EditorRow row in editors)
                if (row.Owns(selected)) { ShowHelp(row.Row.Metadata.Description); return; }
            ShowHelp(active == null ? null : active.Description);
        }
        internal void ShowError(string error) { NativeUi.Label(help.transform, error); help.color = new Color(.7f, .08f, .05f); }
        private void UpdateSelectionMarker()
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                ColorBlock colors = tabs[i].colors;
                colors.normalColor = mods[i] == active ? new Color(.65f, 1f, .72f) : Color.white;
                tabs[i].colors = colors;
                NativeUi.Label(tabs[i].transform, (mods[i] == active ? "● " : "") + mods[i].Name);
            }
        }
        private void WireNavigation()
        {
            T17Button current = ActiveTab();
            for (int i = 0; i < tabs.Count; i++)
            {
                Navigation n = new Navigation { mode = Navigation.Mode.Explicit };
                n.selectOnUp = i > 0 ? tabs[i - 1] : null; n.selectOnDown = i + 1 < tabs.Count ? tabs[i + 1] : null;
                ModPin pin = tabs[i].GetComponent<ModPin>();
                n.selectOnRight = pin.Button; tabs[i].navigation = n;
                Navigation pinNav = n; pinNav.selectOnLeft = tabs[i]; pinNav.selectOnRight = RememberedControl();
                pinNav.selectOnUp = i > 0 ? tabs[i - 1].GetComponent<ModPin>().Button : null;
                pinNav.selectOnDown = i + 1 < tabs.Count ? tabs[i + 1].GetComponent<ModPin>().Button : null;
                pin.Button.navigation = pinNav;
            }
            for (int i = 0; i < rightControls.Count; i++)
            {
                Selectable control = rightControls[i];
                Navigation n = new Navigation { mode = Navigation.Mode.Explicit };
                n.selectOnUp = i > 0 ? rightControls[i - 1] : current;
                n.selectOnDown = i + 1 < rightControls.Count ? rightControls[i + 1] : null;
                n.selectOnLeft = current; control.navigation = n;
                RowFocus focus = control.GetComponent<RowFocus>();
                if (focus == null) focus = control.gameObject.AddComponent<RowFocus>();
                focus.Column = control == search ? null : Right; if (focus.Row == null) focus.Row = control.GetComponent<RectTransform>();
                RowFocus captured = focus;
                focus.Selected = delegate
                {
                    onRight = true;
                    RefreshPins();
                    foreach (EditorRow row in editors)
                        if (row.Root == captured.Row) { ShowHelp(row.Row.Metadata.Description); return; }
                    ShowHelp(active == null ? null : active.Description);
                };
            }
            foreach (EditorRow row in editors)
                for (int i = 0; i < row.Controls.Count; i++)
                {
                    Selectable control = row.Controls[i]; Navigation n = control.navigation;
                    if (!(control is UnityEngine.UI.Slider))
                    { n.selectOnLeft = i > 0 ? row.Controls[i - 1] : current; n.selectOnRight = i + 1 < row.Controls.Count ? row.Controls[i + 1] : null; }
                    control.navigation = n;
                }
        }
        internal void ResizeRow(EditorRow row, float height)
        {
            float delta = height - row.Height; row.Height = height;
            if (rebuilding || !editors.Contains(row) || Mathf.Abs(delta) < .1f) return;
            row.Root.sizeDelta += new Vector2(0, delta);
            for (int i = row.Root.GetSiblingIndex() + 1; i < Right.Content.childCount; i++)
            { RectTransform rect = Right.Content.GetChild(i) as RectTransform; if (rect != null) rect.anchoredPosition -= new Vector2(0, delta); }
            Right.Height(Right.Content.rect.height + delta); WireNavigation();
        }
        private IEnumerator RestoreLayout(bool focusRight)
        {
            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            ModMemory memory = active == null ? null : PageMemory.For(active.Guid);
            Right.Content.anchoredPosition = new Vector2(0, memory == null ? 0 : Mathf.Clamp(memory.Scroll, 0, Mathf.Max(0, Right.Content.rect.height - Right.Viewport.rect.height)));
            Selectable target = null;
            if (focusRight)
            {
                if (memory != null) foreach (EditorRow editor in editors) if (editor.Row.Identity == memory.Focus) { target = ControlFor(editor, memory); break; }
                if (target == null && editors.Count > 0) target = editors[0].First;
                if (target == null && rightControls.Count > 0) target = rightControls[0];
            }
            if (target == null) target = ActiveTab();
            if (Domain != null && target != null) Domain.SetSelectedGameObject(target.gameObject);
        }
        private Selectable RememberedControl()
        {
            ModMemory memory = active == null ? null : PageMemory.For(active.Guid);
            if (memory != null) foreach (EditorRow editor in editors) if (editor.Row.Identity == memory.Focus && editor.First != null) return ControlFor(editor, memory);
            return editors.Count > 0 && editors[0].First != null ? editors[0].First : (rightControls.Count > 0 ? rightControls[0] : null);
        }
        private static Selectable ControlFor(EditorRow editor, ModMemory memory)
        {
            foreach (Selectable control in editor.Controls)
                if (control != null && control.isActiveAndEnabled && control.IsInteractable() && control.name == memory.Control) return control;
            return editor.First;
        }
        private T17Button ActiveTab() { int index = active == null ? -1 : mods.IndexOf(active); return index >= 0 && index < tabs.Count ? tabs[index] : null; }
        private void FocusTab() { onRight = false; T17Button tab = ActiveTab(); if (tab != null && Domain != null) Domain.SetSelectedGameObject(tab.gameObject); }
    }
}
