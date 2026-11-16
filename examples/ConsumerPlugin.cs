using System;
using BepInEx;
using BepInEx.Configuration;

namespace ModSettingsExample
{
    [BepInPlugin("example.modsettings.consumer", "MOD Settings consumer example", "1.0.0")]
    [BepInDependency(ModSettingsClient.ServiceGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class ConsumerPlugin : BaseUnityPlugin
    {
        private IDisposable display, renderer;
        private void Start()
        {
            ConfigEntry<bool> enabled = Config.Bind("General", "Enabled", true, "Example setting");
            ModSettingsClient client = new ModSettingsClient();
            if (!client.Connect()) return; // The mod's business behavior remains available.
            try
            {
                display = client.Register(Info.Metadata.GUID, "Example", "Example description", Config);
                renderer = client.Renderer(enabled, NativeBooleanRenderer.Protocol());
            }
            catch (Exception error) { Logger.LogWarning("Optional MOD Settings integration: " + error.Message); }
        }
        private void OnDestroy()
        { if (renderer != null) renderer.Dispose(); if (display != null) display.Dispose(); }
    }
}
