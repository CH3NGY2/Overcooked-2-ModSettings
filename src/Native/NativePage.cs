using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace OC2ModSettings
{
    internal sealed partial class NativePage : FrontendMenuBehaviour
    {
        internal ConfigCatalog Catalog;
        internal T17Button ButtonTemplate;
        internal T17Text TextTemplate, BodyTextTemplate;
        internal T17Scrollbar ScrollbarTemplate;
        internal ScrollColumn Left, Right;
        internal NativeOverlay Overlay;
        internal NativeShortcut Shortcut { get; private set; }
        internal NativePalette Palette { get; private set; }
        internal T17EventSystem Domain { get { return CachedEventSystem; } }
        private List<ModConfig> mods = new List<ModConfig>();
        private readonly List<T17Button> tabs = new List<T17Button>();
        private readonly List<EditorRow> editors = new List<EditorRow>();
        private readonly List<Selectable> rightControls = new List<Selectable>();
        private ModConfig active;
        private T17Text help;
        private NativeTextInput search;
        private T17Button clearSearch, close, settingsButton;
        private SettingsActionMenu settingsMenu;
        private OverlayDismiss outsideDismiss;
        private SupportedLanguages language;
        private string query = string.Empty;
        private bool onRight, rebuilding, closing;
        private float nextRefresh;
        private int revision;
        private GlobalSettingsHost host;
        private GamepadUser cachedUser;
        private ILogicalButton cancelButton;
        private bool inputDirty, warnedDisabledDomain;
        private bool ownedState;
        private int cancelHandledFrame = -2;

        internal static NativePage Create(GlobalSettingsHost host, ConfigCatalog catalog, NativeShortcut shortcut)
        {
            Transform source = NativePageTemplate.Source;
            if (source == null) throw new MissingMemberException("Native GameOptions frame unavailable.");
            T17Button sourceButton = source.Find(NativePageTemplate.ButtonPath).GetComponent<T17Button>();
            T17Text sourceText = source.Find("SettingsBody/HeaderBacker/Header").GetComponent<T17Text>();
            GameObject go = UnityEngine.Object.Instantiate(source.gameObject, host.Root.transform, false);
            try
            {
                go.name = "ModSettingsPage"; go.SetActive(false);
                RectTransform frame = (RectTransform)go.transform;
                frame.anchorMin = frame.anchorMax = new Vector2(.5f, .5f);
                frame.sizeDelta = new Vector2(1920, 1080); frame.anchoredPosition = Vector2.zero;
                frame.localScale = Vector3.one; frame.localRotation = Quaternion.identity;
                NativeUi.Strip(go);
                // Strip removed FrontendOptionsMenu before activation, including all native save/reset listeners.
                NativePage page = go.AddComponent<NativePage>();
                page.host = host; page.m_CachedEventSystem = host.Domain; page.cachedUser = host.Domain.AssignedGamepadUser;
                page.Catalog = catalog; page.ButtonTemplate = sourceButton; page.TextTemplate = sourceText; page.Shortcut = shortcut;
                page.BodyTextTemplate = sourceButton.GetComponentInChildren<T17Text>(true) ?? sourceText;
                page.Palette = NativePageTemplate.Palette;
                page.RefreshInputBindings();
                page.pinned = ModSettingsPlugin.Instance.Pins;
                page.ScrollbarTemplate = source.Find("SettingsBody/ContentPC/T17Scrollbar").GetComponent<T17Scrollbar>();
                Transform body = go.transform.Find("SettingsBody");
                foreach (string path in new string[] { "ContentPC", "ContentConsole", "Cancel", "Confirm", "SafeAreaAdjuster" })
                { Transform child = body.Find(path); if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject); }
                Canvas.ForceUpdateCanvases();
                ResizeFrame(body as RectTransform);
                page.BuildBanner(body);
                page.Build(body);
                page.outsideDismiss = host.Root.AddComponent<OverlayDismiss>();
                NavigateOnUICancel cancel = go.AddComponent<NavigateOnUICancel>();
                cancel.m_DoThisOnUICancel = new UnityEvent(); cancel.m_DoThisOnUICancel.AddListener(page.Cancel);
                page.m_bSelectTopElementOnShow = false;
                page.MenuName = Texts.Title;
                page.DoSingleTimeInitialize();
                PlayerInputLookup.OnRegenerateControls += page.MarkInputDirty;
                return page;
            }
            catch
            {
                UnityEngine.Object.Destroy(go);
                throw;
            }
        }
        private void Build(Transform body)
        {
            RectTransform area = NativeUi.Rect(body, "ModSettingsContent", new Vector2(ContentLeftAnchor, .18f), new Vector2(.97f, HeaderControlAnchor));
            // Share the top controls' anchor; keep only a small gap below their lower edge.
            area.offsetMax = new Vector2(0, -HeaderControlHeight * .5f - ContentTopGap);
            Vector2 leftMax = new Vector2(.28f, 1);
            Left = new ScrollColumn(area, "Mods", Vector2.zero, leftMax);
            BuildGroupNavigation(area, leftMax);
            Right = new ScrollColumn(area, "Settings", new Vector2(.30f, 0), Vector2.one);
            Left.AddScrollbar(ScrollbarTemplate, Palette.Normal); Right.AddScrollbar(ScrollbarTemplate, Palette.Normal);
            Right.Scroll.onValueChanged.AddListener(UpdateScrolledGroup);
            search = NativeTextInput.Create(this, body, "Search", query, Texts.Search);
            search.Changed = delegate(string value)
            { Remember(); query = value; BuildSettings(false, true); return true; };
            const float closeStart = .885f, gap = 8, buttonWidth = HeaderControlHeight;
            PlaceHeaderControl((RectTransform)search.transform, .61f, closeStart, 0, -2 * buttonWidth - 3 * gap);
            clearSearch = NativeUi.CloneButton(ButtonTemplate, body, "ClearSearch", "", ClearSearch, this);
            PlaceHeaderControl((RectTransform)clearSearch.transform, closeStart, closeStart, -2 * buttonWidth - 2 * gap, -buttonWidth - 2 * gap);
            clearSearch.SetEventSystem(Domain);
            AddHeaderIcon(clearSearch, "ClearIcon", NativeIcons.Clear);
            settingsButton = NativeUi.CloneButton(ButtonTemplate, body, "SettingsActions", "", OpenSettingsMenu, this);
            PlaceHeaderControl((RectTransform)settingsButton.transform, closeStart, closeStart, -buttonWidth - gap, -gap);
            AddHeaderIcon(settingsButton, "Gear", NativeIcons.Gear);
            settingsButton.SetEventSystem(Domain);
            // Leave the native frame's lower-left notch clear for the Description footer.
            help = NativeUi.Text(BodyTextTemplate, NativeUi.Rect(body, "Explanation", new Vector2(.21f, .105f), new Vector2(.965f, .165f)), "Help", "", 18);
            close = NativeUi.CloneButton(ButtonTemplate, body, "CloseModSettings", Texts.Close, delegate { Hide(true, false); }, this);
            PlaceHeaderControl((RectTransform)close.transform, closeStart, .97f, 0, 0);
            close.SetEventSystem(Domain);
            Overlay = new NativeOverlay(this, body);
            BuildShortcut(body);
        }
        private static void AddHeaderIcon(T17Button button, string name, Sprite sprite)
        {
            Vector2 center = new Vector2(.5f, .5f);
            RectTransform rect = NativeUi.Rect(button.transform, name, center, center);
            rect.sizeDelta = new Vector2(26, 26); rect.anchoredPosition = Vector2.zero;
            Image image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
        }
        private void ClearSearch()
        {
            if (!ownedState || rebuilding) return;
            search.Select(); search.Begin(); search.ChangeText(string.Empty);
        }
        internal void Open()
        {
            if (ownedState) return;
            closing = false;
            ownedState = true;
            m_CurrentGamepadUser = cachedUser;
            try
            {
                Shortcut.SetInputOwner(true);
                RefreshInputBindings();
                outsideDismiss.Initialize(transform.Find("SettingsBody") as RectTransform, Domain,
                    delegate { Hide(true, false); }, delegate { return !Overlay.IsOpen; }, ContainsPanel);
                AcquireGameplayInput(); host.Show(); gameObject.SetActive(true);
                Left.Bar.SetEventSystem(Domain); Right.Bar.SetEventSystem(Domain); groupList.Bar.SetEventSystem(Domain);
                foreach (T17Button button in GetComponentsInChildren<T17Button>(true)) button.SetEventSystem(Domain);
                RefreshContent(); KeyboardFeedback();
            }
            catch { ReleaseOwnedState(); gameObject.SetActive(false); host.Hide(); m_CurrentGamepadUser = null; throw; }
        }
        internal void Cancel()
        {
            if (Time.frameCount <= cancelHandledFrame + 1) return;
            cancelHandledFrame = Time.frameCount;
            if (Overlay.IsOpen) { Overlay.Close(); return; }
            if (settingsMenu != null) { settingsMenu.Close(); return; }
            if (pinMenu != null) { pinMenu.Close(); return; }
            if (EndShortcutCapture()) return;
            if (search != null && search.HasPending) { search.Cancel(); return; }
            foreach (EditorRow editor in editors) if (editor.CancelPending()) return;
            if (GroupsOpen) { BackToMods(); return; }
            if (onRight) { FocusTab(); return; }
            Hide(true, false);
        }
        internal void CaptureCancelled() { cancelHandledFrame = Time.frameCount; Overlay.Close(); }
        public override bool Hide(bool restoreInvokerState, bool isTabSwitch)
        {
            if (closing || !gameObject.activeSelf) return false;
            closing = true;
            Remember(); CancelEdits(false);
            ReleaseOwnedState();
            Domain.ForceDeselectSelectionObject();
            gameObject.SetActive(false); host.Hide(); m_CurrentGamepadUser = null;
            closing = false; return true;
        }
        protected override void OnDestroy()
        {
            PlayerInputLookup.OnRegenerateControls -= MarkInputDirty;
            ReleaseOwnedState(); DisposeEditors();
            if (host != null) host.Hide();
            base.OnDestroy();
        }
        private void OnDisable()
        {
            if (!ownedState || closing) return;
            closing = true; Remember(); ReleaseOwnedState();
            if (Domain != null) Domain.ForceDeselectSelectionObject();
            m_CurrentGamepadUser = null; host.Hide(); closing = false;
        }
        private void ReleaseOwnedState()
        {
            if (!ownedState) return; ownedState = false;
            Shortcut.SetInputOwner(false);
            warnedDisabledDomain = false;
            StopContentBuild();
            if (pinMenu != null) pinMenu.Close();
            if (settingsMenu != null) settingsMenu.Close();
            hoveredRow = null; hoveredControl = null; hoveredWarning = null;
            pointerDescription = null; HideDescription();
            ClearFeedbackError();
            if (litRow != null) litRow.Paint(false);
            if (litControl != null) litControl.Paint(false);
            litRow = null; litControl = null;
            CancelEdits(false);
            ReleaseGameplayInput();
        }
        protected override void Update()
        {
            base.Update();
            UpdateListFade();
            if (inputDirty) RefreshInputBindings();
            bool keyboardCancel = Input.GetKeyUp(KeyCode.Escape);
            bool mappedCancel = cancelButton != null && cancelButton.JustReleased();
            if (ownedState)
            {
                bool disabled = Domain.IsDisabled();
                bool blocked = disabled && !IsRecordingToggleKey && !Overlay.IsCapturingKey
                    && (inlineKeyCapture == null || !inlineKeyCapture.isActiveAndEnabled);
                if (blocked && !warnedDisabledDomain)
                    ModSettingsPlugin.Instance.WarnInput("Settings is open but its input domain is disabled (frame " + Time.frameCount + ").");
                warnedDisabledDomain = blocked;
                if (keyboardCancel || mappedCancel)
                {
                    if (!disabled) Cancel();
                    else if (blocked) ModSettingsPlugin.Instance.WarnInput("Cancel ignored while settings input domain is disabled: "
                        + (keyboardCancel ? "Esc" : "UICancel") + " (frame " + Time.frameCount + ").");
                }
            }
            if (ownedState && !Overlay.IsOpen && pinMenu == null && settingsMenu == null && (Input.GetKeyDown(KeyCode.Menu)
                || (Input.GetKeyDown(KeyCode.F10) && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))))
            {
                GameObject selected = Domain == null ? null : Domain.currentSelectedGameObject;
                ModPin row = selected == null ? null : selected.GetComponent<ModPin>();
                if (row != null && row.CanToggle)
                {
                    RectTransform rect = row.Owner.transform as RectTransform;
                    Canvas canvas = row.GetComponentInParent<Canvas>();
                    GraphicRaycaster raycaster = canvas == null ? null : canvas.GetComponent<GraphicRaycaster>();
                    Camera camera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null
                        : raycaster == null ? canvas.worldCamera : raycaster.eventCamera;
                    OpenPinMenu(row, RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)));
                }
            }
            if (!gameObject.activeInHierarchy || rebuilding || Time.realtimeSinceStartup < nextRefresh) return;
            nextRefresh = Time.realtimeSinceStartup + .2f;
            RefreshShortcutKey();
            foreach (EditorRow editor in editors) editor.RefreshActions();
            bool languageChanged = RefreshLanguage();
            if (pinRevision != pinned.Revision) ReorderPinnedTabs();
            bool shortcutsChanged = false;
            if (Catalog.ConsumeDirty())
            {
                // Value notifications refresh in place; explicit Refresh or structural changes rebuild below.
                List<ModConfig> snapshot = Catalog.Snapshot();
                snapshot.Sort(CompareMods);
                if (revision != Catalog.Revision || !SameShape(mods, snapshot)) Reload(snapshot);
                else
                {
                    shortcutsChanged = shortcutRevision != Catalog.ShortcutRevision;
                    if (shortcutsChanged) RefreshShortcutConflicts(snapshot);
                    foreach (EditorRow editor in editors) editor.Refresh();
                }
            }
            if (!rebuilding && (RefreshDisplayText() || shortcutsChanged || languageChanged) && feedbackError == null) RefreshFeedback();
            Overlay.RefreshChoices();
        }
        private bool RefreshLanguage()
        {
            SupportedLanguages current = Localization.GetLanguage();
            Catalog.Translations.SetLanguage(current);
            if (language == current) return false;
            language = current;
            MenuName = Texts.Title;
            NativeUi.Label(bannerTitle.transform, Texts.PanelTitle);
            search.SetPlaceholder(Texts.Search); NativeUi.Label(close.transform, Texts.Close);
            NativeUi.Label(backToMods.transform, Texts.BackToMods);
            Transform chooseMod = Right.Content.Find("ChooseMod"); if (chooseMod != null) NativeUi.Label(chooseMod, Texts.ChooseMod);
            RefreshShortcutKey();
            Transform empty = Right.Content.Find("Empty"); if (empty != null) NativeUi.Label(empty, Texts.Empty);
            foreach (EditorRow editor in editors) editor.RefreshLanguage();
            foreach (NativeTextInput input in GetComponentsInChildren<NativeTextInput>(true))
                if (input.Invalid) InputValidationChanged(input);
            Overlay.RefreshLanguage();
            if (pinMenu != null) pinMenu.RefreshLanguage();
            if (settingsMenu != null) settingsMenu.RefreshLanguage();
            return true;
        }
        private void MarkInputDirty() { inputDirty = true; }
        private void RefreshInputBindings()
        {
            Domain.ResetInputModule();
            cancelButton = PlayerInputLookup.GetUIButton(PlayerInputLookup.LogicalButtonID.UICancel);
            inputDirty = false;
        }
        private static bool SameShape(List<ModConfig> a, List<ModConfig> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i].Guid != b[i].Guid || a[i].Name != b[i].Name || a[i].Description != b[i].Description || a[i].Version != b[i].Version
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
            if (active == null || !string.IsNullOrEmpty(query)) return;
            ModMemory memory = PageMemory.For(active.Guid); memory.Scroll = Right.Content.anchoredPosition.y;
            foreach (EditorRow editor in editors)
                if (editor.Owns(Domain == null ? null : Domain.currentSelectedGameObject))
                {
                    memory.Focus = editor.Row.Identity;
                    memory.Control = Domain.currentSelectedGameObject.name;
                }
        }
        private void CancelEdits(bool preserveSearch)
        {
            EndShortcutCapture();
            if (Overlay != null) Overlay.Close();
            if (search != null && !preserveSearch) search.Cancel();
            foreach (EditorRow editor in editors) editor.CancelPending();
        }
        private void DisposeEditors() { foreach (EditorRow editor in editors) editor.Dispose(); editors.Clear(); }
    }
}
