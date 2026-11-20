using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using OC2ModSettings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class ModSettingsUnityTests
{
    private static KeyCode testToggleKey;
    private static bool TestTogglePress(KeyCode key) { return key == testToggleKey; }
    private static IEnumerable<CodeInstruction> UseScriptedToggleInput(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo source = AccessTools.Method(typeof(Input), "GetKeyDown", new Type[] { typeof(KeyCode) });
        foreach (CodeInstruction instruction in instructions)
        {
            if (Equals(instruction.operand, source)) instruction.operand = AccessTools.Method(typeof(ModSettingsUnityTests), "TestTogglePress");
            yield return instruction;
        }
    }
    private IEnumerator PressConfiguredKey(KeyCode key)
    {
        // Replace only the hardware read; production Update, the configured key and HUD prefix all run.
        MethodInfo read = AccessTools.PropertyGetter(typeof(NativeShortcut), "Pressed");
        testToggleKey = key;
        harmony.Patch(read, null, null, new HarmonyMethod(typeof(ModSettingsUnityTests), "UseScriptedToggleInput"));
        try { yield return null; }
        finally { harmony.Unpatch(read, HarmonyPatchType.Transpiler, harmony.Id); testToggleKey = KeyCode.None; }
        yield return null;
    }
    private IEnumerator VerifyShortcutPicker(NativePage page)
    {
        T17Button picker = page.transform.Find("SettingsBody/ToggleShortcut").GetComponent<T17Button>();
        RectTransform rect = picker.GetComponent<RectTransform>(), body = picker.transform.parent as RectTransform;
        Vector3[] corners = new Vector3[4]; rect.GetWorldCorners(corners);
        Vector3 min = body.InverseTransformPoint(corners[0]), max = body.InverseTransformPoint(corners[2]);
        float gap = body.InverseTransformPoint(page.Left.Viewport.TransformPoint(new Vector3(0, page.Left.Viewport.rect.yMin, 0))).y - max.y;
        Check(rect.rect.width >= 260 && rect.rect.height == 40 && gap >= 6
            && (min.y - body.rect.yMin) / body.rect.height > .125f
            && max.x < body.rect.xMin + body.rect.width * .21f, "footer shortcut fits the left notch without touching the list or description");
        CheckRaycast(picker, page.Domain, "shortcut footer is a real topmost hit target");
        File.WriteAllText(Path.Combine(output, "shortcut-picker-geometry.txt"), "Screen=" + Screen.width + "x" + Screen.height
            + "\nShortcut=" + rect.rect + "\nGap below list=" + gap + "\nBottomInBody=" + ((min.y - body.rect.yMin) / body.rect.height));
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "shortcut-picker.png")); yield return new WaitForEndOfFrame(); yield return null;

        T17Button top = page.Left.Content.GetChild(0).GetComponent<T17Button>();
        page.Domain.SetSelectedGameObject(top.gameObject); yield return null; yield return null;
        ExecuteEvents.Execute(top.gameObject, new AxisEventData(page.Domain) { moveDir = MoveDirection.Up }, ExecuteEvents.moveHandler);
        yield return null; yield return null;
        Check(page.Domain.currentSelectedGameObject == picker.gameObject && picker.navigation.selectOnUp != null
            && picker.navigation.selectOnRight != null, "game directional navigation reaches the shortcut footer from the list");
        Submit(picker, page); yield return null; yield return null;
        ConfigEntryBase setting = Shortcut.Setting.Entry;
        KeyCode original = Shortcut.Key;
        KeyCode replacement = original == KeyCode.F8 ? KeyCode.F9 : KeyCode.F8;
        Transform choices = page.Overlay.Root.Find("Dialog/Choices/Viewport/Content");
        Check(choices.childCount == 13 && Caption(page.Overlay.Root.Find("Dialog/Title")) == Texts.ToggleKey,
            "shortcut dropdown shows the reserved-safe default and twelve function keys");
        Check(Caption(page.Domain.currentSelectedGameObject.transform) == ValueCodec.Format(Shortcut.Setting, original),
            "opening the shortcut list focuses the currently configured key");
        T17Button target = FindShortcutChoice(choices, replacement);
        Check(target != null, "the replacement key has an actual choice button");
        page.Domain.SetSelectedGameObject(target.gameObject); yield return null; yield return null;
        ModSettingsPlugin.Instance.RefreshV1(); yield return new WaitForSecondsRealtime(.4f); yield return null; yield return null;
        Check(page.Overlay.IsOpen && Caption(page.Domain.currentSelectedGameObject.transform) == replacement.ToString(),
            "an SDK directory refresh keeps the open footer list and restores the highlighted choice");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "shortcut-picker-choices.png")); yield return new WaitForEndOfFrame(); yield return null;
        target = FindShortcutChoice(page.Overlay.Root.Find("Dialog/Choices/Viewport/Content"), replacement);
        CheckRaycast(target, page.Domain, "focused function key is visible and receives native raycasts");
        Submit(target, page); yield return null; yield return null;
        Check(!page.Overlay.IsOpen && page.Domain.currentSelectedGameObject == picker.gameObject
            && Caption(picker.transform).Contains(replacement.ToString()), "selecting a key updates the footer and returns focus without closing the page");
        ConfigFile disk = new ConfigFile(setting.ConfigFile.ConfigFilePath, false);
        Check(disk.Bind(setting.Definition, NativeShortcut.DefaultKey).Value == replacement && Shortcut.Key == replacement,
            "chosen key saves immediately and a fresh BepInEx config reads the same key");
        IEnumerator press = PressConfiguredKey(original); while (press.MoveNext()) yield return press.Current;
        Check(Shortcut.ActivePage == page, "previous key no longer toggles the settings page");
        press = PressConfiguredKey(replacement); while (press.MoveNext()) yield return press.Current;
        Check(Shortcut.ActivePage == null, "new key closes the real global page");
        press = PressConfiguredKey(original); while (press.MoveNext()) yield return press.Current;
        Check(Shortcut.ActivePage == null, "previous key cannot reopen the hidden page");
        press = PressConfiguredKey(replacement); while (press.MoveNext()) yield return press.Current;
        Check(Shortcut.ActivePage == page, "new key opens the cached global page");
        Transform rebind = page.Right.Content.Find("Setting_Types_enum/Rebind");
        object previousBinding = fixture["Types", "enum"].BoxedValue;
        Submit(rebind, page); yield return null;
        KeyCapture capture = rebind.parent.GetComponent<KeyCapture>(); capture.AcceptKey(replacement, new KeyCode[0]);
        Check(capture.enabled && Equals(previousBinding, fixture["Types", "enum"].BoxedValue), "the newly reserved key is not assigned during inline capture");
        capture.AcceptKey(original, new KeyCode[0]); yield return null;
        Check(Equals(original, fixture["Types", "enum"].BoxedValue) && !page.Domain.IsDisabled(), "the former reserved key can now be bound in another MOD");
        fixture["Types", "enum"].BoxedValue = previousBinding;
        Submit(picker, page); yield return null; yield return null;
        Submit(FindShortcutChoice(page.Overlay.Root.Find("Dialog/Choices/Viewport/Content"), original), page);
        yield return null; yield return null;
        Check(Shortcut.Key == original && !page.Overlay.IsOpen, "the original key can be selected again through the same dropdown");
    }

    private T17Button FindShortcutChoice(Transform choices, KeyCode key)
    {
        string label = ValueCodec.Format(Shortcut.Setting, key);
        foreach (T17Button option in choices.GetComponentsInChildren<T17Button>())
            if (Caption(option.transform) == label) return option;
        return null;
    }
}
