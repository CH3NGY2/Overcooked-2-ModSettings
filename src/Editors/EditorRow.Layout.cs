using UnityEngine;

namespace OC2ModSettings
{
    internal sealed partial class EditorRow
    {
        // Occupied columns come from created controls, never from hidden action placeholders.
        private void Arrange()
        {
            if (custom != null)
            {
                Place("Name", .01f, .99f, 4, 36);
                RectTransform content = Root.Find("CustomEditor") as RectTransform;
                content.anchorMin = new Vector2(.02f, 0); content.anchorMax = new Vector2(.99f, 1);
                content.offsetMin = new Vector2(3, 8); content.offsetMax = new Vector2(-3, -46); return;
            }
            float width = Mathf.Max(300, page.Right.Viewport.rect.width - 32);
            float end = Root.Find("Default") == null ? .995f : .995f - 150 / width;
            float start = Mathf.Clamp((Root.Find("Name").GetComponentInChildren<T17Text>(true).preferredWidth + 26) / width, .30f, .54f);
            if (toggleIcon != null) start = Mathf.Max(start, end - 230 / width);
            Height = hex != null ? 244 : components.Count > 0 ? 88 : 68;
            Place("Name", .01f, start - .02f, 4, hex == null ? Height - 8 : 72);
            Place("Toggle", start, end, 10, 48);
            Place("Capture", start, end, 10, 48);
            Place("KeyList", start, end - 126 / width, 10, 48);
            Place("Rebind", end - 116 / width, end, 10, 48);
            Place("Dropdown", start, end, 10, 48);
            Place("Value", start, end, 4, Height - 8);
            Place("Default", end + .01f, .995f, 10, 48);
            Place("ExactValue", start, end, 10, 48);
            if (slider != null)
            {
                float exact = end - 145 / width;
                Place("ExactValue", exact, end, 10, 48);
                Place("Range", start + .01f, exact - .02f, Row.Metadata.Percent ? 34 : 26, 18);
                Place("Percent", start, exact - .02f, 3, 28);
            }
            if (components.Count == 0) return;
            if (hex != null)
            {
                for (int i = 0; i < components.Count; i++)
                {
                    string name = components[i].name; float top = 4 + i * 46;
                    AxisLabel(name); Place("Axis_" + name, start, start + .03f, top, 40);
                    Place(name + "Slider", start + .04f, end - 135 / width, top + 10, 22);
                    Place(name, end - 125 / width, end, top, 40);
                }
                Place("Hex", start + .04f, end - 70 / width, 194, 42);
                Place("ColorPreview", end - 60 / width, end, 194, 42); return;
            }
            for (int i = 0; i < components.Count; i++)
            {
                float min = start + (end - start) * i / components.Count, max = start + (end - start) * (i + 1) / components.Count;
                string name = components[i].name; AxisLabel(name);
                Place("Axis_" + name, min, max, 1, 25); Place(name, min, max, 27, 46);
            }
            Place("Default", end + .01f, .995f, 27, 46);
        }
        private void AxisLabel(string name)
        {
            T17Text axis = NativeUi.Text(page.TextTemplate,
                NativeUi.Rect(Root, "Axis_" + name, Vector2.zero, Vector2.one), "Label", name, 16);
            axis.color = new Color(.10f, .20f, .27f); axis.alignment = TextAnchor.MiddleCenter;
        }
        private void Place(string name, float min, float max, float top, float height)
        {
            RectTransform rect = Root.Find(name) as RectTransform;
            if (rect == null) return;
            rect.anchorMin = new Vector2(min, 1); rect.anchorMax = new Vector2(max, 1);
            rect.pivot = new Vector2(.5f, 1); rect.anchoredPosition = new Vector2(0, -top);
            rect.sizeDelta = new Vector2(-6, height);
        }
    }
}
