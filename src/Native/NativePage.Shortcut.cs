using UnityEngine;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed partial class NativePage
    {
        private T17Button shortcutButton;
        private KeyCode displayedShortcut;

        private void BuildShortcut(Transform body)
        {
            shortcutButton = NativeUi.CloneButton(ButtonTemplate, body, "ToggleShortcut", "", OpenShortcutChoices, this);
            RectTransform rect = (RectTransform)shortcutButton.transform;
            // Fits beneath the left list while clearing the highest point of the native notch.
            rect.anchorMin = new Vector2(.035f, .15f); rect.anchorMax = new Vector2(.21f, .15f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(-12, 40); rect.anchoredPosition = new Vector2(6, 0);
            RowFocus focus = shortcutButton.gameObject.AddComponent<RowFocus>();
            focus.Selected = delegate { onRight = false; RefreshPins(); };
            RefreshShortcutLanguage();
        }
        private void RefreshShortcutLanguage()
        {
            Shortcut.Setting.Metadata.Name = Texts.ToggleKey;
            displayedShortcut = KeyCode.None;
            RefreshShortcutKey();
        }
        private void RefreshShortcutKey()
        {
            KeyCode key = Shortcut.Key;
            if (displayedShortcut == key) return;
            displayedShortcut = key;
            SettingRow row = Shortcut.Setting;
            NativeUi.Label(shortcutButton.transform, row.Metadata.Name + " · " + ValueCodec.Format(row, key) + " ▾");
        }
        private void OpenShortcutChoices()
        {
            Overlay.Choose(Shortcut.Setting, shortcutButton.gameObject, delegate(object value)
            {
                CommitResult result = ConfigCommit.Apply(Shortcut.Setting, value);
                RefreshShortcutKey();
                if (!result.Success) ShowError(result.Error);
            });
        }
        private void WireShortcut(Selectable right)
        {
            shortcutButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = tabs.Count == 0 ? null : tabs[tabs.Count - 1],
                selectOnDown = tabs.Count == 0 ? null : tabs[0], selectOnRight = right };
        }
    }
}
