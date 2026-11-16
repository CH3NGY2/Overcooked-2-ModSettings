using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using OC2ModSettings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class ModSettingsUnityTests
{
    private IEnumerator VerifyImmediateEditing(NativePage page)
    {
        NativeTextInput number = page.Right.Content.Find("Setting_Types_int/ExactValue").GetComponent<NativeTextInput>();
        number.Begin(); number.ChangeText("12");
        Check((int)fixture["Types", "int"].BoxedValue == 12 && number.IsEditing, "numeric input persists valid changes before Enter or blur");
        ConfigFile saved = new ConfigFile(fixture.ConfigFilePath, true);
        Check(saved.Bind("Types", "int", 0).Value == 12, "immediate edit is written to owning file with autosave disabled");
        number.ChangeText("-");
        Check(number.Invalid && (int)fixture["Types", "int"].BoxedValue == 12, "incomplete numeric input stays invalid without replacing saved value");
        number.ChangeText("-13"); number.Cancel();
        Check((int)fixture["Types", "int"].BoxedValue == -13, "cancel ends live editing without rolling back already saved changes");
        T17Text help = page.transform.Find("SettingsBody/Explanation/Help").GetComponent<T17Text>();
        Check(help.color == Color.white && help.text.Contains(Texts.Hint), "valid input clears the previous validation error and restores save hint");
        Transform colorRow = page.Right.Content.Find("Setting_Types_color");
        Check(colorRow.Find("ComponentConfirm") == null && colorRow.GetComponentsInChildren<ColorRamp>().Length == 4,
            "color editor has four native gradient sliders and no confirmation slot");
        PreviewSlider red = colorRow.Find("RSlider").GetComponent<PreviewSlider>();
        Color original = (Color)fixture["Types", "color"].BoxedValue;
        red.value = .83f;
        Check(((Color)fixture["Types", "color"].BoxedValue).Equals(original), "RGBA slider previews without saving while held");
        Check(Mathf.Abs(colorRow.Find("ColorPreview").GetComponent<UnityEngine.UI.Image>().color.r - .83f) < .001f,
            "RGBA slider previews its actual color");
        red.OnPointerUp(new PointerEventData(page.Domain));
        Check(Mathf.Abs(((Color)fixture["Types", "color"].BoxedValue).r - .83f) < .001f, "RGBA pointer release saves the channel");
        NativeTextInput green = colorRow.Find("G").GetComponent<NativeTextInput>(); green.Begin(); green.ChangeText("0.64");
        Check(Mathf.Abs(((Color)fixture["Types", "color"].BoxedValue).g - .64f) < .001f
            && Mathf.Abs(colorRow.Find("GSlider").GetComponent<PreviewSlider>().value - .64f) < .001f,
            "RGBA exact input saves immediately and updates the slider"); green.Cancel();
        red.value = .12f;
        Color external = (Color)fixture["Types", "color"].BoxedValue; external.b = .25f;
        fixture["Types", "color"].BoxedValue = external;
        yield return new WaitForSecondsRealtime(.35f);
        Check(Mathf.Abs(colorRow.Find("ColorPreview").GetComponent<UnityEngine.UI.Image>().color.r - .12f) < .001f
            && colorRow.Find("R").GetComponent<NativeTextInput>().Value == .12f.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            "external value notification preserves the visible unsaved color preview without reverse writing");
        red.Cancel();
        Check(Mathf.Abs(((Color)fixture["Types", "color"].BoxedValue).r - .83f) < .001f && !red.Pending,
            "cancelled color drag restores saved value without saving preview");
        Check(Mathf.Abs(colorRow.Find("ColorPreview").GetComponent<UnityEngine.UI.Image>().color.b - .25f) < .001f,
            "cancelled color preview reveals the latest externally changed actual value");
        RectTransform row = colorRow as RectTransform;
        for (int i = 0; i < 4; i++)
        {
            string axis = new string[] { "R", "G", "B", "A" }[i];
            Rect bar = BoundsIn(colorRow.Find(axis + "Slider") as RectTransform, row);
            Rect exact = BoundsIn(colorRow.Find(axis) as RectTransform, row);
            Check(bar.width >= 180 && exact.width >= 100 && exact.xMin - bar.xMax >= 6,
                axis + ": gradient and exact input have usable nonoverlapping bounds");
            File.AppendAllText(Path.Combine(output, "color-geometry.txt"), axis + " slider=" + bar + " exact=" + exact + "\n");
        }
        page.Right.Reveal(row); yield return null; yield return null;
        CheckRaycast(red, page.Domain, "RGBA gradient slider is reachable through the actual canvas");
        Canvas canvas = red.GetComponentInParent<Canvas>();
        GraphicRaycaster raycaster = red.GetComponentInParent<GraphicRaycaster>();
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : raycaster.eventCamera;
        RectTransform rail = red.GetComponent<RectTransform>();
        Vector2 start = RectTransformUtility.WorldToScreenPoint(camera, red.handleRect.TransformPoint(red.handleRect.rect.center));
        Vector2 finish = RectTransformUtility.WorldToScreenPoint(camera, rail.TransformPoint(new Vector3(rail.rect.xMin + rail.rect.width * .30f, rail.rect.center.y, 0)));
        Color beforeDrag = (Color)fixture["Types", "color"].BoxedValue;
        PointerEventData pointer = new PointerEventData(page.Domain) { button = PointerEventData.InputButton.Left,
            position = start, pressPosition = start, pointerPressRaycast = new RaycastResult { module = raycaster } };
        ExecuteEvents.Execute(red.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(red.gameObject, pointer, ExecuteEvents.initializePotentialDrag);
        ExecuteEvents.Execute(red.gameObject, pointer, ExecuteEvents.beginDragHandler);
        pointer.position = finish; ExecuteEvents.Execute(red.gameObject, pointer, ExecuteEvents.dragHandler);
        Check(red.Pending && Mathf.Abs(red.value - beforeDrag.r) > .2f && ((Color)fixture["Types", "color"].BoxedValue).Equals(beforeDrag),
            "native RGBA pointer drag changes preview without saving before release");
        ExecuteEvents.Execute(red.gameObject, pointer, ExecuteEvents.endDragHandler);
        ExecuteEvents.Execute(red.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        Check(!red.Pending && Mathf.Abs(((Color)fixture["Types", "color"].BoxedValue).r - red.value) < .001f,
            "native RGBA drag release saves the final value");
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "color-gradients.png")); yield return new WaitForEndOfFrame(); yield return null;
        RectTransform stringRow = page.Right.Content.Find("Setting_Types_string") as RectTransform;
        float originalWidth = (stringRow.Find("ExactValue") as RectTransform).rect.width;
        IDisposable hidden = ModSettingsPlugin.Instance.ConfigureEntryV1(fixture["Types", "string"],
            new Dictionary<string, object> { { "HideDefaultButton", true }, { "DispName", "Very long configuration name / 这是一项用于检查长配置名不会被空控件挤压的配置" } });
        yield return new WaitForSecondsRealtime(.35f); yield return null;
        stringRow = page.Right.Content.Find("Setting_Types_string") as RectTransform;
        Check(stringRow.Find("Default") == null && stringRow.Find("Confirm") == null, "absent row actions are not created as hidden placeholders");
        Rect nameBounds = BoundsIn(stringRow.Find("Name") as RectTransform, stringRow);
        Rect editorBounds = BoundsIn(stringRow.Find("ExactValue") as RectTransform, stringRow);
        Check(nameBounds.width > stringRow.rect.width * .45f && editorBounds.xMin > nameBounds.xMax
            && editorBounds.xMax > stringRow.rect.xMax - 15, "long name grows and editor reclaims missing default action space");
        hidden.Dispose(); yield return new WaitForSecondsRealtime(.35f); yield return null;
        stringRow = page.Right.Content.Find("Setting_Types_string") as RectTransform;
        Check(Mathf.Abs((stringRow.Find("ExactValue") as RectTransform).rect.width - originalWidth) < 1,
            "removing metadata override restores measured normal row geometry");
    }
}
