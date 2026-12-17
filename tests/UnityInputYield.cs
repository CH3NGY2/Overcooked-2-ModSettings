using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using OC2ModSettings;
using OC2ModSettings.SDK;
using UnityEngine;

public sealed partial class ModSettingsUnityTests
{
    private IEnumerator VerifyInputYield()
    {
        ModSettingsClient client = new ModSettingsClient();
        Check(client.Connect() && client.SupportsInputYield, "SDK connects to the elected provider's input yield API");
        List<bool> states = new List<bool>();
        NativePage page = Shortcut.CachedPage;
        MethodInfo update = AccessTools.Method(typeof(NativePage), "Update");
        harmony.Patch(update, null, null, new HarmonyMethod(typeof(ModSettingsUnityTests), "UseScriptedShortcutInput"));
        using (client.SubscribeInputYield(states.Add))
        try
        {
            Check(states.Count == 1 && !states[0] && !client.ShouldYieldInput(), "closed panel immediately reports that other MODs may handle input");
            Shortcut.Open();
            Check(Shortcut.ActivePage == page && states.Count == 2 && states[1] && client.ShouldYieldInput(),
                "opening the real page synchronously asks the consumer to yield");
            bool late = false;
            using (client.SubscribeInputYield(value => late = value)) Check(late, "SDK subscription while open immediately sees true");
            yield return new WaitForSecondsRealtime(.35f);
            OpenMod(page, "fixture.00"); yield return null; yield return null;
            Suppressor blocker = page.Domain.Disable(this);
            try
            {
                yield return null; yield return null;
                IEnumerator esc = ScriptInputYieldEscape(); while (esc.MoveNext()) yield return esc.Current;
                Check(Shortcut.ActivePage == page && client.ShouldYieldInput() && states.Count == 2,
                    "external suppression blocks page Esc without making consumers resume");
            }
            finally { page.Domain.ReleaseSuppressor(blocker); }
            page.Overlay.Choose("Input yield testing", new string[] { "Option" }, delegate {});
            IEnumerator cancel = ScriptInputYieldEscape(); while (cancel.MoveNext()) yield return cancel.Current;
            Check(!page.Overlay.IsOpen && Shortcut.ActivePage == page && states.Count == 2, "first Esc closes only the child overlay without releasing input");
            yield return null; yield return null;
            cancel = ScriptInputYieldEscape(); while (cancel.MoveNext()) yield return cancel.Current;
            Check(Shortcut.ActivePage == page && !GroupView(page).gameObject.activeSelf && client.ShouldYieldInput() && states.Count == 2,
                "second Esc returns from groups to MOD list without releasing input");
            yield return null; yield return null;
            cancel = ScriptInputYieldEscape(); while (cancel.MoveNext()) yield return cancel.Current;
            Check(Shortcut.ActivePage == null && client.ShouldYieldInput() && states.Count == 2,
                "Esc closes the real page but the subscribed consumer still yields for that frame");
            bool nativeCancelAllowed = (bool)AccessTools.Method(typeof(NativeHooks), "LobbyCancel").Invoke(null, null);
            Check(!nativeCancelAllowed, "existing native lobby cancel guard also keeps the closing Esc out of the lower panel");
            yield return null; yield return new WaitForEndOfFrame();
            Check(!client.ShouldYieldInput() && states.Count == 3 && !states[2], "the next frame resumes consumer input exactly once");
            Shortcut.Open();
            page.gameObject.SetActive(false);
            Check(client.ShouldYieldInput() && states.Count == 4 && states[3], "external page deactivation also holds input for the closing frame");
            yield return null; yield return new WaitForEndOfFrame();
            Check(!client.ShouldYieldInput() && states.Count == 5 && !states[4], "external deactivation releases consumers on the next frame");
        }
        finally
        {
            scriptedShortcutFrame = -1;
            harmony.Unpatch(update, HarmonyPatchType.Transpiler, harmony.Id);
            if (Shortcut.ActivePage != null) Shortcut.ActivePage.Hide(false, false);
        }
    }

    private static IEnumerator ScriptInputYieldEscape()
    {
        scriptedShortcutKey = KeyCode.Escape; scriptedShortcutRelease = true; scriptedShortcutFrame = Time.frameCount + 1;
        yield return null; yield return new WaitForEndOfFrame();
    }
}
