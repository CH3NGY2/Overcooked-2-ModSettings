using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed class PinContextMenu : MonoBehaviour
    {
        private NativePage page;
        private ModPin target;
        private T17Button action;
        private GameObject previousSelection;
        internal static PinContextMenu Open(NativePage page, ModPin target, Vector2 screenPosition)
        {
            Canvas canvas = page.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            PinContextMenu menu = new GameObject("ModPinContextMenu", typeof(RectTransform), typeof(Image), typeof(PinContextMenu)).GetComponent<PinContextMenu>();
            menu.page = page; menu.target = target;
            menu.previousSelection = page.Domain == null ? null : page.Domain.currentSelectedGameObject;
            RectTransform root = menu.transform as RectTransform;
            root.SetParent(canvas.transform, false); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            Image shield = menu.GetComponent<Image>(); shield.color = new Color(0, 0, 0, 0); shield.raycastTarget = true;
            RectTransform popup = NativeUi.Rect(root, "Menu", Vector2.zero, Vector2.one);
            popup.anchorMin = popup.anchorMax = new Vector2(0, 1); popup.pivot = new Vector2(0, 1);
            popup.sizeDelta = new Vector2(248, 58);
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null
                : canvas.GetComponent<GraphicRaycaster>().eventCamera;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.transform as RectTransform, screenPosition, camera, out local);
            RectTransform canvasRect = (RectTransform)canvas.transform;
            float x = Mathf.Clamp(local.x + canvasRect.rect.width * .5f, 0, Mathf.Max(0, canvasRect.rect.width - popup.sizeDelta.x));
            float y = Mathf.Clamp(canvasRect.rect.height * .5f - local.y, popup.sizeDelta.y, canvasRect.rect.height);
            popup.anchoredPosition = new Vector2(x, -y);
            NativeUi.Backer(popup, new Color(.08f, .11f, .15f, 1));
            menu.action = NativeUi.CloneButton(page.ButtonTemplate, popup, "TogglePin", menu.Label(), menu.TogglePin, page);
            NativeUi.Box(menu.action.GetComponent<RectTransform>(), 5, 5, 238, 48);
            menu.action.SetEventSystem(page.Domain);
            OverlayDismiss dismiss = menu.gameObject.AddComponent<OverlayDismiss>();
            dismiss.Initialize(popup, page.Domain, menu.Close);
            root.SetAsLastSibling();
            if (page.Domain != null) page.Domain.SetSelectedGameObject(menu.action.gameObject);
            return menu;
        }

        private string Label() { return target.IsPinned ? Texts.Unpin : Texts.Pin; }
        private void TogglePin()
        {
            NativePage owner = page; string guid = target.Guid, category = target.Category;
            Close();
            owner.TogglePin(guid, category);
        }
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Menu)
                || (Input.GetKeyDown(KeyCode.F10) && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))) Close();
        }
        internal void RefreshLanguage() { if (action != null) NativeUi.Label(action.transform, Label()); }
        internal void Close()
        {
            if (page == null) return;
            NativePage owner = page; page = null;
            if (owner.Domain != null && previousSelection != null && previousSelection.activeInHierarchy)
                owner.Domain.SetSelectedGameObject(previousSelection);
            previousSelection = null;
            owner.ClosePinMenu(this);
            gameObject.SetActive(false); Destroy(gameObject);
        }
    }
}
