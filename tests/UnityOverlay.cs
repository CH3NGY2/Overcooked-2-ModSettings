using System.Collections;
using System.Collections.Generic;
using System.IO;
using OC2ModSettings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class ModSettingsUnityTests
{
    private IEnumerator VerifyPageDismiss()
    {
        NativePage page = Shortcut.CachedPage;
        foreach (bool top in new bool[] { true, false })
        {
            Shortcut.Open(); yield return new WaitForSecondsRealtime(.35f);
            RectTransform body = page.transform.Find("SettingsBody") as RectTransform;
            Canvas canvas = page.GetComponentInParent<Canvas>();
            PointerEventData inside = new PointerEventData(page.Domain) { button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null,
                    body.TransformPoint(new Vector3(0, body.rect.yMin + body.rect.height * .15f, 0))) };
            OverlayDismiss dismiss = canvas.GetComponent<OverlayDismiss>();
            dismiss.OnPointerClick(inside);
            Check(Shortcut.ActivePage == page, "clicking empty panel footer keeps global page open");
            PointerEventData title = new PointerEventData(page.Domain) { button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, body.Find("HeaderBacker").TransformPoint(Vector3.zero)) };
            dismiss.OnPointerClick(title);
            Check(Shortcut.ActivePage == page, "native title remains inside the clickable settings panel");
            PointerEventData outside = new PointerEventData(page.Domain) { button = PointerEventData.InputButton.Left,
                position = new Vector2(Screen.width * .8f, Screen.height * (top ? .95f : .05f)) };
            List<RaycastResult> hits = new List<RaycastResult>(); page.Domain.RaycastAll(outside, hits);
            List<string> trace = new List<string>(); foreach (RaycastResult hit in hits) trace.Add(hit.gameObject.name);
            File.AppendAllText(Path.Combine(output, "page-dismiss.txt"), (top ? "top" : "bottom")
                + " hits=" + string.Join(",", trace.ToArray()) + "\n");
            Check(hits.Count > 0 && hits[0].module == canvas.GetComponent<GraphicRaycaster>()
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == canvas.gameObject,
                (top ? "top" : "bottom") + " outside panel is owned by the global shield");
            if (top)
            {
                page.Overlay.Choose("Dismiss ownership", new string[] { "Choice" }, delegate(int ignored) { });
                yield return null; yield return null;
                hits.Clear(); page.Domain.RaycastAll(outside, hits);
                Check(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)
                    == page.Overlay.Root.gameObject, "outside click belongs to the secondary shield while a dialog is open");
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, outside, ExecuteEvents.pointerClickHandler);
                yield return null; yield return null;
                Check(!page.Overlay.IsOpen && Shortcut.ActivePage == page,
                    "one outside click closes only the secondary dialog without closing the page");
                hits.Clear(); page.Domain.RaycastAll(outside, hits);
            }
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, outside, ExecuteEvents.pointerClickHandler);
            yield return null; yield return null;
            Check(Shortcut.ActivePage == null && !page.Domain.IsDisabled(),
                (top ? "top" : "bottom") + " outside click closes the page and releases its input");
        }
        Shortcut.Open(); yield return new WaitForSecondsRealtime(.35f);
        OpenMod(page, "fixture.00"); yield return null; yield return null; yield return null;
        T17Button close = page.transform.Find("SettingsBody/CloseModSettings").GetComponent<T17Button>();
        CheckRaycast(close, page.Domain, "header close button has a real reachable hit target");
        NativeTextInput search = page.transform.Find("SettingsBody/Search").GetComponent<NativeTextInput>();
        T17Button clear = page.transform.Find("SettingsBody/ClearSearch").GetComponent<T17Button>();
        T17Button gear = page.transform.Find("SettingsBody/SettingsActions").GetComponent<T17Button>();
        CheckRaycast(clear, page.Domain, "clear icon button has a real reachable hit target");
        CheckRaycast(gear, page.Domain, "gear icon button has a real reachable hit target");
        Check(search.navigation.selectOnRight == clear && clear.navigation.selectOnLeft == search
            && clear.navigation.selectOnRight == gear && gear.navigation.selectOnLeft == clear
            && gear.navigation.selectOnRight == close && close.navigation.selectOnLeft == gear,
            "native horizontal navigation connects search, clear, gear and close in order");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "header-close.png")); yield return new WaitForEndOfFrame(); yield return null;
        PointerClick(page.Domain, gear.gameObject, PointerEventData.InputButton.Left); yield return null;
        SettingsActionMenu actions = page.transform.root.GetComponentInChildren<SettingsActionMenu>();
        Check(actions != null && actions.GetComponentsInChildren<T17Button>().Length == 3, "gear opens three actions through the native pointer path");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "settings-gear-menu.png")); yield return new WaitForEndOfFrame(); yield return null;
        page.Cancel(); yield return null;
        Check((actions == null || !actions.gameObject.activeSelf) && page.gameObject.activeSelf, "cancel closes the gear menu while leaving settings open");
        Submit(close, page); yield return null;
        Check(Shortcut.ActivePage == null, "header close button closes the same global page");
    }
    private IEnumerator VerifyOverlayDismiss(NativePage page)
    {
        NativeTextInput search = page.transform.Find("SettingsBody/Search").GetComponent<NativeTextInput>();
        CheckRaycast(search, page.Domain, "top-right search receives real canvas raycasts");
        RectTransform row = (RectTransform)page.Right.Content.Find("Setting_Types_boolean");
        page.Right.Reveal(row); Canvas.ForceUpdateCanvases();
        Vector2 hover = RectTransformUtility.WorldToScreenPoint(null, row.TransformPoint(new Vector2(row.rect.width * .25f, row.rect.center.y)));
        ExecuteEvents.Execute(row.gameObject, new PointerEventData(page.Domain) { position = hover }, ExecuteEvents.pointerEnterHandler);
        RectTransform description = (RectTransform)page.Right.Viewport.parent.Find("SettingDescription");
        Check(description != null && description.gameObject.activeSelf && Caption(description) == "Boolean"
            && description.GetComponentInChildren<T17Text>().font == page.BodyTextTemplate.font,
            "hovering a setting shows its description using the native body font");
        Vector2 localHover;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(page.Right.Viewport, hover, null, out localHover);
        Rect descriptionBounds = BoundsIn(description, page.Right.Viewport);
        Check(descriptionBounds.xMin > localHover.x && descriptionBounds.yMax < localHover.y
            && descriptionBounds.xMax <= page.Right.Viewport.rect.xMax
            && Mathf.Abs(descriptionBounds.width - (Mathf.Ceil(description.GetComponentInChildren<T17Text>().preferredWidth) + 16)) < 1
            && descriptionBounds.yMin >= page.Right.Viewport.rect.yMin - 1,
            "description starts below-right of the pointer and stays inside the settings viewport");
        T17Text descriptionLabel = description.GetComponentInChildren<T17Text>();
        Check(descriptionLabel.alignment == TextAnchor.MiddleLeft
            && Mathf.Abs(descriptionLabel.rectTransform.rect.center.y) < 1,
            "hover description text is vertically centered like native arcade input labels");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "settings-hover-description.png")); yield return new WaitForEndOfFrame(); yield return null;
        RectTransform range = (RectTransform)page.Right.Content.Find("Setting_Types_range");
        page.Right.Reveal(range); Canvas.ForceUpdateCanvases();
        PointerEventData wrappedHover = HoverSettings(page, range, new Vector2(.83f, .5f));
        Rect wrapped = BoundsIn(description, page.Right.Viewport);
        T17Text wrappedLabel = description.GetComponentInChildren<T17Text>();
        Check(description.gameObject.activeSelf && wrappedHover.pointerCurrentRaycast.gameObject != null
            && Mathf.Abs(wrapped.xMax - page.Right.Viewport.rect.xMax) < 1 && wrapped.yMin >= page.Right.Viewport.rect.yMin - 1
            && wrappedLabel.preferredWidth > wrappedLabel.rectTransform.rect.width && wrapped.height > descriptionBounds.height,
            "a long description wraps at the right edge without intercepting the pointer");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "settings-hover-description-wrapped.png")); yield return new WaitForEndOfFrame(); yield return null;
        RectTransform lastRow = (RectTransform)page.Right.Content.Find("Setting_Types_zzLastDescription");
        page.Right.Reveal(lastRow); Canvas.ForceUpdateCanvases();
        PointerEventData lastHover = HoverSettings(page, lastRow, new Vector2(.1f, .5f));
        Rect lastBounds = BoundsIn(description, page.Right.Viewport);
        Vector2 lastPointer;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(page.Right.Viewport, lastHover.position, lastHover.enterEventCamera, out lastPointer);
        T17Text lastText = description.GetComponentInChildren<T17Text>();
        File.AppendAllText(Path.Combine(output, "last-description-geometry.txt"), "row=" + BoundsIn(lastRow, page.Right.Viewport) + " pointer=" + lastPointer + " popup=" + lastBounds + " preferred=" + lastText.preferredHeight + "\n");
        File.AppendAllText(Path.Combine(output, "last-description-geometry.txt"), "label=" + BoundsIn(lastText.rectTransform, page.Right.Viewport) + " textRect=" + lastText.rectTransform.rect + " preferredAfter=" + lastText.preferredHeight + "\n");
        Check(description.gameObject.activeSelf && lastBounds.yMin >= page.Right.Viewport.rect.yMin - 1
            && lastBounds.yMax <= page.Right.Viewport.rect.yMax + 1 && lastBounds.yMin > lastPointer.y
            && Mathf.Abs(lastBounds.height - lastText.rectTransform.rect.height - 4) < 1
            && Mathf.Abs(lastText.rectTransform.rect.height - (Mathf.Ceil(lastText.preferredHeight) + 130)) < 2,
            "description on the final setting moves above the pointer to show all text when below space is insufficient");
        page.KeyboardFeedback();
        Check(!description.gameObject.activeSelf && Caption(page.transform.Find("SettingsBody/Explanation")) != "Boolean",
            "leaving a row hides description without returning it to the footer");
        object old = fixture["Types", "choice"].BoxedValue;
        RectTransform invoker = (RectTransform)page.Right.Content.Find("Setting_Types_choice/Dropdown");
        RectTransform viewport = page.Right.Viewport;
        page.Right.Content.anchoredPosition = Vector2.zero;
        page.Right.Reveal((RectTransform)invoker.parent); Canvas.ForceUpdateCanvases();
        ClickButton(page, invoker.GetComponent<T17Button>()); yield return null; yield return null;
        Transform root = page.Overlay.Root;
        RectTransform dialog = (RectTransform)root.Find("Dialog");
        Rect dialogBounds = BoundsIn(dialog, viewport), invokerBounds = BoundsIn(invoker, viewport);
        ScrollRect choicesScroll = root.Find("Dialog/Choices").GetComponent<ScrollRect>();
        Rect first = BoundsIn((RectTransform)choicesScroll.content.GetChild(0), viewport);
        Rect last = BoundsIn((RectTransform)choicesScroll.content.GetChild(2), viewport);
        File.AppendAllText(Path.Combine(output, "choice-geometry.txt"), "Below: dialog=" + dialogBounds + " invoker=" + invokerBounds + " first=" + first + " last=" + last + "\n");
        Check(Mathf.Abs(dialogBounds.xMin - invokerBounds.xMin) < 1
            && Mathf.Abs(dialogBounds.xMax - invokerBounds.xMax) < 1
            && Mathf.Abs(dialogBounds.yMax - invokerBounds.yMin) < 1
            && Mathf.Abs(dialogBounds.yMax - first.yMax) < 1 && Mathf.Abs(dialogBounds.yMin - last.yMin) < 1
            && dialogBounds.yMin >= viewport.rect.yMin - 1 && !choicesScroll.vertical && !choicesScroll.horizontal
            && choicesScroll.verticalScrollbar == null && dialog.Find("Title") == null,
            "short choice list opens directly below at control width without unused space, title or scrollbar");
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
        Vector2 originalViewportMin = viewport.offsetMin;
        try
        {
            viewport.offsetMin += new Vector2(0, invokerBounds.yMin - viewport.rect.yMin - 8);
            Canvas.ForceUpdateCanvases();
            ClickButton(page, invoker.GetComponent<T17Button>()); yield return null; yield return null;
            Rect up = BoundsIn((RectTransform)page.Overlay.Root.Find("Dialog"), viewport);
            Rect anchor = BoundsIn(invoker, viewport);
            File.AppendAllText(Path.Combine(output, "choice-geometry.txt"), "Above: dialog=" + up + " invoker=" + anchor + "\n");
            Check(Mathf.Abs(up.yMin - anchor.yMax) < 1 && up.yMax <= viewport.rect.yMax + 1
                && Mathf.Abs(up.height - dialogBounds.height) < 1 && Mathf.Abs(up.width - anchor.width) < 1,
                "choice list flips above the same control and fits all rows when below space is insufficient");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "secondary-dialog-above.png")); yield return new WaitForEndOfFrame();
        }
        finally { page.Overlay.Close(); viewport.offsetMin = originalViewportMin; }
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
