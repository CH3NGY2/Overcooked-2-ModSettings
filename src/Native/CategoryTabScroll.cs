using UnityEngine;
using UnityEngine.EventSystems;

namespace OC2ModSettings
{
    internal sealed class CategoryTabScroll : MonoBehaviour, IScrollHandler
    {
        private RectTransform viewport, strip;
        internal void Initialize(RectTransform view, RectTransform content) { viewport = view; strip = content; }
        public void OnScroll(PointerEventData data)
        {
            Move(strip.anchoredPosition.x + data.scrollDelta.y * 120 - data.scrollDelta.x * 120);
            data.Use();
        }
        internal void ClampPosition() { Move(strip.anchoredPosition.x); }
        private void Move(float x)
        { strip.anchoredPosition = new Vector2(Mathf.Clamp(x, Mathf.Min(0, viewport.rect.width - strip.rect.width), 0), 0); }
    }
}
