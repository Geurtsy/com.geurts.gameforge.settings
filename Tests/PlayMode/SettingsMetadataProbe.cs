// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Counts real owner factories and leases so automatic UI evaluation cannot hide their invocation.</summary>
    public sealed class SettingsMetadataProbe : SettingsProviderSource
    {
        public SettingDefinition Definition;
        public SettingDefinition[] AdditionalDefinitions = Array.Empty<SettingDefinition>();
        public int Created, Released, Read, Applied;
        /// <summary>Creates the isolated test settings provider used to exercise the shared registration contract.</summary>
        /// <returns>The IForgeSettingsProvider result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override IForgeSettingsProvider CreateProvider() { Created++; return new Lease(this); }
        /// <summary>Supplies controlled metadata and counts each lifetime and adapter operation.</summary>
        private sealed class Lease : IForgeSettingsProvider, IDisposable
        {
            private readonly SettingsMetadataProbe _owner;
            public string Owner { get; }
            public IReadOnlyList<ForgeSettingRegistration> Settings { get; }
            /// <summary>Builds registrations for all definitions supplied by the isolated fixture.</summary>
            /// <param name="probe">The component that owns the definitions and counters.</param>
            public Lease(SettingsMetadataProbe probe)
            {
                _owner = probe;
                Owner = probe.Definition.Describe().Owner;
                Settings = new[] { probe.Definition }.Concat(probe.AdditionalDefinitions).Select(definition =>
                {
                    var metadata = definition.Describe();
                    return new ForgeSettingRegistration(metadata, new SettingsValueAdapter(() => { probe.Read++; return metadata.Default; }, _ => probe.Applied++));
                }).ToArray();
            }
            /// <summary>Records the release of the fixture's metadata lease.</summary>
            public void Dispose() { _owner.Released++; }
        }
    }
}
