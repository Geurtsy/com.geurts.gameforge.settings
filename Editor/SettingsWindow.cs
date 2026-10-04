// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Owns an independent panel, shown standalone or through God's embedded window adapter.</summary>
    public sealed class SettingsWindow : EditorWindow
    {
        private SettingsPanelView _panel;
        private bool _lifetimeEnded;
        public SettingsPanelView Panel => _panel;
        [MenuItem("Tools/Geurts Game Forge/Settings System"), BrickEditorMenu(SettingsBrick.PackageId)]
        public static void Open() => ForgeEditorTheme.OpenWindow<SettingsWindow>(new Vector2(480, 380), "Settings System");
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            if (_lifetimeEnded) return;
            _panel ??= new SettingsPanelView(); rootVisualElement.Add(_panel.Root);
        }
        private void OnEnable() { _lifetimeEnded = false; AssemblyReloadEvents.beforeAssemblyReload += EndLifetime; EditorApplication.quitting += EndLifetime; }
        private void EndLifetime() { _lifetimeEnded = true; _panel?.Dispose(); _panel = null; }
        private void OnDisable() { AssemblyReloadEvents.beforeAssemblyReload -= EndLifetime; EditorApplication.quitting -= EndLifetime; EndLifetime(); }
    }
}
