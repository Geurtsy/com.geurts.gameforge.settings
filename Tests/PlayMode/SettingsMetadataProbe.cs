// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Counts real owner factories and leases so automatic UI evaluation cannot hide their invocation.</summary>
    public sealed class SettingsMetadataProbe : SettingsProviderSource
    {
        public SettingDefinition Definition;
        public int Created, Released, Read, Applied;
        /// <summary>Creates the isolated test settings provider used to exercise the shared registration contract.</summary>
        /// <returns>The IForgeSettingsProvider result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override IForgeSettingsProvider CreateProvider() { Created++; return new Lease(this); }
        private sealed class Lease : IForgeSettingsProvider, IDisposable
        {
            private readonly SettingsMetadataProbe _owner;
            public string Owner { get; }
            public IReadOnlyList<ForgeSettingRegistration> Settings { get; }
            public Lease(SettingsMetadataProbe probe)
            {
                _owner = probe; var metadata = probe.Definition.Describe(); Owner = metadata.Owner;
                Settings = new[] { new ForgeSettingRegistration(metadata, new SettingsValueAdapter(() => { probe.Read++; return metadata.Default; }, _ => probe.Applied++)) };
            }
            public void Dispose() { _owner.Released++; }
        }
    }
}
