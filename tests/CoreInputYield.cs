extern alias ConsumerSdk;
using System;
using System.Collections.Generic;
using OC2ModSettings;
using ModSettingsClient = ConsumerSdk::OC2ModSettings.SDK.ModSettingsClient;

internal static partial class CoreTests
{
    private static void VerifyInputYield()
    {
        Check(!new ModSettingsClient().SupportsInputYield, "input yield capability is absent before connecting");
        List<bool> states = new List<bool>();
        int failures = 0;
        using (InputYield input = new InputYield(delegate { failures++; }))
        {
            IDisposable broken = input.Subscribe(delegate { throw new InvalidOperationException("fixture callback"); });
            IDisposable lease = input.Subscribe(states.Add);
            Check(states.Count == 1 && !states[0] && failures == 1, "subscribe immediately reports closed despite another listener failing");
            input.SetPageOpen(true, 10);
            input.SetPageOpen(true, 10);
            Check(input.Active && states.Count == 2 && states[1] && failures == 2, "open notifies once and isolates listener exceptions");
            bool late = false;
            using (input.Subscribe(value => late = value)) Check(late, "late subscribe sees current ownership immediately");
            input.SetPageOpen(false, 11); input.Tick(11);
            Check(input.Active && states.Count == 2, "close preserves ownership for the closing frame");
            input.SetPageOpen(true, 12); input.Tick(12);
            Check(input.Active && states.Count == 2, "reopen before the next tick does not emit a false release");
            broken.Dispose();
            input.SetPageOpen(false, 13); input.Tick(14); input.Tick(15);
            Check(!input.Active && states.Count == 3 && !states[2] && failures == 2, "following frame notifies release exactly once");
            lease.Dispose(); lease.Dispose();
            input.SetPageOpen(true, 16);
            Check(input.Active && states.Count == 3, "disposed listener receives no future notifications");
            using (input.Subscribe(value => late = value))
            {
                Check(late, "snapshot is true before provider disposal");
                input.Dispose();
                Check(!input.Active && !late, "provider disposal releases and detaches listeners");
            }
        }
    }
}
