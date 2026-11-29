// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.UnityLinker;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Preserves only the field metadata selected by authored connections, including nested structs and enum identities.</summary>
    public sealed class SettingsBindingLinker : IUnityLinkerProcessor, IPreprocessBuildWithReport, IProcessSceneWithReport
    {
        private static readonly HashSet<FieldInfo> _buildFields = new HashSet<FieldInfo>();
        public int callbackOrder => 0;
        /// <summary>Collects the configured Settings field bindings before build processing without editing authored consumer fields.</summary>
        /// <param name="report">Caller-supplied BuildReport input selecting the report for this operation.</param>
        public void OnPreprocessBuild(BuildReport report) { _buildFields.Clear(); }
        /// <summary>Collects selected scene binding metadata for this build without changing the authored scene.</summary>
        /// <param name="scene">Caller-supplied Scene input selecting the scene for this operation.</param>
        /// <param name="report">Caller-supplied BuildReport input selecting the report for this operation.</param>
        public void OnProcessScene(Scene scene, BuildReport report)
        { if (report != null) foreach (var root in scene.GetRootGameObjects()) Collect(root, _buildFields); }
        /// <summary>Writes the build-owned preservation declarations for the collected field-binding types and returns that generated path.</summary>
        /// <param name="report">Caller-supplied BuildReport input selecting the report for this operation.</param>
        /// <param name="data">Caller-supplied UnityLinkerBuildPipelineData input selecting the data for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            var fields = new HashSet<FieldInfo>(_buildFields);
            foreach (var scene in EditorBuildSettings.scenes.Where(scene => scene.enabled))
            {
                var preview = EditorSceneManager.OpenPreviewScene(scene.path);
                try { foreach (var root in preview.GetRootGameObjects()) Collect(root, fields); }
                finally { EditorSceneManager.ClosePreviewScene(preview); }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:SettingsCatalogue", new[] { "Assets" }))
            {
                var catalogue = AssetDatabase.LoadAssetAtPath<SettingsCatalogue>(AssetDatabase.GUIDToAssetPath(guid));
                if (catalogue.ProviderPrefab != null) Collect(catalogue.ProviderPrefab, fields);
            }
            string path = Path.GetFullPath("Library/GeurtsGameForge/Settings/FieldBindings.link.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, BuildXml(fields)); return path;
        }
        /// <summary>Collects reflected fields referenced by authored connections in the supplied hierarchy.</summary>
        private static void Collect(GameObject root, HashSet<FieldInfo> fields)
        {
            foreach (var connection in root.GetComponentsInChildren<SettingsTargetConnection>(true))
            {
                connection.ValidateConfiguration();
                foreach (var binding in connection.Bindings) Add(SettingsFieldPath.Resolve(connection.Source.GetType(), binding.Path), fields);
                foreach (var consumer in connection.Consumers) Add(SettingsFieldPath.Resolve(consumer.Consumer.GetType(), consumer.Path, true), fields);
            }
        }
        /// <summary>Adds the field chain needed to preserve an authored serialized path.</summary>
        private static void Add(SettingsFieldPath path, HashSet<FieldInfo> fields)
        {
            foreach (var field in path.Fields) fields.Add(field);
            if (path.ValueType.IsEnum) foreach (var field in path.ValueType.GetFields(BindingFlags.Public | BindingFlags.Static)) fields.Add(field);
        }
        /// <summary>Constructs deterministic stripping-preservation XML for the explicitly supplied field bindings.</summary>
        /// <param name="fields">Caller-supplied IEnumerable&lt;FieldInfo&gt; input selecting the fields for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string BuildXml(IEnumerable<FieldInfo> fields) => new XElement("linker", fields.Distinct().GroupBy(field => field.DeclaringType.Assembly.GetName().Name)
            .Select(assembly => new XElement("assembly", new XAttribute("fullname", assembly.Key), assembly.GroupBy(field => field.DeclaringType)
            .Select(type => new XElement("type", new XAttribute("fullname", type.Key.FullName.Replace('+', '/')), new XAttribute("preserve", "nothing"),
                type.Select(field => new XElement("field", new XAttribute("name", field.Name)))))))).ToString();
    }
}
