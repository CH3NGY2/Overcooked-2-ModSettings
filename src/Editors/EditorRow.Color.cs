using UnityEngine;

namespace OC2ModSettings
{
    internal sealed partial class EditorRow
    {
        private ColorRamp colorPreview;
        private NativeTextInput hex;
        private Color? colorDraft;
        private void BuildColor()
        {
            hex = NativeTextInput.Create(page, Root, "Hex", "", "#RRGGBBAA", null);
            hex.Changed = delegate(string raw)
            {
                Color value;
                if (!ColorPicker.TryHex(raw, out value))
                { page.ShowError(Texts.Pick("请输入 #RRGGBB 或 #RRGGBBAA", "Enter #RRGGBB or #RRGGBBAA")); return false; }
                colorDraft = null; Commit(value); return true;
            };
            Controls.Add(hex);
            colorPreview = NativeUi.Rect(Root, "ColorPreview", Vector2.zero, Vector2.one).gameObject.AddComponent<ColorRamp>();
            colorPreview.raycastTarget = false;
            Button("PickColor", Texts.Pick("选色", "Pick color"), 0, 1, delegate
            {
                page.Overlay.PickColor(Row.Metadata.Name, delegate { return (Color)Row.Entry.BoxedValue; },
                    delegate(Color value) { colorDraft = value; RefreshColor(value); },
                    delegate(Color value) { colorDraft = null; Commit(value); },
                    delegate { colorDraft = null; Refresh(); });
            });
        }
        private void RefreshColor(Color value)
        {
            Color actual = colorDraft.HasValue ? colorDraft.Value : value;
            hex.SetValue("#" + ColorUtility.ToHtmlStringRGBA(actual)); colorPreview.SetColors(actual, actual);
        }
    }
}
