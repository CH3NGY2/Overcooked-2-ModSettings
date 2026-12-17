using System;
using BepInEx.Configuration;
using UnityEngine;

namespace OC2ModSettings
{
    internal sealed partial class NativeOverlay
    {
        internal sealed class ChoiceState
        {
            internal ConfigEntryBase Entry;
            internal object Focus;
            internal float Scroll;
        }
        private SettingRow choiceRow;
        private ChoiceItems choiceItems;
        private Action<object> choiceSelected;
        private ScrollColumn choiceColumn;
        private const float ChoiceStep = 48, ChoiceHeight = 44;
        private void CreateChoices(RectTransform root)
        {
            choiceColumn = new ScrollColumn(root, "Choices", Vector2.zero, new Vector2(1, choiceRow == null ? .86f : 1));
            if (choiceRow == null) AddChoiceScrollbar();
        }
        private void AddChoiceScrollbar()
        {
            choiceColumn.AddScrollbar(page.ScrollbarTemplate, page.Palette.Normal); choiceColumn.Bar.SetEventSystem(page.Domain);
        }
        private static Rect BoundsIn(RectTransform item, RectTransform space)
        {
            Rect rect = item.rect;
            Vector2 min = space.InverseTransformPoint(item.TransformPoint(rect.min));
            Vector2 max = space.InverseTransformPoint(item.TransformPoint(rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        private void LayoutDropdown(float requiredHeight)
        {
            RectTransform shield = (RectTransform)panel.transform;
            RectTransform dialog = (RectTransform)choiceColumn.Scroll.transform.parent;
            Rect area = BoundsIn(page.Right.Viewport, shield);
            Rect button = BoundsIn((RectTransform)previous.transform, shield);
            float belowEdge = Mathf.Clamp(button.yMin, area.yMin, area.yMax);
            float aboveEdge = Mathf.Clamp(button.yMax, area.yMin, area.yMax);
            float below = belowEdge - area.yMin, above = area.yMax - aboveEdge;
            bool openUp = below < requiredHeight && above > below;
            float height = Mathf.Min(requiredHeight, openUp ? above : below);
            float top = openUp ? aboveEdge + height : belowEdge;
            NativeUi.Box(dialog, button.xMin - shield.rect.xMin, shield.rect.yMax - top, button.width, height);
            bool scroll = height < requiredHeight;
            if (scroll && choiceColumn.Bar == null) AddChoiceScrollbar();
            choiceColumn.SetVerticalScrolling(scroll);
        }
        private void PopulateChoices(string[] names, Action<int> selected)
        {
            buttons.Clear(); NativeUi.ClearChildren(choiceColumn.Content);
            float contentHeight = names.Length * ChoiceStep;
            if (choiceRow != null)
            {
                contentHeight -= ChoiceStep - ChoiceHeight;
                LayoutDropdown(contentHeight);
            }
            float width = choiceColumn.Viewport.rect.width;
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                T17Button button = NativeUi.CloneButton(page.ButtonTemplate, choiceColumn.Content, "Choice_" + i, names[i],
                    delegate { Close(); selected(index); }, page);
                NativeUi.Box(button.GetComponent<RectTransform>(), 2, i * ChoiceStep, width - 4, ChoiceHeight);
                button.SetEventSystem(page.Domain); buttons.Add(button);
                RowFocus focus = button.gameObject.AddComponent<RowFocus>(); focus.Column = choiceColumn; focus.Row = button.GetComponent<RectTransform>();
            }
            choiceColumn.Height(contentHeight); BindChoices();
        }
        internal void Choose(SettingRow row, GameObject invoker, Action<object> selected)
        {
            ChoiceItems items = ChoiceItems.Read(row); if (items == null || items.Values.Length == 0) return;
            RectTransform root = Begin(null);
            previous = invoker;
            choiceRow = row; choiceSelected = selected; CreateChoices(root); ApplyChoices(items);
            // Key lists have always opened at the current key. Other dropdowns keep their first item focus.
            if (row.Entry.SettingType == typeof(KeyCode)) FocusChoice(Array.IndexOf(items.Values, row.Entry.BoxedValue));
        }
        private void ApplyChoices(ChoiceItems items)
        {
            Action<object> selected = choiceSelected;
            choiceItems = items;
            // Capture this snapshot, never an index into a later translated/reordered collection.
            PopulateChoices(items.Names, delegate(int index) { selected(items.Values[index]); });
        }
        internal ChoiceState RememberChoice()
        {
            if (!IsOpen || choiceRow == null) return null;
            object focus = choiceRow.Entry.BoxedValue;
            for (int i = 0; i < buttons.Count; i++)
                if (page.Domain.currentSelectedGameObject == buttons[i].gameObject) { focus = choiceItems.Values[i]; break; }
            return new ChoiceState { Entry = choiceRow.Entry, Focus = focus, Scroll = choiceColumn.Content.anchoredPosition.y };
        }
        internal void RestoreChoice(ChoiceState state)
        {
            if (state == null || choiceItems == null) return;
            FocusChoice(Array.IndexOf(choiceItems.Values, state.Focus));
            choiceColumn.Content.anchoredPosition = new Vector2(0, Mathf.Clamp(state.Scroll, 0,
                Mathf.Max(0, choiceColumn.Content.rect.height - choiceColumn.Viewport.rect.height)));
        }
        internal void RefreshChoices()
        {
            if (choiceRow == null) return;
            ChoiceItems items;
            try { items = ChoiceItems.Read(choiceRow); }
            catch (Exception error) { Close(); page.ShowError(error.Message); return; }
            if (items == null || items.Values.Length == 0) { Close(); return; }
            if (items.SameValuesAs(choiceItems))
            {
                for (int index = 0; index < items.Names.Length; index++)
                    if (items.Names[index] != choiceItems.Names[index]) NativeUi.Label(buttons[index].transform, items.Names[index]);
                choiceItems = items;
                return;
            }
            ChoiceState state = RememberChoice(); ApplyChoices(items); RestoreChoice(state);
        }
        internal void ChooseDefaults(Action<int> selected)
        {
            Choose(Texts.Defaults, new string[] { Texts.Confirm }, selected);
            localizedTitle = delegate { return Texts.Defaults; };
        }
    }
}
