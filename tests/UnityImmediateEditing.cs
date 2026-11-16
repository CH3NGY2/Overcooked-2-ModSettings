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
        Check(help.color == Color.white && !help.text.Contains("立即保存") && !help.text.Contains("save immediately"),
            "valid input clears the validation error without restoring the removed fixed hint");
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
