using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OC2ModSettings
{
    // T17 owns selection. Valid changes persist immediately; invalid intermediate text stays editable.
    internal sealed class NativeTextInput : T17Button
    {
        internal string Value;
        internal bool IsEditing;
        internal bool HasPending;
        internal Func<string, bool> Changed;
        internal bool Invalid;
        private int started;
        private string draft, placeholder;
        private Action<string> commit;
        private T17Text label;
        private int caret;
        private bool selectAll;
        private string observed;
        private IMECompositionMode previousIme;
        internal static NativeTextInput Create(NativePage page, Transform parent, string name, string value, string hint, Action<string> confirmed)
        {
            RectTransform rect = NativeUi.Rect(parent, name, Vector2.zero, Vector2.one);
            Image image = NativeUi.Backer(rect, new Color(1, 1, 1, .92f));
            NativeTextInput input = rect.gameObject.AddComponent<NativeTextInput>();
            input.targetGraphic = image; input.transition = Transition.ColorTint;
            input.Value = value; input.placeholder = hint; input.commit = confirmed;
            input.label = NativeUi.Text(page.TextTemplate, rect, "Text", "", 22); input.label.color = new Color(.12f, .17f, .22f);
            input.SetEventSystem(page.Domain); input.onClick.AddListener(input.Begin);
            input.RefreshLabel(); return input;
        }
        internal void SetValue(string value) { Value = value; if (!HasPending) RefreshLabel(); }
        internal void Begin()
        {
            if (IsEditing) return;
            IsEditing = HasPending = true; started = Time.frameCount; draft = observed = Value ?? ""; caret = draft.Length; selectAll = false;
            previousIme = Input.imeCompositionMode; Input.imeCompositionMode = IMECompositionMode.On; RefreshLabel();
        }
        internal void Confirm()
        {
            if (!HasPending) return;
            if (Changed != null) { PublishChange(); if (Invalid) return; EndInput(); HasPending = false; RefreshLabel(); return; }
            string confirmed = draft; EndInput(); HasPending = false;
            if (commit != null) commit(confirmed);
            RefreshLabel();
        }
        internal void Cancel() { EndInput(); HasPending = Invalid = false; draft = null; RefreshLabel(); }
        internal void ChangeText(string value)
        { draft = value ?? ""; caret = Mathf.Min(caret, draft.Length); PublishChange(); RefreshLabel(); }
        private void PublishChange()
        {
            if (Changed == null || draft == observed) return;
            observed = draft; Invalid = !Changed(draft);
        }
        private void EndInput() { if (IsEditing) Input.imeCompositionMode = previousIme; IsEditing = false; }
        protected override void OnDisable() { EndInput(); base.OnDisable(); }
        private void Update()
        {
            if (!IsEditing || Time.frameCount <= started) return;
            if (Input.GetKeyDown(KeyCode.BackQuote)) return;
            // The native root consumes cancel on release and calls the page's ordered Cancel.
            // Cancelling here on key-down would consume the draft twice across two frames.
            if (Input.GetKeyDown(KeyCode.Escape)) return;
            bool command = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            if (command)
            {
                if (Input.GetKeyDown(KeyCode.A)) selectAll = true;
                if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.X))
                { GUIUtility.systemCopyBuffer = selectAll ? draft : ""; if (Input.GetKeyDown(KeyCode.X) && selectAll) ReplaceSelection(""); }
                if (Input.GetKeyDown(KeyCode.V)) ReplaceSelection(GUIUtility.systemCopyBuffer ?? "");
                PublishChange(); RefreshLabel(); return;
            }
            if (Input.GetKeyDown(KeyCode.LeftArrow)) { caret = Mathf.Max(0, caret - 1); selectAll = false; }
            if (Input.GetKeyDown(KeyCode.RightArrow)) { caret = Mathf.Min(draft.Length, caret + 1); selectAll = false; }
            if (Input.GetKeyDown(KeyCode.Home)) { caret = 0; selectAll = false; }
            if (Input.GetKeyDown(KeyCode.End)) { caret = draft.Length; selectAll = false; }
            if (Input.GetKeyDown(KeyCode.Delete))
            { if (selectAll) ReplaceSelection(""); else if (caret < draft.Length) draft = draft.Remove(caret, 1); }
            string chars = Input.inputString;
            foreach (char c in chars)
            {
                if (c == '\b') { if (selectAll) ReplaceSelection(""); else if (caret > 0) draft = draft.Remove(--caret, 1); }
                else if (c == '\r' || c == '\n') { Confirm(); return; }
                else if (!char.IsControl(c)) ReplaceSelection(c.ToString());
            }
            PublishChange(); RefreshLabel();
        }
        private void ReplaceSelection(string value)
        { if (selectAll) { draft = ""; caret = 0; selectAll = false; } draft = draft.Insert(caret, value); caret += value.Length; }
        public override void OnDeselect(BaseEventData data)
        { if (Changed != null) Cancel(); else { EndInput(); RefreshLabel(); } base.OnDeselect(data); }
        public override void OnSubmit(BaseEventData data)
        {
            // OC2 maps keyboard Space to native UI select. Spaces inside a draft are text.
            if (IsEditing && Input.GetKey(KeyCode.Space)) { data.Use(); return; }
            if (IsEditing) Confirm(); else base.OnSubmit(data);
        }
        public override void OnMove(AxisEventData data) { if (IsEditing) { data.Use(); return; } base.OnMove(data); }
        private void RefreshLabel()
        {
            if (label == null) return;
            string value = IsEditing ? draft.Insert(caret, "│" + Input.compositionString) : (string.IsNullOrEmpty(Value) ? placeholder : Value);
            label.color = Invalid ? new Color(.7f, .08f, .05f)
                : selectAll && IsEditing ? new Color(.05f, .35f, .7f) : new Color(.12f, .17f, .22f);
            label.m_NonLocalizedKeyboardText = ""; label.SetNonLocalizedText(value ?? "");
        }
    }
}
