using System;
using System.IO;
using System.Collections;
using BepInEx.Configuration;
using OC2ModSettings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class ModSettingsUnityTests
{
    private static Rect BoundsIn(RectTransform item, Transform space)
    {
        Vector3[] corners = new Vector3[4]; item.GetWorldCorners(corners);
        Vector3 min = space.InverseTransformPoint(corners[0]), max = min;
        foreach (Vector3 point in corners)
        { Vector3 local = space.InverseTransformPoint(point); min = Vector3.Min(min, local); max = Vector3.Max(max, local); }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
    private void VerifyLayout(NativePage page)
    {
        Transform body = page.transform.Find("SettingsBody");
        RectTransform backer = body.Find("HeaderBacker") as RectTransform;
        VerifyBanner(page);
        Rect banner = BoundsIn(backer, body);
        Rect search = BoundsIn(body.Find("Search") as RectTransform, body);
        Check(body.Find("CurrentMod") == null && page.Right.Content.Find("Search") == null,
            "duplicate MOD title removed and search moved outside scrolling settings");
        Rect right = BoundsIn(page.Right.Viewport, body);
        Rect left = BoundsIn(page.Left.Viewport, body);
        Rect close = BoundsIn(body.Find("CloseModSettings") as RectTransform, body);
        Rect clear = BoundsIn(body.Find("ClearSearch") as RectTransform, body);
        Rect gear = BoundsIn(body.Find("SettingsActions") as RectTransform, body);
        Rect help = BoundsIn(body.Find("Explanation") as RectTransform, body);
        Check(search.xMin - banner.xMax >= 8, "top-right search sits beside blue banner with eight UI units clearance");
        float gap = search.yMin - right.yMax;
        Check(gap >= 8 && Mathf.Abs(right.yMax - left.yMax) < 1 && search.height >= 42 && search.width >= 300
            && body.Find("ModSettingsContent/CategoryTabs") == null, "settings use the full right column without a top group strip");
        Rect frame = ((RectTransform)body).rect;
        Check(Mathf.Abs(clear.xMin - search.xMax - 8) < .1f && Mathf.Abs(gear.xMin - clear.xMax - 8) < .1f
            && Mathf.Abs(close.xMin - gear.xMax - 8) < .1f && clear.width >= 40 && gear.width >= 40 && close.width >= 140
            && Mathf.Abs(close.height - search.height) < .1f && Mathf.Abs(clear.height - search.height) < .1f
            && Mathf.Abs(close.center.y - search.center.y) < .1f && Mathf.Abs(clear.center.y - search.center.y) < .1f
            && Mathf.Abs(gear.center.y - search.center.y) < .1f,
            "search, adjacent clear button, gear and close have separate aligned hit areas");
        Check(help.xMin >= frame.xMin + frame.width * .20f && help.xMax <= frame.xMax
            && help.yMax < right.yMin - 8, "Description footer clears the native lower notch and viewport");
        File.WriteAllText(Path.Combine(output, "layout-checks.txt"), "Banner=" + banner + "\nFrame=" + frame + "\nSearch=" + search
            + "\nBannerGap=" + (search.xMin - banner.xMax) + "\nSearchGap=" + gap
            + "\nLeft=" + left + "\nRight=" + right + "\nClear=" + clear + "\nClose=" + close + "\nHelp=" + help);
        OpenMod(page, "fixture.00");
        Transform view = GroupView(page), groups = GroupContent(page);
        T17Button back = view.Find("BackToMods").GetComponent<T17Button>();
        T17Button types = groups.Find("Group_Types").GetComponent<T17Button>();
        T17Button other = groups.Find("Group_ZZOther").GetComponent<T17Button>();
        Rect backRect = BoundsIn((RectTransform)back.transform, body), groupRect = BoundsIn((RectTransform)types.transform, body);
        Check(view.gameObject.activeSelf && !page.Left.Scroll.gameObject.activeSelf && backRect.width < groupRect.width
            && backRect.height < groupRect.height && backRect.yMin > groupRect.yMax && !back.transform.IsChildOf(groups)
            && back.navigation.selectOnDown == types && types.navigation.selectOnUp == back,
            "left column swaps to groups with a smaller fixed Back button and up/down navigation");
        T17Text heading = view.Find("Heading/ModName").GetComponent<T17Text>();
        Rect title = BoundsIn(heading.rectTransform, body);
        float groupGap = title.yMin - groupRect.yMax;
        Check(title.xMin - backRect.xMax >= 8 && Mathf.Abs(title.center.y - backRect.center.y) < 1
            && groupGap >= 8 && groupGap <= 12 && !heading.raycastTarget && heading.color == Color.black
            && heading.text == Caption(page.Left.Content.Find("Mod_fixture.00")) && view.Find("GroupCaption") == null,
            "black MOD title shares the fixed Back row and groups start directly below");
        File.AppendAllText(Path.Combine(output, "group-header-geometry.txt"), "Back=" + backRect + " Title=" + title
            + " Title color=" + heading.color + " First group=" + groupRect + " Gap=" + groupGap + Environment.NewLine);
        Check(BoundsIn(page.Right.Viewport, body) == right && page.Right.Content.Find("Setting_Types_boolean") != null,
            "opening the group list keeps the settings viewport unchanged");
        Submit(other, page);
        Check(page.Right.Content.Find("Setting_ZZOther_grouped") != null && groups.Find("Group_ZZOther") == other.transform
            && other.transform.Find("SelectedMark").GetComponent<Image>().enabled, "click selects a group in place");
        Submit(types, page);
        string[] inline = { "boolean", "byte", "string", "range", "choice", "shortcut", "enum" };
        foreach (string key in inline)
        {
            RectTransform row = page.Right.Content.Find("Setting_Types_" + key) as RectTransform;
            if (row == null) continue;
            Rect label = BoundsIn(row.Find("Name") as RectTransform, row);
            string path = key == "boolean" ? "Toggle" : key == "choice" ? "Dropdown" : key == "shortcut" ? "Capture" : key == "enum" ? "KeyList" : "ExactValue";
            Rect editor = BoundsIn(row.Find(key == "shortcut" ? "ShortcutValue" : path) as RectTransform, row);
            Check(row.rect.height <= 72 && editor.xMin - label.xMax >= 8
                && Mathf.Abs(editor.center.y - label.center.y) <= 3, key + ": compact name and editor share one row without overlap");
            Check(row.Find("Confirm") == null && row.Find("ComponentConfirm") == null && row.Find("CustomConfirm") == null,
                key + ": no confirmation button or hidden placeholder exists");
        }
        Transform toggle = page.Right.Content.Find("Setting_Types_boolean/Toggle");
        if (toggle != null)
        {
            string translated;
            bool value = (bool)fixture["Types", "boolean"].BoxedValue;
            Check(Localization.Get(value ? "OptionValue.On" : "OptionValue.Off", out translated)
                && toggle.GetComponentInChildren<T17Text>().text == translated, "boolean uses game's current-language ON/OFF translation");
        }
    }
    private IEnumerator VerifyGroupNavigation(NativePage page)
    {
        ConfigFile config = new ConfigFile(Path.Combine(output, "group-navigation.cfg"), false);
        for (int i = 0; i < 20; i++) config.Bind("Group" + i.ToString("00"), "Enabled", true, "fixture");
        IDisposable registration = ModSettingsPlugin.Instance.RegisterConfigV1("fixture.groups", "Group navigation", "fixture", config);
        try
        {
            ShowModList(page); yield return new WaitForSecondsRealtime(.4f);
            RectTransform mod = (RectTransform)page.Left.Content.Find("Mod_fixture.groups");
            page.Left.Reveal(mod); Canvas.ForceUpdateCanvases();
            float saved = page.Left.Content.anchoredPosition.y;
            ClickButton(page, mod.GetComponent<T17Button>());
            Transform view = GroupView(page), content = GroupContent(page);
            RectTransform back = (RectTransform)view.Find("BackToMods"); Vector2 backPosition = back.anchoredPosition;
            CanvasGroup fade = view.GetComponent<CanvasGroup>();
            Check(fade.alpha < 1 && !page.Left.Scroll.gameObject.activeSelf, "groups fade in without leaving MOD buttons active");
            yield return new WaitForSecondsRealtime(.2f);
            Check(fade.alpha == 1 && content.childCount == 20, "group transition settles with all groups available");
            ScrollRect scroll = view.Find("Groups").GetComponent<ScrollRect>();
            ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject, new PointerEventData(page.Domain)
                { scrollDelta = new Vector2(0, -6) }, ExecuteEvents.scrollHandler);
            yield return null;
            float offset = scroll.content.anchoredPosition.y;
            Check(scroll.vertical && scroll.verticalScrollbar.isActiveAndEnabled && offset > 0 && back.anchoredPosition == backPosition
                && page.Right.Content.Find("Setting_Group00_Enabled") != null, "wheel scrolls groups without moving Back or changing settings");
            T17Button target = content.Find("Group_Group05").GetComponent<T17Button>();
            Canvas.ForceUpdateCanvases(); ClickButton(page, target);
            yield return null; yield return null; yield return null;
            Check(Mathf.Abs(scroll.content.anchoredPosition.y - offset) < .1f
                && page.Right.Content.Find("Setting_Group05_Enabled") != null, "clicking a visible group does not recenter its list");
            File.WriteAllText(Path.Combine(output, "group-navigation.txt"), "back=" + back.rect + " group=" + ((RectTransform)target.transform).rect
                + " list=" + scroll.viewport.rect + " right=" + page.Right.Viewport.rect + Environment.NewLine
                + "MOD offset=" + saved + " group offset=" + offset);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "group-navigation.png")); yield return new WaitForEndOfFrame();
            Transform rightRow = page.Right.Content.Find("Setting_Group05_Enabled");
            ModPin pin = content.Find("Group_Group06").GetComponent<ModPin>();
            Transform canvas = page.GetComponentInParent<Canvas>().transform;
            PointerClick(page.Domain, pin.gameObject, PointerEventData.InputButton.Right); yield return null;
            Transform togglePin = canvas.Find("ModPinContextMenu/Menu/TogglePin");
            Check(togglePin != null && Caption(togglePin) == Texts.Pin, "group right-click uses the existing pin menu");
            Submit(togglePin, page); yield return null; yield return null;
            Image pinMark = pin.transform.Find("PinnedMark").GetComponent<Image>();
            Check(pin.IsPinned && pinMark.enabled && pin.Title.color == pinMark.color && pin.transform.GetSiblingIndex() == 0
                && back.GetComponent<T17Button>().navigation.selectOnDown == pin.Owner, "group pin uses gold title, marker and first position");
            Check(page.Right.Content.Find("Setting_Group05_Enabled") == rightRow && !ModSettingsPlugin.Instance.Pins.Contains("fixture.groups"),
                "pinning a group neither selects it nor pins its MOD");
            scroll.content.anchoredPosition = Vector2.zero; yield return null; yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "group-pinned.png")); yield return new WaitForEndOfFrame();
            PointerClick(page.Domain, pin.gameObject, PointerEventData.InputButton.Right); yield return null;
            togglePin = canvas.Find("ModPinContextMenu/Menu/TogglePin");
            Check(togglePin != null && Caption(togglePin) == Texts.Unpin, "right-click on a pinned group offers unpin");
            Submit(togglePin, page); yield return null; yield return null;
            Check(!pin.IsPinned && !pinMark.enabled && pin.transform.GetSiblingIndex() == 6
                && page.Right.Content.Find("Setting_Group05_Enabled") == rightRow, "unpin restores original group order without rebuilding settings");
            ClickButton(page, back.GetComponent<T17Button>()); yield return null; yield return null;
            GameObject focused = page.Domain.currentSelectedGameObject;
            float restored = page.Left.Content.anchoredPosition.y;
            Transform prompt = page.Right.Content.Find("ChooseMod");
            Check(!view.gameObject.activeSelf && focused == mod.gameObject && Mathf.Abs(restored - saved) < .1f
                && !mod.Find("SelectedMark").GetComponent<Image>().enabled, "Back restores MOD focus and scroll without selecting it: "
                + (focused == null ? "no focus" : focused.name) + ", " + saved + " -> " + restored + ", groups open=" + view.gameObject.activeSelf);
            Check(PageMemory.Selected == null && prompt != null && page.Right.Content.childCount == 1
                && Caption(prompt) == Texts.ChooseMod && page.Right.Content.anchoredPosition == Vector2.zero
                && !page.Right.Bar.gameObject.activeSelf && !page.transform.Find("SettingsBody/Search").GetComponent<NativeTextInput>().IsInteractable(),
                "Back removes settings and restores the choose-MOD prompt");
            yield return new WaitForSecondsRealtime(.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "settings-back-to-mods.png")); yield return new WaitForEndOfFrame();
            ClickButton(page, mod.GetComponent<T17Button>()); yield return null; yield return null; yield return null;
            Check(page.Right.Content.Find("Setting_Group05_Enabled") != null, "reentering a MOD restores its last selected group");
            page.Cancel(); yield return null; yield return null;
            Check(page.gameObject.activeSelf && !view.gameObject.activeSelf && PageMemory.Selected == null
                && page.Right.Content.Find("ChooseMod") != null, "cancel returns one level to the MOD list and clears settings");
        }
        finally { registration.Dispose(); }
        yield return new WaitForSecondsRealtime(.4f);
    }
    private void VerifyBanner(NativePage page)
    {
        RectTransform banner = (RectTransform)page.transform.Find("SettingsBody/HeaderBacker");
        T17Text title = banner.Find("Header").GetComponent<T17Text>();
        T17Text version = banner.Find("PluginVersion").GetComponent<T17Text>();
        Rect t = BoundsIn(title.rectTransform, banner), v = BoundsIn(version.rectTransform, banner);
        float versionInset = banner.rect.xMax - v.xMax;
        SupportedLanguages language = Localization.GetLanguage();
        Check(title.text == Texts.PanelTitle && version.text == "v" + expectedVersion
            && (language != SupportedLanguages.Chinese || title.text == "MOD 设置面板"), "banner shows the requested title and loaded plugin version in " + language);
        Check(Mathf.Abs(t.center.x - banner.rect.center.x) < 1 && t.xMax < v.xMin && versionInset >= 40
            && v.yMin > banner.rect.yMin && v.center.y < t.center.y && !version.raycastTarget,
            "the centered title and inset version have separate space inside the banner");
        File.AppendAllText(Path.Combine(output, "banner-layout.txt"), language + " version right inset=" + versionInset + Environment.NewLine);
        foreach (T17Text label in new T17Text[] { title, version })
        {
            TextGenerator glyphs = label.cachedTextGenerator;
            bool rendered = glyphs.Populate(label.text, label.GetGenerationSettings(label.rectTransform.rect.size));
            float left = float.MaxValue, right = float.MinValue;
            for (int i = 0; i + 7 < glyphs.verts.Count; i += 4)
            {
                float x = glyphs.verts[i].position.x, end = glyphs.verts[i + 1].position.x;
                if (end <= x) continue;
                left = Mathf.Min(left, x / label.pixelsPerUnit); right = Mathf.Max(right, end / label.pixelsPerUnit);
            }
            File.AppendAllText(Path.Combine(output, "banner-layout.txt"), language + " " + label.name + " " + label.text
                + " rect=" + BoundsIn(label.rectTransform, banner) + " font=" + label.font.name + " lines=" + glyphs.lineCount
                + " glyphs=" + glyphs.characterCountVisible + " x=" + left + ":" + right + Environment.NewLine);
            Check(label.isActiveAndEnabled && rendered && glyphs.lineCount == 1 && glyphs.characterCountVisible >= label.text.Length
                && right > left && left >= label.rectTransform.rect.xMin - 4 && right <= label.rectTransform.rect.xMax + 4,
                label.name + " renders fully on one line in " + language);
        }
    }
}
