using System;
using BepInEx.Configuration;
using OC2ModSettings.SDK;
using UnityEngine;

namespace OC2ModSettings
{
    // Readiness is latched once. Loading, profile reloads and dialogs cannot revoke it.
    internal sealed class NativeShortcut : IDisposable
    {
        internal const KeyCode DefaultKey = KeyCode.BackQuote;
        internal static bool IsBindable(KeyCode key)
        { return key == DefaultKey || (key >= KeyCode.F1 && key <= KeyCode.F12); }

        // BepInEx 5's AcceptableValueList<T> requires IEquatable<T>, which KeyCode lacks.
        private sealed class ToggleKeys : AcceptableValueBase
        {
            internal ToggleKeys() : base(typeof(KeyCode)) { }
            public override bool IsValid(object value) { return value is KeyCode && IsBindable((KeyCode)value); }
            public override object Clamp(object value) { return IsValid(value) ? value : DefaultKey; }
            public override string ToDescriptionString() { return "# Acceptable values: BackQuote, F1 through F12"; }
        }
        private readonly ConfigEntry<KeyCode> binding;
        internal readonly SettingRow Setting;
        private readonly ModSettingsPlugin plugin;
        private GlobalSettingsHost host;
        private NativePage page;
        private bool pending;
        private int handledFrame = -1;
        internal NativeShortcut(ModSettingsPlugin owner)
        {
            plugin = owner;
            binding = owner.Config.Bind("Navigation", "ToggleKey", DefaultKey, new ConfigDescription(
                "Key to open or close MOD Settings. Change it in the page footer.", new ToggleKeys(),
                new ModSettingsAttributes { Browsable = false }));
            Setting = new SettingRow { Entry = binding, Metadata = EntryMetadata.Read(binding, null) };
            Setting.Metadata.Format = delegate(object value) { return (KeyCode)value == DefaultKey ? "` / ~" : value.ToString(); };
        }
        internal KeyCode Key { get { return binding.Value; } }
        internal bool Pressed { get { return Input.GetKeyDown(Key); } }
        internal void ConsumeCurrentFrame() { handledFrame = Time.frameCount; }
        // HUD Customizer filters this bool by reflection while its editor owns input.
        internal void Tick(bool pressed)
        {
            NativePage open = ActivePage;
            if (pressed && handledFrame != Time.frameCount && (open == null || !open.IsRecordingToggleKey))
            {
                ConsumeCurrentFrame();
                if (open != null) { pending = false; open.Hide(true, false); return; }
                pending = !pending;
            }
            try
            {
                if (host == null)
                {
                    FrontendRootMenu root = T17FrontendFlow.Instance == null ? null : T17FrontendFlow.Instance.m_Rootmenu;
                    if (!NativeHooks.Ready(root)) return;
                    NativePageTemplate.Capture(root);
                    host = new GlobalSettingsHost(root.CurrentGamepadUser);
                    page = NativePage.Create(host, plugin.Catalog, this);
                }
                if (pending) { Open(); pending = false; }
                if (ActivePage != null) { page.MaintainInput(); host.Tick(); }
            }
            catch (Exception error) { pending = false; plugin.Report("NativeShortcut", error); Dispose(); }
        }
        internal void Open()
        {
            if (page == null) { pending = true; return; }
            page.Open();
        }
        internal NativePage ActivePage { get { return page != null && page.gameObject.activeInHierarchy ? page : null; } }
        internal NativePage CachedPage { get { return page; } }
        internal void Track(T17EventSystem domain) { if (ActivePage != null) page.Track(domain); }
        internal void Track(PlayerControls player) { if (ActivePage != null) page.Track(player); }
        public void Dispose()
        {
            pending = false;
            if (page != null) { page.Hide(false, false); UnityEngine.Object.Destroy(page.gameObject); }
            page = null;
            if (host != null) host.Dispose(); host = null;
        }
    }
}
