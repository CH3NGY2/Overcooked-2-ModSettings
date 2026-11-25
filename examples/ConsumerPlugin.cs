using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using OC2ModSettings.SDK;

namespace ModSettingsExample
{
    [BepInPlugin("example.modsettings.consumer", "MOD Settings consumer example", "1.0.0")]
    [BepInDependency(ModSettingsClient.ServiceGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class ConsumerPlugin : BaseUnityPlugin
    {
        private readonly ModSettingsClient client = new ModSettingsClient();
        private const string Section = "General", EnabledKey = "Enabled", CheckAction = "check", DetailsAction = "details";
        private IDisposable translations, renderer, action, attached;

        private void Start()
        {
            ConfigEntry<bool> enabled = Config.Bind(Section, EnabledKey, true,
                new ConfigDescription("Enable this example feature.", null,
                    new ModSettingsAttributes { DispName = "Enable feature", CategoryOrder = 100, Order = 20 }));
            try
            {
                if (!client.Connect()) return;
                string owner = Info.Metadata.GUID;
                if (client.SupportsTranslations)
                    translations = client.RegisterTranslations(owner, new Dictionary<string, IDictionary<string, string>> {
                        { "zh-CN", new Dictionary<string, string> {
                            { ModSettingsTranslations.ModName, "示例 MOD" },
                            { ModSettingsTranslations.Group(Section), "常用功能" },
                            { ModSettingsTranslations.ConfigName(Section, EnabledKey), "开启功能" },
                            { ModSettingsTranslations.ConfigDescription(Section, EnabledKey), "开启后启用示例功能。" },
                            { ModSettingsTranslations.ActionTitle(CheckAction), "检查服务状态" },
                            { ModSettingsTranslations.ActionLabel(CheckAction), "立即\n检查" },
                            { ModSettingsTranslations.ActionTitle(DetailsAction), "功能详情" },
                            { ModSettingsTranslations.ActionLabel(DetailsAction), "查看详情" }
                        } }
                    });
                if (client.SupportsActions)
                {
                    action = client.RegisterAction(owner, CheckAction,
                        new ModSettingsAction("Check service status", delegate { Logger.LogInfo("Check status"); }) {
                            ButtonLabel = "Check now", Category = Section, CategoryOrder = 100, Order = 19 });
                    attached = client.RegisterAction(owner, DetailsAction,
                        new ModSettingsAction("Feature details", delegate { Logger.LogInfo("Show feature details"); }) {
                            Entry = enabled, ButtonLabel = "View details" });
                }
                renderer = client.Renderer(enabled, NativeBooleanRenderer.Protocol());
            }
            catch (Exception error) { Logger.LogWarning("Optional MOD Settings integration: " + error.Message); }
        }

        private void OnDestroy()
        {
            if (attached != null) attached.Dispose(); if (action != null) action.Dispose();
            if (renderer != null) renderer.Dispose(); if (translations != null) translations.Dispose();
        }
    }
}
