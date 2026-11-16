using System;
using UnityEngine;

namespace OC2ModSettings
{
    // Owned only by the BepInEx-selected service, independent of the current scene's menus.
    internal sealed class NativeShortcut : IDisposable
    {
        private readonly ModSettingsPlugin plugin;
        private readonly NativeEntry entry;
        private RootMenu gameRoot;
        private NativePage gamePage;
        private bool pending;
        private int handledFrame = -1;
        internal NativeShortcut(ModSettingsPlugin owner, NativeEntry entrance) { plugin = owner; entry = entrance; }
        internal void Tick(bool pressed)
        {
            NativePage open = ActivePage;
            if (pressed && handledFrame != Time.frameCount)
            {
                handledFrame = Time.frameCount;
                if (open != null) { pending = false; open.Hide(true, false); return; }
                pending = !pending;
            }
            if (open != null && LoadingScreenFlow.IsLoading) { open.Hide(false, false); return; }
            if (!pending || LoadingScreenFlow.IsLoading || T17EventSystemsManager.Instance == null) return;
            RootMenu owner = CurrentRoot();
            if (owner == null || !owner.isActiveAndEnabled || owner.CurrentGamepadUser == null
                || NativePageTemplate.Source == null) return;
            T17EventSystem domain = T17EventSystemsManager.Instance.GetEventSystemForGamepadUser(owner.CurrentGamepadUser);
            if (domain == null) return;
            // In kitchens the event-system object sleeps until a menu opens, so its Update
            // cannot prune a transition's already-released token. Retain every live owner.
            domain.SuppressionController.UpdateSuppressors();
            if (domain.IsDisabled() || T17DialogBoxManager.HasAnyOpenDialogs()) return;
            try
            {
                FrontendRootMenu frontend = owner as FrontendRootMenu;
                if (frontend != null) entry.OpenShortcut(frontend);
                else
                {
                    if (gameRoot != owner) { DisposeGamePage(); gameRoot = owner; }
                    if (gamePage == null) gamePage = NativePage.Create(owner, plugin.Catalog);
                    gamePage.Open(owner, domain.currentSelectedGameObject);
                }
                pending = false;
            }
            catch (Exception error) { pending = false; DisposeGamePage(); plugin.Report("NativeShortcut.Open", error); }
        }
        internal NativePage ActivePage
        {
            get
            {
                if (gamePage != null && gamePage.gameObject.activeInHierarchy) return gamePage;
                return entry.ActivePage;
            }
        }
        internal NativePage LobbyPage { get { return gameRoot is ThemeSelectRootMenu ? ActivePage : null; } }
        private static RootMenu CurrentRoot()
        {
            if (LobbyFlowController.Instance != null && LobbyFlowController.Instance.m_themeSelectMenu != null)
                return LobbyFlowController.Instance.m_themeSelectMenu;
            if (T17InGameFlow.Instance != null && T17InGameFlow.Instance.m_Rootmenu != null)
                return T17InGameFlow.Instance.m_Rootmenu;
            return T17FrontendFlow.Instance == null ? null : T17FrontendFlow.Instance.m_Rootmenu;
        }
        private void DisposeGamePage()
        {
            if (gamePage != null) { gamePage.Hide(false, false); UnityEngine.Object.Destroy(gamePage.gameObject); }
            gamePage = null; gameRoot = null;
        }
        public void Dispose() { pending = false; DisposeGamePage(); }
    }
}
