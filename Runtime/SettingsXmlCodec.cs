// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    /// <summary>Inert explicit override, or preset default-following marker.</summary>
    public sealed class SettingsStoredValue : IEquatable<SettingsStoredValue>
    {
        public string Owner { get; }
        public int DefinitionVersion { get; }
        public ForgeSettingValue Value { get; }
        public bool FollowsDefault { get; }
        /// <summary>Creates a stored value without resolving or executing its owner.</summary>
        /// <param name="owner">Provider identity responsible for this value.</param>
        /// <param name="definitionVersion">Version of the saved-value definition contract.</param>
        /// <param name="value">Typed candidate value.</param>
        /// <param name="followsDefault">Whether committed desired state follows the authored Default.</param>
        public SettingsStoredValue(string owner, int definitionVersion, ForgeSettingValue value, bool followsDefault = false)
        { Owner = owner; DefinitionVersion = definitionVersion; Value = value ?? throw new ArgumentNullException(nameof(value)); FollowsDefault = followsDefault; }
        /// <summary>Compares provenance as well as typed value.</summary>
        /// <param name="other">Value to compare by codec and payload.</param>
        /// <returns>The equals result described above.</returns>
        public bool Equals(SettingsStoredValue other) => other != null && Owner == other.Owner && DefinitionVersion == other.DefinitionVersion && FollowsDefault == other.FollowsDefault && (FollowsDefault || Value.Equals(other.Value));
    }
    /// <summary>Detached document data. XML extensions remain inert and bounded.</summary>
    public sealed class SettingsDocument
    {
        public string GameId { get; set; }
        public Guid Id { get; set; } = Guid.NewGuid();
        public long Revision { get; set; }
        public Guid WriterSession { get; set; }
        public bool IsPreset { get; set; }
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string CaptureSource { get; set; } = "PendingConfiguration";
        public Dictionary<string, SettingsStoredValue> Values { get; } = new Dictionary<string, SettingsStoredValue>(StringComparer.Ordinal);
        internal XDocument Source;
        /// <summary>Copies the document and XML so background encoding never shares mutable state.</summary>
        /// <returns>The copy result described above.</returns>
        public SettingsDocument Copy()
        {
            var copy = new SettingsDocument { GameId = GameId, Id = Id, Revision = Revision, WriterSession = WriterSession, IsPreset = IsPreset, Name = Name, Description = Description, CaptureSource = CaptureSource, Source = Source == null ? null : new XDocument(Source) };
            foreach (var pair in Values) copy.Values.Add(pair.Key, pair.Value);
            return copy;
        }
    }
    /// <summary>Bounded UTF-8 schema-1 codec; never resolves external resources or CLR types.</summary>
    public sealed class SettingsXmlCodec
    {
        private readonly int _maximumBytes;
        /// <summary>Creates a codec with a per-document byte ceiling.</summary>
        /// <param name="maximumBytes">Maximum document byte count.</param>
        public SettingsXmlCodec(int maximumBytes = 8 * 1024 * 1024) { if (maximumBytes < 1024) throw new ArgumentOutOfRangeException(nameof(maximumBytes)); _maximumBytes = maximumBytes; }
        /// <summary>Parses and validates inert data. Unsupported future schemas are rejected without rewriting.</summary>
        /// <param name="bytes">Bounded document bytes.</param>
        /// <param name="gameId">Stable application identity used to reject foreign documents.</param>
        /// <param name="preset">Whether this document is a named partial preset.</param>
        /// <returns>The decode result described above.</returns>
        public SettingsDocument Decode(byte[] bytes, string gameId, bool preset = false)
        {
            if (bytes == null || bytes.Length > _maximumBytes) throw new InvalidDataException("XML exceeds the configured per-file limit.");
            string text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF');
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = _maximumBytes, MaxCharactersFromEntities = 0, IgnoreComments = false };
            using (var guard = XmlReader.Create(new StringReader(text), settings))
            {
                int nodes = 0;
                while (guard.Read())
                    if (++nodes > 100000 || guard.Depth > 32 || guard.Value.Length > 32768 || guard.AttributeCount > 64)
                        throw new InvalidDataException("XML depth, node, attribute or text limit exceeded.");
            }
            XDocument xml;
            using (var reader = XmlReader.Create(new StringReader(text), settings)) xml = XDocument.Load(reader, LoadOptions.SetLineInfo);
            if (xml.Declaration?.Encoding != null && !string.Equals(xml.Declaration.Encoding, "utf-8", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Use UTF-8 XML; conversion requires explicit import.");
            XElement root = xml.Root;
            if (root == null || root.Name != (preset ? "GeurtsSettingsPreset" : "GeurtsSettings")) throw new InvalidDataException("Unexpected settings document kind.");
            if (Required(root, "schemaVersion") != "1") throw new InvalidDataException("Unsupported schema. The file remains read-only; do not downgrade it.");
            if (Required(root, "gameId") != gameId) throw new InvalidDataException("This file belongs to a different game.");
            var document = new SettingsDocument { GameId = gameId, Id = Guid.Parse(Required(root, "documentId")), Revision = long.Parse(Required(root, "revision"), CultureInfo.InvariantCulture), WriterSession = Guid.Parse(Required(root, "writerSession")), IsPreset = preset, Source = xml };
            if (document.Revision < 0 || document.Id == Guid.Empty) throw new InvalidDataException("Invalid document identity or revision.");
            string containerName = preset ? "Entries" : "Overrides";
            if (root.Elements(containerName).Count() != 1) throw new InvalidDataException("Exactly one " + containerName + " element is required.");
            if (preset)
            {
                document.Name = root.Element("Name")?.Value ?? ""; document.Description = root.Element("Description")?.Value ?? "";
                document.CaptureSource = root.Element("Capture")?.Attribute("source")?.Value ?? "PendingConfiguration";
                if (string.IsNullOrWhiteSpace(document.Name) || document.Name.Length > 256 || document.Name.Equals("Default", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("A non-reserved preset name of at most 256 characters is required.");
            }
            foreach (var element in root.Element(containerName).Elements(preset ? "Entry" : "Setting"))
            {
                string id = Required(element, "id"), owner = Required(element, "owner"), codec = Required(element, "type");
                if (!ForgeSettingDescriptor.ValidId(id) || !ForgeSettingDescriptor.ValidId(owner)) throw new InvalidDataException("Invalid setting or owner identity.");
                int version = int.Parse(Required(element, "definitionVersion"), CultureInfo.InvariantCulture);
                if (version < 1 || document.Values.ContainsKey(id)) throw new InvalidDataException("Duplicate setting or invalid definition version: " + id);
                string mode = preset ? Required(element, "mode") : "Override";
                if (mode != "Override" && mode != "Default") throw new InvalidDataException("Invalid preset entry mode.");
                var valueElement = element.Element("Value");
                if (mode == "Override" && (valueElement == null || element.Elements("Value").Count() != 1 || valueElement.HasElements)) throw new InvalidDataException("One scalar or explicitly encoded Value is required: " + id);
                // Reset markers retain the codec but resolve the current default only after a provider validates ownership.
                ForgeSettingValue value = mode == "Default" ? Placeholder(codec) : ForgeSettingValue.Parse(codec, valueElement.Value);
                document.Values.Add(id, new SettingsStoredValue(owner, version, value, mode == "Default"));
            }
            return document;
        }
        /// <summary>Encodes readable UTF-8/CRLF XML, preserving safe extension nodes and comments.</summary>
        /// <param name="document">Detached validated document; callers retain their original instance.</param>
        /// <returns>The encode result described above.</returns>
        public byte[] Encode(SettingsDocument document)
        {
            var xml = document.Source == null ? new XDocument(new XElement(document.IsPreset ? "GeurtsSettingsPreset" : "GeurtsSettings")) : new XDocument(document.Source);
            var root = xml.Root;
            root.SetAttributeValue("schemaVersion", "1"); root.SetAttributeValue("gameId", document.GameId); root.SetAttributeValue("documentId", document.Id);
            root.SetAttributeValue("revision", document.Revision); root.SetAttributeValue("writerSession", document.WriterSession);
            string containerName = document.IsPreset ? "Entries" : "Overrides";
            var container = root.Element(containerName); if (container == null) { container = new XElement(containerName); root.Add(container); }
            string entryName = document.IsPreset ? "Entry" : "Setting";
            var old = container.Elements(entryName).ToDictionary(element => Required(element, "id"), StringComparer.Ordinal);
            foreach (var element in container.Elements(entryName).ToArray()) if (!document.Values.ContainsKey(Required(element, "id"))) element.Remove();
            foreach (var pair in document.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                if (!old.TryGetValue(pair.Key, out var element)) { element = new XElement(entryName); container.Add(element); }
                var value = pair.Value;
                element.SetAttributeValue("id", pair.Key); element.SetAttributeValue("owner", value.Owner); element.SetAttributeValue("type", value.Value.Codec); element.SetAttributeValue("definitionVersion", value.DefinitionVersion);
                if (document.IsPreset) element.SetAttributeValue("mode", value.FollowsDefault ? "Default" : "Override");
                if (value.FollowsDefault) element.Elements("Value").Remove(); else element.SetElementValue("Value", value.Value.Text);
            }
            if (document.IsPreset)
            { root.SetElementValue("Name", document.Name); root.SetElementValue("Description", document.Description); var capture = root.Element("Capture"); if (capture == null) { capture = new XElement("Capture"); root.Add(capture); } capture.SetAttributeValue("source", document.CaptureSource); }
            using (var stream = new MemoryStream())
            {
                using (var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, IndentChars = "  ", NewLineChars = "\r\n", NewLineHandling = NewLineHandling.Entitize, CloseOutput = false })) xml.Save(writer);
                byte[] bytes = stream.ToArray(); Decode(bytes, document.GameId, document.IsPreset); return bytes;
            }
        }
        /// <summary>Reads a required attribute while decoding an owned Settings document.</summary>
        /// <param name="element">The current XML element.</param>
        /// <param name="name">The exact required attribute name.</param>
        /// <returns>The stored attribute value.</returns>
        private static string Required(XElement element, string name) => element.Attribute(name)?.Value ?? throw new InvalidDataException("Missing " + name + ".");
        /// <summary>Creates the default shape needed when decoding the value for a default-following marker.</summary>
        /// <param name="codec">The stored setting codec.</param>
        /// <returns>A typed placeholder for the named codec.</returns>
        private static ForgeSettingValue Placeholder(string codec)
        {
            switch (codec) { case "Boolean": return ForgeSettingValue.Boolean(false); case "Integer": return ForgeSettingValue.Integer(0); case "Float": return ForgeSettingValue.Float(0); case "String": return ForgeSettingValue.String(""); case "Choice": return ForgeSettingValue.String("default", true); default: return ForgeSettingValue.Structured(codec, ""); }
        }
    }
}
