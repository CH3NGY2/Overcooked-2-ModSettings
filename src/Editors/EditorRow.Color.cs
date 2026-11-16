using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace OC2ModSettings
{
    internal sealed partial class EditorRow
    {
        private readonly List<PreviewSlider> colorSliders = new List<PreviewSlider>();
        private readonly List<ColorRamp> colorRamps = new List<ColorRamp>();
        private Color? colorDraft;
        private bool colorRefreshing;
        private void BuildColorSlider(int index, string name)
        {
            PreviewSlider channel = PreviewSlider.Create(page, Root, delegate(float value)
            {
                if (colorRefreshing || refreshing) return;
                float[] current = ComponentEditor.Read(colorDraft.HasValue ? (object)colorDraft.Value : Row.Entry.BoxedValue);
                current[index] = value; colorDraft = (Color)ComponentEditor.Create(typeof(Color), current);
                if (!components[index].IsEditing) components[index].SetValue(value.ToString("R", CultureInfo.InvariantCulture));
                if (hex != null) hex.SetValue("#" + ColorUtility.ToHtmlStringRGBA(colorDraft.Value));
                if (colorPreview != null) colorPreview.color = colorDraft.Value;
                UpdateColorRamps(colorDraft.Value);
            });
            channel.name = name + "Slider";
            channel.GetComponent<UnityEngine.UI.Image>().color = new Color(.25f, .33f, .40f, 1);
            RectTransform rampRect = NativeUi.Rect(channel.transform, "Gradient", Vector2.zero, Vector2.one);
            ColorRamp ramp = rampRect.gameObject.AddComponent<ColorRamp>(); ramp.raycastTarget = false;
            channel.handleRect.SetAsLastSibling();
            colorRamps.Add(ramp); colorSliders.Add(channel); Controls.Add(channel);
            channel.Confirmed = delegate
            {
                Color? value = colorDraft; colorDraft = null;
                if (value.HasValue) Commit(value.Value);
            };
            channel.Cancelled = delegate { colorDraft = null; Refresh(); };
        }
        private void CancelColorPreviews()
        { foreach (PreviewSlider channel in colorSliders) channel.Pending = false; colorDraft = null; }
        private void RefreshColorSliders(object value)
        {
            if (!(value is Color) || colorSliders.Count == 0) return;
            colorRefreshing = true;
            Color actual = colorDraft.HasValue ? colorDraft.Value : (Color)value;
            float[] channels = ComponentEditor.Read(actual);
            for (int i = 0; i < colorSliders.Count; i++)
                if (!colorSliders[i].Pending) { colorSliders[i].value = Mathf.Clamp01(channels[i]); colorSliders[i].Pending = false; }
            UpdateColorRamps(actual); colorRefreshing = false;
        }
        private void UpdateColorRamps(Color value)
        {
            for (int i = 0; i < colorRamps.Count; i++)
            {
                float[] channels = ComponentEditor.Read(value); channels[i] = 0;
                Color low = (Color)ComponentEditor.Create(typeof(Color), channels); channels[i] = 1;
                Color high = (Color)ComponentEditor.Create(typeof(Color), channels);
                if (i < 3) low.a = high.a = 1;
                colorRamps[i].SetColors(low, high);
            }
        }
    }
}
