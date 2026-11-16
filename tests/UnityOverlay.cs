using System.Collections;
using System.Collections.Generic;
using System.IO;
using OC2ModSettings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class ModSettingsUnityTests
{
    private IEnumerator VerifyOverlayDismiss(NativePage page)
    {
        NativeTextInput search = page.transform.Find("SettingsBody/Search").GetComponent<NativeTextInput>();
        CheckRaycast(search, page.Domain, "top-right search receives real canvas raycasts");
        object old = fixture["Types", "choice"].BoxedValue;
        Submit(page.Right.Content.Find("Setting_Types_choice/Dropdown"), page); yield return null; yield return null;
        Transform root = page.Overlay.Root;
        RectTransform dialog = root.Find("Dialog") as RectTransform;
        Canvas canvas = root.GetComponentInParent<Canvas>();
        GraphicRaycaster raycaster = root.GetComponentInParent<GraphicRaycaster>();
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : raycaster.eventCamera;
        PointerEventData inside = new PointerEventData(page.Domain) { position = RectTransformUtility.WorldToScreenPoint(camera,
            dialog.TransformPoint(new Vector3(dialog.rect.xMin + 3, dialog.rect.center.y, 0))), button = PointerEventData.InputButton.Left };
        ExecuteEvents.ExecuteHierarchy(dialog.gameObject, inside, ExecuteEvents.pointerClickHandler);
        Check(page.Overlay.IsOpen, "clicking blank area inside secondary dialog keeps it open");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "secondary-dialog.png")); yield return new WaitForEndOfFrame(); yield return null;
        PointerEventData pointer = OutsideOverlay(page);
        List<RaycastResult> hits = new List<RaycastResult>(); page.Domain.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<OverlayDismiss>() != null,
            "outside dialog raycast belongs to full-canvas shield rather than underlying setting");
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler); yield return null; yield return null;
        Check(!page.Overlay.IsOpen && Equals(old, fixture["Types", "choice"].BoxedValue),
            "outside click dismisses choice overlay without selecting or changing underlying config");
        Submit(page.Right.Content.Find("Setting_Types_shortcut/Capture"), page); yield return null; yield return null;
        object key = fixture["Types", "shortcut"].BoxedValue;
        Check(page.Domain.IsDisabled(), "capture owns native input before outside dismissal");
        ExecuteEvents.Execute(page.Overlay.Root.gameObject, OutsideOverlay(page), ExecuteEvents.pointerClickHandler);
        yield return null; yield return null;
        Check(!page.Overlay.IsOpen && !page.Domain.IsDisabled() && Equals(key, fixture["Types", "shortcut"].BoxedValue),
            "outside capture dismissal releases input without committing a key");
    }
    private PointerEventData OutsideOverlay(NativePage page)
    {
        RectTransform shield = page.Overlay.Root as RectTransform;
        Canvas canvas = shield.GetComponentInParent<Canvas>();
        GraphicRaycaster raycaster = shield.GetComponentInParent<GraphicRaycaster>();
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : raycaster.eventCamera;
        return new PointerEventData(page.Domain) { button = PointerEventData.InputButton.Left,
            position = RectTransformUtility.WorldToScreenPoint(camera,
                shield.TransformPoint(new Vector3(shield.rect.xMin + shield.rect.width * .05f, shield.rect.center.y, 0))) };
    }
}
