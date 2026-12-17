using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using OC2ModSettings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class ModSettingsUnityTests
{
    private IEnumerator VerifyModVersions(NativePage page)
    {
        Transform fixedRow = page.Left.Content.Find("Mod_" + PinnedMods.FixedFirstGuid);
        PluginInfo fixedPlugin;
        if (fixedRow != null && Chainloader.PluginInfos.TryGetValue(PinnedMods.FixedFirstGuid, out fixedPlugin) && fixedPlugin.Instance != null)
        {
            Transform fixedVersion = fixedRow.Find("Version");
            Check(fixedVersion != null && fixedVersion.GetComponent<T17Text>().text == "v" + fixedPlugin.Metadata.Version,
                "the fixed MOD row shows its actual BepInEx version without a pin affordance");
        }
        Transform unknown = page.Left.Content.Find("Mod_fixture.00");
        Check(unknown != null && unknown.Find("Version") == null,
            "an SDK config owner without loaded plugin metadata has no version label");

        const string longName = "Long configurable MOD name / 用于检查长名称布局的测试模组";
        const string renamed = "Renamed long configuration MOD / 更名后的测试模组";
        string owner = Info.Metadata.GUID;
        string expected = "v" + Chainloader.PluginInfos[owner].Metadata.Version;
        ConfigFile config = new ConfigFile(Path.Combine(output, "fixture-version.cfg"), false);
        config.SaveOnConfigSet = false;
        config.Bind("General", "Enabled", true, "Version display fixture");
        using (ModSettingsPlugin.Instance.RegisterConfigV1(owner, longName, "This is a configuration description", config))
        {
            yield return new WaitForSecondsRealtime(.35f);
            RectTransform row = page.Left.Content.Find("Mod_" + owner) as RectTransform;
            Check(row != null, "the explicitly registered test plugin has a MOD row");
            ModPin pin = row.GetComponent<ModPin>();
            Transform versionChild = row.Find("Version");
            T17Text version = versionChild == null ? null : versionChild.GetComponent<T17Text>();
            Check(pin.Title.text == longName && version != null && version.text == expected,
                "the long name and actual plugin version survive an SDK config override");
            Check(row.Find("Pin") == null && row.GetComponentInChildren<T17Button>(true) == row.GetComponent<T17Button>(),
                "MOD rows contain no separate pin button or reserved action control");

            ShowModList(page); page.Left.Reveal(row); Submit(row.GetComponent<T17Button>(), page);
            yield return null; yield return null; page.Domain.SetSelectedGameObject(row.gameObject);
            yield return null; yield return null; Canvas.ForceUpdateCanvases();
            Check(page.IsActiveMod(owner), "selecting a row activates its MOD before the selected-state capture");
            Rect titleBounds = BoundsIn(pin.Title.rectTransform, row);
            Rect versionBounds = BoundsIn(version.rectTransform, row);
            Check(versionBounds.xMin - titleBounds.xMax >= 8 && Mathf.Abs(versionBounds.center.y - titleBounds.center.y) < .1f,
                "the long title uses the full row up to a stable right-aligned version column");
            Check(row.GetComponent<Image>().color == page.Palette.Selected,
                "the active MOD uses the deeper selected-row background");
            Check(pin.Title.text == longName && !pin.Title.text.StartsWith("● "),
                "selection is not encoded by inserting a symbol into the MOD name");
            File.WriteAllLines(Path.Combine(output, "mod-versions-geometry.txt"), new string[] {
                "Screen=" + Screen.width + "x" + Screen.height, "Name=" + pin.Title.text, "Version=" + version.text,
                "NameBounds=" + titleBounds, "VersionBounds=" + versionBounds,
                "NameToVersionGap=" + (versionBounds.xMin - titleBounds.xMax), "SelectedBackground=" + row.GetComponent<Image>().color
            });
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "mod-list-selected.png"));
            yield return new WaitForEndOfFrame(); yield return null;

            using (ModSettingsPlugin.Instance.RegisterModDisplayNameV1(owner, renamed))
            {
                yield return new WaitForSecondsRealtime(.35f);
                Check(page.Left.Content.Find("Mod_" + owner) == row && pin.Title.text == renamed && version.text == expected,
                    "a live SDK rename updates only the title and retains the version label");
            }
        }
        yield return new WaitForSecondsRealtime(.35f);
        RectTransform current = page.Left.Content.Find("Mod_" + PageMemory.Selected) as RectTransform;
        page.Left.Reveal(current);
        if (current != null) page.Domain.SetSelectedGameObject(current.gameObject);
        yield return null; yield return null;
        T17Button fixtureTab = page.Left.Content.Find("Mod_fixture.00").GetComponent<T17Button>();
        ShowModList(page); Submit(fixtureTab, page); yield return null; yield return null;
    }

    private static PointerEventData PointerClick(T17EventSystem domain, GameObject target, PointerEventData.InputButton button)
    {
        RectTransform rect = target.GetComponent<RectTransform>();
        PointerEventData data = new PointerEventData(domain) { button = button,
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
        List<RaycastResult> hits = new List<RaycastResult>(); domain.RaycastAll(data, hits);
        if (hits.Count > 0)
        {
            data.pointerPressRaycast = hits[0]; data.pointerCurrentRaycast = hits[0];
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler);
        }
        return data;
    }

    private IEnumerator VerifyPins(NativePage page)
    {
        if (fixtureCount < 2) yield break;
        OpenMod(page, "fixture.01"); yield return null; yield return null; yield return null;
        const string activeSetting = "Setting_General_Enabled";
        string guid = "fixture." + (fixtureCount == 2 ? 0 : fixtureCount - 1).ToString("D2");
        T17Button candidate = page.Left.Content.Find("Mod_" + guid).GetComponent<T17Button>();
        ModPin row = candidate.GetComponent<ModPin>();
        string[] originalOrder = new string[page.Left.Content.childCount];
        for (int i = 0; i < originalOrder.Length; i++) originalOrder[i] = page.Left.Content.GetChild(i).name;
        float right = page.Right.Content.anchoredPosition.y;
        Transform activeRow = page.Right.Content.Find(activeSetting);
        Transform fixedRow = page.Left.Content.Find("Mod_" + PinnedMods.FixedFirstGuid);
        if (fixedRow != null)
        {
            Check(fixedRow.GetSiblingIndex() == 0 && fixedRow.Find("Pin") == null,
                "HostUtilities remains fixed first without a separate pin button");
            ModPin fixedMod = fixedRow.GetComponent<ModPin>();
            Check(fixedMod.Title.color.r > .95f && fixedRow.Find("PinnedMark").GetComponent<Image>().enabled,
                "fixed arcade MOD displays the gold pinned-state style without a toggle action");
            string before = File.ReadAllText(ModSettingsPlugin.Instance.Config.ConfigFilePath);
            page.TogglePin(PinnedMods.FixedFirstGuid);
            Check(!ModSettingsPlugin.Instance.Pins.Contains(PinnedMods.FixedFirstGuid)
                && File.ReadAllText(ModSettingsPlugin.Instance.Config.ConfigFilePath) == before,
                "fixed HostUtilities row ignores attempted toggles without writing configuration");
        }

        if (row.IsPinned) page.TogglePin(guid);
        page.Left.Reveal(candidate.GetComponent<RectTransform>());
        T17Button activeTab = page.Left.Content.Find("Mod_fixture.01").GetComponent<T17Button>();
        page.Domain.SetSelectedGameObject(activeTab.gameObject); yield return null; yield return null;
        Color actualBackground = activeTab.GetComponent<Image>().color, expectedBackground = page.Palette.Selected;
        Check(Mathf.Abs(actualBackground.r - expectedBackground.r) < .01f
            && Mathf.Abs(actualBackground.g - expectedBackground.g) < .01f
            && Mathf.Abs(actualBackground.b - expectedBackground.b) < .01f,
            "selected row stays visibly deeper while the pointer is away");
        Check(row.Title.color.b > .5f,
            "an ordinary unpinned MOD keeps its normal title color");

        RectTransform bounds = candidate.GetComponent<RectTransform>();
        page.Left.Reveal(bounds); yield return null; yield return null; Canvas.ForceUpdateCanvases();
        right = page.Right.Content.anchoredPosition.y;
        Canvas canvas = candidate.GetComponentInParent<Canvas>();
        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : raycaster.eventCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, bounds.TransformPoint(bounds.rect.center));
        PointerEventData rightClick = new PointerEventData(page.Domain) { button = PointerEventData.InputButton.Right, position = screen };
        List<RaycastResult> hits = new List<RaycastResult>(); page.Domain.RaycastAll(rightClick, hits);
        string hitTrace = "RightClick=" + screen + " bounds=" + bounds.rect + " active=" + candidate.gameObject.activeInHierarchy;
        foreach (RaycastResult hit in hits) hitTrace += " " + hit.gameObject.name + "/" + ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject);
        File.AppendAllText(Path.Combine(output, "pin-right-click.txt"), hitTrace + "\n");
        Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Selectable>() == candidate
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == candidate.gameObject,
            "the real Unity raycast routes a right click on the row to its context-menu handler");
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, rightClick, ExecuteEvents.pointerClickHandler);
        yield return null; yield return null;
        Transform menu = canvas.transform.Find("ModPinContextMenu");
        Check(menu != null && menu.Find("Menu/TogglePin").GetComponentInChildren<T17Text>().text == Texts.Pin,
            "right-click opens a localized Pin action without activating the row");
        Check(activeRow != null && page.Right.Content.Find(activeSetting) == activeRow,
            "opening the pin menu does not activate another MOD");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "pin-context-unpinned.png"));
        yield return new WaitForEndOfFrame(); yield return null;

        T17Button action = menu.Find("Menu/TogglePin").GetComponent<T17Button>();
        right = page.Right.Content.anchoredPosition.y;
        PointerClick(page.Domain, action.gameObject, PointerEventData.InputButton.Left);
        yield return null; yield return null;
        Check(row.IsPinned && ModDisplayTabOrderIsStable(page, ModSettingsPlugin.Instance.Pins),
            "choosing Pin moves the owner into the GUID-sorted pinned group");
        Check(activeRow != null && page.Right.Content.Find(activeSetting) == activeRow,
            "pinning a different MOD does not activate it");
        float maximumLeftScroll = Mathf.Max(0, page.Left.Content.rect.height - page.Left.Viewport.rect.height);
        Check(page.Left.Content.anchoredPosition.y >= 0 && page.Left.Content.anchoredPosition.y <= maximumLeftScroll + 1
            && Mathf.Abs(right - page.Right.Content.anchoredPosition.y) < 1,
            "pin reorder keeps the left scroll within bounds and preserves the independent settings scroll");
        ConfigFile persisted = new ConfigFile(ModSettingsPlugin.Instance.Config.ConfigFilePath, false);
        using (PinnedMods reloaded = new PinnedMods(persisted)) Check(reloaded.Contains(guid), "pin GUID persists through a fresh ConfigFile read");
        Check(row.Title.color.r > .95f && row.Title.color.g > .75f && row.Title.color.b < .4f
            && row.transform.Find("PinnedMark").GetComponent<Image>().enabled,
            "pinned MOD is identified by a gold title and a thin gold row-edge mark");
        page.Left.Content.anchoredPosition = Vector2.zero;
        yield return null; yield return null; Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "settings-pinned.png"));
        yield return new WaitForEndOfFrame(); yield return null;

        page.Left.Reveal(candidate.GetComponent<RectTransform>()); yield return null; yield return null; Canvas.ForceUpdateCanvases();
        PointerClick(page.Domain, candidate.gameObject, PointerEventData.InputButton.Right);
        yield return null; yield return null;
        menu = canvas.transform.Find("ModPinContextMenu");
        Check(menu != null && menu.Find("Menu/TogglePin").GetComponentInChildren<T17Text>().text == Texts.Unpin,
            "right-clicking a pinned row offers Unpin");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "pin-context-pinned.png"));
        yield return new WaitForEndOfFrame(); yield return null;
        action = menu.Find("Menu/TogglePin").GetComponent<T17Button>();
        PointerClick(page.Domain, action.gameObject, PointerEventData.InputButton.Left);
        yield return null; yield return null;
        bool restored = !row.IsPinned && page.Left.Content.childCount == originalOrder.Length;
        for (int i = 0; restored && i < originalOrder.Length; i++) restored &= page.Left.Content.GetChild(i).name == originalOrder[i];
        Check(restored, "choosing Unpin restores prior stable order while preserving existing user pins");
        Check(!row.transform.Find("PinnedMark").GetComponent<Image>().enabled,
            "unpinning removes the gold state mark without changing the row layout");
        page.Left.Content.anchoredPosition = Vector2.zero;
        yield return null; yield return null; Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "settings-unpinned.png"));
        yield return new WaitForEndOfFrame(); yield return null;
        T17Button first = page.Left.Content.Find("Mod_fixture.00").GetComponent<T17Button>();
        ShowModList(page); Submit(first, page); yield return null; yield return null;
        Check(page.IsActiveMod("fixture.00") && page.Right.Content.Find("Setting_Types_boolean") != null,
            "pin-menu scenarios restore the initial MOD settings context for subsequent checks");
        page.Domain.SetSelectedGameObject(first.gameObject);
        yield return null; yield return null;
    }

}
