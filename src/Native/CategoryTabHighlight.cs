using UnityEngine;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed class CategoryTabHighlight : MonoBehaviour
    {
        private Image fill;
        private Image marker;
        private Color selectedColor;

        internal void Initialize(Color color)
        {
            selectedColor = color;
            if (fill == null)
            {
                RectTransform fillRect = NativeUi.Rect(transform, "ActiveFill", Vector2.zero, Vector2.one);
                fill = fillRect.gameObject.AddComponent<Image>();
                fill.raycastTarget = false;
                fill.transform.SetAsFirstSibling();
                RectTransform markerRect = NativeUi.Rect(transform, "ActiveMarker", new Vector2(0, .5f), new Vector2(0, .5f));
                markerRect.sizeDelta = new Vector2(4, 28);
                markerRect.anchoredPosition = new Vector2(2, 0);
                marker = markerRect.gameObject.AddComponent<Image>();
                marker.raycastTarget = false;
            }
        }

        internal void SetSelected(bool selected)
        {
            fill.color = selected ? selectedColor : Color.clear;
            marker.color = selected ? new Color(1f, .64f, .22f) : Color.clear;
        }
    }
}
