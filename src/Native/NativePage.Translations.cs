using System.Collections.Generic;

namespace OC2ModSettings
{
    internal sealed partial class NativePage
    {
        private readonly Dictionary<T17Text, SettingRow> categoryLabels = new Dictionary<T17Text, SettingRow>();
        private int displayRevision;

        private bool RefreshDisplayText()
        {
            int current = Catalog.TextRevision;
            if (displayRevision == current) return false;
            displayRevision = current;
            if (SearchResultsChanged())
            {
                Remember();
                bool preserveSearch = search.IsEditing && Domain.currentSelectedGameObject == search.gameObject;
                BuildSettings(!preserveSearch && onRight, preserveSearch);
            }
            else
            {
                UpdateSelectionMarker();
                RefreshCategoryTabLabels();
                foreach (KeyValuePair<T17Text, SettingRow> group in categoryLabels)
                {
                    string caption = group.Value.DisplayCategory;
                    if (group.Key.text != caption) NativeUi.Label(group.Key.transform, caption);
                }
                bool layoutChanged = false;
                foreach (EditorRow editor in editors) layoutChanged |= editor.RefreshLocalizedText();
                if (layoutChanged) { CollectRightControls(); WireNavigation(); }
                Overlay.RefreshLocalizedText();
            }
            return true;
        }

        private void RefreshCategoryTabLabels()
        {
            if (active == null) return;
            List<string> categories = new List<string>();
            foreach (SettingRow row in active.Rows)
            {
                if (row.Metadata.Hidden || (!PageMemory.Advanced && row.Metadata.Advanced) || categories.Contains(row.Metadata.Category)) continue;
                categories.Add(row.Metadata.Category);
            }
            for (int i = 0; i < categoryButtons.Count && i < categories.Count; i++)
                NativeUi.Label(categoryButtons[i].transform, ModCategoryName(categories[i]));
        }

        private string ModCategoryName(string category)
        {
            foreach (SettingRow row in active.Rows) if (row.Metadata.Category == category) return row.DisplayCategory;
            return category;
        }

        private bool SearchResultsChanged()
        {
            if (active == null || string.IsNullOrEmpty(query)) return false;
            int index = 0;
            foreach (SettingRow row in active.Rows)
            {
                if (!row.Matches(query, builtAdvanced)) continue;
                if (index == editors.Count || editors[index].Row != row) return true;
                index++;
            }
            return index != editors.Count;
        }
    }
}
