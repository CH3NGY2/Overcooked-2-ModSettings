using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed class SettingsActionMenu : MonoBehaviour
    {
        private NativePage page;
        private GameObject previousSelection;
        private T17Button[] actions = new T17Button[3];
        private static string Label(int index)
        { return index == 0 ? Texts.Advanced + (PageMemory.Advanced ? " ✓" : "") : index == 1 ? Texts.Defaults : Texts.Refresh; }
        internal static SettingsActionMenu Open(NativePage owner, Canvas canvas, Vector2 screenPosition)
        {
            if (canvas == null) return null;
            SettingsActionMenu menu = new GameObject("ModSettingsActions", typeof(RectTransform), typeof(Image), typeof(SettingsActionMenu)).GetComponent<SettingsActionMenu>();
            menu.page = owner; menu.previousSelection = owner.Domain.currentSelectedGameObject;
            RectTransform root = (RectTransform)menu.transform; root.SetParent(canvas.transform, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            Image shield = menu.GetComponent<Image>(); shield.color = new Color(0, 0, 0, 0); shield.raycastTarget = true;
            RectTransform popup = NativeUi.Rect(root, "Menu", Vector2.zero, Vector2.one);
            popup.anchorMin = popup.anchorMax = new Vector2(0, 1); popup.pivot = new Vector2(1, 1);
            popup.sizeDelta = new Vector2(320, 156);
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.GetComponent<GraphicRaycaster>().eventCamera;
            Vector2 local; RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screenPosition, camera, out local);
            RectTransform canvasRect = (RectTransform)canvas.transform;
            float x = Mathf.Clamp(local.x + canvasRect.rect.width * .5f, popup.sizeDelta.x, canvasRect.rect.width);
            float y = Mathf.Clamp(canvasRect.rect.yMax - local.y + 4, 0, Mathf.Max(0, canvasRect.rect.height - popup.sizeDelta.y));
            popup.anchoredPosition = new Vector2(x, -y); NativeUi.Backer(popup, new Color(.08f, .11f, .15f, 1));
            for (int i = 0; i < menu.actions.Length; i++)
            {
                int action = i;
                menu.actions[i] = NativeUi.CloneButton(owner.ButtonTemplate, popup, "Action_" + i, Label(i), delegate { menu.Invoke(action); }, owner);
                NativeUi.Box(menu.actions[i].GetComponent<RectTransform>(), 5, 5 + i * 50, 310, 46);
                menu.actions[i].SetEventSystem(owner.Domain);
            }
            for (int i = 0; i < menu.actions.Length; i++)
                menu.actions[i].navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? menu.actions[i - 1] : null,
                    selectOnDown = i + 1 < menu.actions.Length ? menu.actions[i + 1] : null };
            OverlayDismiss dismiss = menu.gameObject.AddComponent<OverlayDismiss>(); dismiss.Initialize(popup, owner.Domain, menu.Close);
            root.SetAsLastSibling(); owner.Domain.SetSelectedGameObject(menu.actions[0].gameObject);
            return menu;
        }
        private void Invoke(int action)
        {
            NativePage owner = page; Close(); owner.RunSettingsAction(action);
        }
        internal void RefreshLanguage()
        { for (int i = 0; i < actions.Length; i++) if (actions[i] != null) NativeUi.Label(actions[i].transform, Label(i)); }
        internal void Close()
        {
            if (page == null) return;
            NativePage owner = page; page = null;
            if (owner.Domain != null && previousSelection != null && previousSelection.activeInHierarchy) owner.Domain.SetSelectedGameObject(previousSelection);
            previousSelection = null; owner.CloseSettingsMenu(this); gameObject.SetActive(false); Destroy(gameObject);
        }
    }
}
