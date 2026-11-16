using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed partial class NativePage : FrontendMenuBehaviour
    {
        internal ConfigCatalog Catalog;
        internal T17Button ButtonTemplate;
        internal T17Text TextTemplate;
        internal T17Scrollbar ScrollbarTemplate;
        internal ScrollColumn Left, Right;
        internal NativeOverlay Overlay;
        internal T17EventSystem Domain { get { return CachedEventSystem; } }
        private List<ModConfig> mods = new List<ModConfig>();
        private readonly List<T17Button> tabs = new List<T17Button>();
        private readonly List<EditorRow> editors = new List<EditorRow>();
        private readonly List<Selectable> rightControls = new List<Selectable>();
        private ModConfig active;
        private T17Text help;
        private NativeTextInput search;
        private SupportedLanguages language;
        private string query = string.Empty;
        private bool onRight, rebuilding, closing;
        private float nextRefresh;
        private int revision;
        private Suppressor engagement;
        private RootMenu root;
        private GameObject ownedCanvas;
        private GameObject invoker;
        private CanvasGroup background;
        private bool backgroundInteractable, backgroundRaycasts;
        private bool ownedState, previousBlockKitchen;
        private int cancelHandledFrame = -2;

        internal static NativePage Create(RootMenu owner, ConfigCatalog catalog)
        {
            Transform source = NativePageTemplate.Source;
            if (source == null) throw new MissingMemberException("Native GameOptions frame unavailable.");
            T17Button sourceButton = source.Find("SettingsBody/ContentPC/Viewport/Content/ScreenAdjuster").GetComponent<T17Button>();
            T17Text sourceText = source.Find("SettingsBody/HeaderBacker/Header").GetComponent<T17Text>();
            Transform host = NativePageTemplate.Host(owner);
            GameObject go = UnityEngine.Object.Instantiate(source.gameObject, host, false);
            try
            {
                go.name = "ModSettingsPage"; go.SetActive(false);
                NativeUi.Strip(go);
                // Strip removed FrontendOptionsMenu before activation, including all native save/reset listeners.
                NativePage page = go.AddComponent<NativePage>();
                if (host.parent == null && host.name == "ModSettingsCanvas") page.ownedCanvas = host.gameObject;
                page.root = owner; page.Catalog = catalog; page.ButtonTemplate = sourceButton; page.TextTemplate = sourceText;
                page.pinned = ModSettingsPlugin.Instance.Pins;
                page.ScrollbarTemplate = source.Find("SettingsBody/ContentPC/T17Scrollbar").GetComponent<T17Scrollbar>();
                Transform body = go.transform.Find("SettingsBody");
                foreach (string path in new string[] { "ContentPC", "ContentConsole", "Cancel", "Confirm", "SafeAreaAdjuster" })
                { Transform child = body.Find(path); if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject); }
                // Decorations remain native; text outside the new body must not show the game's build number.
                foreach (T17Text text in go.GetComponentsInChildren<T17Text>(true))
                    if (text != body.Find("HeaderBacker/Header").GetComponent<T17Text>()) text.gameObject.SetActive(false);
                NativeUi.Label(body.Find("HeaderBacker/Header"), Texts.Title);
                RectTransform title = body.Find("HeaderBacker/Header") as RectTransform;
                title.anchoredPosition = new Vector2(0, title.anchoredPosition.y);
                Canvas.ForceUpdateCanvases();
                ResizeFrame(body as RectTransform);
                page.Build(body);
                NavigateOnUICancel cancel = go.AddComponent<NavigateOnUICancel>();
                cancel.m_DoThisOnUICancel = new UnityEvent(); cancel.m_DoThisOnUICancel.AddListener(page.Cancel);
                if (owner is FrontendRootMenu || owner is InGameRootMenu)
                {
                    page.OnShow = (BaseMenuBehaviourEvent)Delegate.CreateDelegate(typeof(BaseMenuBehaviourEvent), owner,
                        AccessTools.Method(owner.GetType(), "OnMenuShow"));
                    page.OnHide = (BaseMenuBehaviourEvent)Delegate.CreateDelegate(typeof(BaseMenuBehaviourEvent), owner,
                        AccessTools.Method(owner.GetType(), "OnMenuHide"));
                }
                page.m_bSelectTopElementOnShow = false;
                page.MenuName = Texts.Title;
                page.DoSingleTimeInitialize();
                return page;
            }
            catch
            {
                UnityEngine.Object.Destroy(go);
                if (host.parent == null && host.name == "ModSettingsCanvas") UnityEngine.Object.Destroy(host.gameObject);
                throw;
            }
        }
        private void Build(Transform body)
        {
            RectTransform area = NativeUi.Rect(body, "ModSettingsContent", new Vector2(.035f, .18f), new Vector2(.97f, .825f));
            Left = new ScrollColumn(area, "Mods", Vector2.zero, new Vector2(.28f, 1));
            Right = new ScrollColumn(area, "Settings", new Vector2(.30f, 0), Vector2.one);
            Left.AddScrollbar(ScrollbarTemplate); Right.AddScrollbar(ScrollbarTemplate);
            search = NativeTextInput.Create(this, body, "Search", query, Texts.Search,
                delegate(string value) { Remember(); query = value; BuildSettings(true); });
            RectTransform searchRect = search.GetComponent<RectTransform>();
            searchRect.anchorMin = new Vector2(.61f, .89f); searchRect.anchorMax = new Vector2(.97f, .89f);
            searchRect.sizeDelta = new Vector2(0, 46); searchRect.anchoredPosition = Vector2.zero;
            // Leave the native frame's lower-left notch clear; use the footer before Close.
            help = NativeUi.Text(TextTemplate, NativeUi.Rect(body, "Explanation", new Vector2(.21f, .105f), new Vector2(.73f, .165f)), "Help", "", 18);
            T17Button close = NativeUi.CloneButton(ButtonTemplate, body, "CloseModSettings", Texts.Close, delegate { Hide(true, false); }, this);
            RectTransform rect = close.GetComponent<RectTransform>(); rect.anchorMin = new Vector2(.75f, .105f); rect.anchorMax = new Vector2(.965f, .16f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Overlay = new NativeOverlay(this, body);
        }
        internal void Open(RootMenu owner, GameObject source)
        {
            if (gameObject.activeSelf) return;
            root = owner; invoker = source; closing = false;
            ownedState = true;
            Transform world = owner.transform.Find("WorldSpaceCanvas");
            if (world != null)
            {
                background = world.GetComponent<CanvasGroup>();
                if (background == null) background = world.gameObject.AddComponent<CanvasGroup>();
                backgroundInteractable = background.interactable; backgroundRaycasts = background.blocksRaycasts;
                background.interactable = false; background.blocksRaycasts = false;
            }
            GamepadEngagementManager manager = GameUtils.RequestManager<GamepadEngagementManager>();
            if (manager != null) engagement = manager.Suppressor.AddSuppressor(this);
            if (T17FrontendFlow.Instance != null)
            { previousBlockKitchen = T17FrontendFlow.Instance.BlockFocusKitchen; T17FrontendFlow.Instance.BlockFocusKitchen = true; }
            InviteMonitor.InviteAccepted += Invited;
            Show(owner.CurrentGamepadUser, owner, null, false);
            AcquireGameplayInput();
            Left.Bar.SetEventSystem(Domain); Right.Bar.SetEventSystem(Domain);
            foreach (T17Button button in GetComponentsInChildren<T17Button>(true)) button.SetEventSystem(Domain);
            RefreshContent();
            KeyboardFeedback();
        }
        private void Invited() { Hide(false, false); }
        internal void Cancel()
        {
            if (Time.frameCount <= cancelHandledFrame + 1) return;
            if (Overlay.IsOpen) { Overlay.Close(); return; }
            if (search != null && search.HasPending) { search.Cancel(); return; }
            foreach (EditorRow editor in editors) if (editor.CancelPending()) return;
            if (onRight) { FocusTab(); return; }
            Hide(true, false);
        }
        internal void CaptureCancelled() { cancelHandledFrame = Time.frameCount; Overlay.Close(); }
        public override bool Hide(bool restoreInvokerState, bool isTabSwitch)
        {
            if (closing || !gameObject.activeSelf) return false;
            closing = true;
            Remember(); CancelEdits();
            ReleaseOwnedState();
            T17EventSystem domain = Domain;
            bool hidden = base.Hide(restoreInvokerState, isTabSwitch);
            if (restoreInvokerState && domain != null && invoker != null) domain.SetSelectedGameObject(invoker);
            closing = false; return hidden;
        }
        protected override void OnDestroy()
        {
            ReleaseOwnedState(); DisposeEditors();
            if (ownedCanvas != null) UnityEngine.Object.Destroy(ownedCanvas);
            base.OnDestroy();
        }
        private void OnDisable()
        {
            if (!ownedState || closing) return;
            // Native Hide only detaches from the stack for activeSelf or an explicit tab switch.
            closing = true; Remember(); ReleaseOwnedState();
            base.Hide(false, true); closing = false;
        }
        private void ReleaseOwnedState()
        {
            if (!ownedState) return; ownedState = false;
            StopContentBuild();
            hoveredPin = null;
            hoveredRow = null; hoveredControl = null;
            if (litRow != null) litRow.Paint(false);
            if (litControl != null) litControl.Paint(false);
            litRow = null; litControl = null;
            CancelEdits(); InviteMonitor.InviteAccepted -= Invited; RestoreBackground();
            ReleaseGameplayInput();
            if (engagement != null) { engagement.Release(); engagement = null; }
            if (T17FrontendFlow.Instance != null) T17FrontendFlow.Instance.BlockFocusKitchen = previousBlockKitchen;
        }
        private void RestoreBackground()
        { if (background != null) { background.interactable = backgroundInteractable; background.blocksRaycasts = backgroundRaycasts; background = null; } }
        protected override void Update()
        {
            base.Update();
            if (!gameObject.activeInHierarchy || rebuilding || Time.realtimeSinceStartup < nextRefresh) return;
            nextRefresh = Time.realtimeSinceStartup + .2f;
            foreach (EditorRow editor in editors) editor.RefreshActions();
            if (language != Localization.GetLanguage())
            { language = Localization.GetLanguage(); foreach (EditorRow editor in editors) editor.Refresh(); }
            if (pinRevision != pinned.Revision) ReorderPinnedTabs();
            if (Catalog.ConsumeDirty())
            {
                // Value notifications refresh in place; explicit Refresh or structural changes rebuild below.
                List<ModConfig> snapshot = Catalog.Snapshot();
                snapshot.Sort(CompareMods);
                if (revision != Catalog.Revision || !SameShape(mods, snapshot)) Reload(snapshot);
                else foreach (EditorRow editor in editors) editor.Refresh();
            }
        }
        private static bool SameShape(List<ModConfig> a, List<ModConfig> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i].Guid != b[i].Guid || a[i].Name != b[i].Name || a[i].Description != b[i].Description
                    || a[i].Rows.Count != b[i].Rows.Count) return false;
                for (int j = 0; j < a[i].Rows.Count; j++)
                {
                    SettingRow x = a[i].Rows[j], y = b[i].Rows[j];
                    if (!ReferenceEquals(x.Entry, y.Entry) || !ReferenceEquals(x.Action, y.Action)
                        || !x.Metadata.SameAs(y.Metadata) || x.Actions.Count != y.Actions.Count) return false;
                    for (int k = 0; k < x.Actions.Count; k++) if (!ReferenceEquals(x.Actions[k], y.Actions[k])) return false;
                }
            }
            return true;
        }
        private void Remember()
        {
            if (active == null) return;
            ModMemory memory = PageMemory.For(active.Guid); memory.Scroll = Right.Content.anchoredPosition.y;
            foreach (EditorRow editor in editors)
                if (editor.Owns(Domain == null ? null : Domain.currentSelectedGameObject))
                {
                    memory.Focus = editor.Row.Identity;
                    memory.Control = Domain.currentSelectedGameObject.name;
                }
        }
        private void CancelEdits()
        {
            if (Overlay != null) Overlay.Close();
            if (search != null) search.Cancel();
            foreach (EditorRow editor in editors) editor.CancelPending();
        }
        private void DisposeEditors() { foreach (EditorRow editor in editors) editor.Dispose(); editors.Clear(); }
    }
}
