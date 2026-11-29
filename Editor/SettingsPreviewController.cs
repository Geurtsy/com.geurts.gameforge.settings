// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Owns one panel's preview session and its independent visual trees. It never closes another panel's window.</summary>
    public sealed class SettingsPreviewController : IDisposable
    {
        private readonly VisualElement _inline;
        private readonly Action<string> _status;
        private SettingsPreviewSession _session;
        private IForgeSettingsPreviewView _inlineView, _windowView;
        private SettingsPreviewWindow _window;
        private IForgeSettingsMenuAuthoring _bridge;
        private string[] _selection = Array.Empty<string>();
        private ScriptableObject _appearance;
        private int _generation;
        private bool _disposed;
        public SettingsPreviewSession Session => _session;
        /// <summary>Owns the inline preview container and the callback for reporting preview status.</summary>
        public SettingsPreviewController(VisualElement inline, Action<string> status)
        {
            _inline = inline; _status = status;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose;
            EditorApplication.playModeStateChanged += PlayChanged;
        }
        /// <summary>Rebuilds the current owned presentation from inspected state without applying pending settings.</summary>
        /// <param name="definitions">Caller-supplied IEnumerable&lt;ForgeSettingDescriptor&gt; input selecting the definitions for this operation.</param>
        /// <param name="rules">Caller-supplied IEnumerable&lt;ISettingsRule&gt; input selecting the rules for this operation.</param>
        /// <param name="selection">Caller-supplied IEnumerable&lt;string&gt; input selecting the selection for this operation.</param>
        /// <param name="appearance">Caller-supplied ScriptableObject input selecting the appearance for this operation.</param>
        public async void Refresh(IEnumerable<ForgeSettingDescriptor> definitions, IEnumerable<ISettingsRule> rules, IEnumerable<string> selection, ScriptableObject appearance)
        {
            if (_disposed) return; int generation = ++_generation;
            var eligibility = ForgeSettingsAuthoring.MenuEligibility(out var bridge);
            if (eligibility != null) { Suspend(eligibility.ToString()); return; }
            bool reset = _session != null; ReleaseSession(); _selection = selection.ToArray(); _appearance = appearance; _bridge = bridge;
            try
            {
                var session = await SettingsPreviewSession.CreateAsync(definitions, rules);
                if (_disposed || generation != _generation) { session.Dispose(); return; }
                _session = session; _inlineView = _bridge.CreatePreview(_session, _selection, _appearance); _inline.Add(_inlineView.Root);
                if (_window != null) AttachWindow(_window);
                _status((reset ? "Preview reset after its configuration changed. " : "") + _session.Notice);
            }
            catch (Exception error) { if (generation == _generation) { ReleaseSession(); _status("Preview unavailable: " + error.Message); } }
        }
        /// <summary>Opens the supported standalone Settings presentation for the selected existing tool view.</summary>
        public void PopOut()
        {
            if (_disposed || _session == null) { _status("Refresh Preview before opening its window."); return; }
            if (_window != null) { _window.Focus(); return; }
            _window = ScriptableObject.CreateInstance<SettingsPreviewWindow>(); _window.Owner = this; _window.titleContent = new GUIContent("Auto Settings Menu Preview"); _window.minSize = new Vector2(320, 300); _window.Show();
        }
        /// <summary>Attaches the owned preview session to the specified pop-out window.</summary>
        internal void AttachWindow(SettingsPreviewWindow window)
        {
            _windowView?.Dispose(); _windowView = null; window.PreviewRoot.Clear();
            if (_disposed || _session == null) { window.PreviewRoot.Add(new Label("Preview is unavailable. Refresh it from its owning Settings Panel.")); return; }
            _windowView = _bridge.CreatePreview(_session, _selection, _appearance); window.PreviewRoot.Add(_windowView.Root);
        }
        /// <summary>Clears the tracked pop-out reference when that specific window closes.</summary>
        internal void WindowClosed(SettingsPreviewWindow window)
        { if (_window != window) return; _windowView?.Dispose(); _windowView = null; _window = null; }
        /// <summary>Suspends this view's owned preview activity while preserving its selected authoring state.</summary>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        public void Suspend(string reason)
        { ++_generation; ReleaseSession(); _status(reason); if (_window != null) { _window.PreviewRoot.Clear(); _window.PreviewRoot.Add(new Label(reason)); } }
        /// <summary>Releases preview session effects when Unity changes its Play Mode state.</summary>
        private void PlayChanged(PlayModeStateChange change)
        { if (change == PlayModeStateChange.ExitingEditMode || change == PlayModeStateChange.EnteredPlayMode) Suspend("Preview is paused during Play Mode. Refresh it after returning to Edit Mode."); }
        /// <summary>Disposes the current preview session and clears its owned presentation and window linkage.</summary>
        private void ReleaseSession()
        { _inlineView?.Dispose(); _inlineView = null; _windowView?.Dispose(); _windowView = null; _session?.Dispose(); _session = null; _inline.Clear(); }
        /// <summary>Releases this owner&apos;s subscriptions, views and disposable resources; repeated cleanup retains unrelated state.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true; ++_generation;
            AssemblyReloadEvents.beforeAssemblyReload -= Dispose; EditorApplication.playModeStateChanged -= PlayChanged;
            ReleaseSession(); if (_window != null) { var window = _window; _window = null; window.Owner = null; window.Close(); }
        }
    }
    /// <summary>A resizable preview window with its own tree and width, sharing values with exactly one owning panel.</summary>
    public sealed class SettingsPreviewWindow : EditorWindow
    {
        internal SettingsPreviewController Owner;
        private VisualElement _previewRoot;
        internal VisualElement PreviewRoot => _previewRoot ??= new VisualElement();
        /// <summary>Constructs this owner&apos;s Editor controls and binds their supported explicit actions and current status.</summary>
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            var width = new DropdownField("Preview width", new List<string> { "Normal · 720", "Narrow · 360" }, 0);
            width.RegisterValueChangedCallback(change => PreviewRoot.style.width = change.newValue.StartsWith("Narrow", StringComparison.Ordinal) ? 360 : 720);
            rootVisualElement.Add(width); var scroll = new ScrollView(); scroll.style.flexGrow = 1; rootVisualElement.Add(scroll);
            PreviewRoot.style.width = 720; PreviewRoot.style.maxWidth = Length.Percent(100); PreviewRoot.style.minHeight = 460; scroll.Add(PreviewRoot); Owner?.AttachWindow(this);
        }
        /// <summary>Notifies the owning controller when its preview window is disabled.</summary>
        private void OnDisable() { Owner?.WindowClosed(this); Owner = null; }
    }
}
