// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Scoped recovery and bounded-library checks in a unique temporary directory.</summary>
    public sealed class SettingsStorageHardeningTests
    {
        /// <summary>A separate Windows process holding the writer lock makes this store read-only until that process releases it.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task SeparateProcessWriterLeasePreventsMutation()
        {
            string root = Path.Combine(Path.GetTempPath(), "GeurtsSettingsTests", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            Process process = null;
            try
            {
                string escaped = root.Replace("'", "''");
                string command = "$root='" + escaped + "'; $lease=[IO.File]::Open([IO.Path]::Combine($root,'Writer.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None); try { [IO.File]::WriteAllText([IO.Path]::Combine($root,'ready'),'ready'); $deadline=[DateTime]::UtcNow.AddSeconds(20); while(-not [IO.File]::Exists([IO.Path]::Combine($root,'release')) -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 20 } } finally { $lease.Dispose() }";
                process = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(command))) { UseShellExecute = false, CreateNoWindow = true });
                for (int attempt = 0; attempt < 200 && !File.Exists(Path.Combine(root, "ready")) && !process.HasExited; attempt++) await Task.Delay(20);
                Assert.That(File.Exists(Path.Combine(root, "ready")), Is.True, "The isolated writer process must acquire its lease.");
                using (var store = new SettingsFileStore(root)) { Assert.That(store.ReadOnly, Is.True); Assert.Throws<IOException>(() => store.Write("CurrentSettings.xml", new byte[] { 1 }, null, _ => { })); }
                File.WriteAllText(Path.Combine(root, "release"), "release"); Assert.That(process.WaitForExit(5000), Is.True);
                using (var store = new SettingsFileStore(root)) Assert.That(store.ReadOnly, Is.False);
                Assert.That(File.Exists(Path.Combine(root, "CurrentSettings.xml")), Is.False);
            }
            finally { if (process != null) { if (!process.HasExited) { File.WriteAllText(Path.Combine(root, "release"), "release"); if (!process.WaitForExit(5000)) process.Kill(); } process.Dispose(); } if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        /// <summary>A failed native watcher continues bounded polling without allocations in the idle check.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task MissingWatcherFallsBackToBoundedAllocationFreePolling()
        {
            string absent = Path.Combine(Path.GetTempPath(), "GeurtsSettingsAbsent", Guid.NewGuid().ToString("N"));
            using (var watcher = new SettingsFileChanges(absent, 0.01, 0.05))
            {
                Assert.That(watcher.Degraded, Is.True); Assert.That(watcher.ShouldCheck(), Is.True); Assert.That(watcher.ShouldCheck(), Is.False);
                watcher.ShouldCheck(); long before = GC.GetAllocatedBytesForCurrentThread();
                for (int index = 0; index < 1000; index++) watcher.ShouldCheck();
                long allocated = GC.GetAllocatedBytesForCurrentThread() - before; Assert.That(allocated, Is.Zero);
                await Task.Delay(75); Assert.That(watcher.ShouldCheck(), Is.True); Assert.That(watcher.ShouldCheck(), Is.False);
                TestContext.WriteLine("1000 idle watcher checks allocated " + allocated + " managed bytes on the test thread.");
            }
        }
        /// <summary>A noncooperating write after the last precheck is preserved from the actual Windows replacement backup.</summary>
        [Test] public void FinalPromotionRacePreservesActuallyReplacedBytes()
        {
            string root = Path.Combine(Path.GetTempPath(), "GeurtsSettingsTests", Guid.NewGuid().ToString("N"));
            try
            {
                using (var store = new SettingsFileStore(root))
                {
                    var codec = new SettingsXmlCodec(); var document = new SettingsDocument { GameId = "geurts.game" };
                    byte[] initial = codec.Encode(document); store.Write("CurrentSettings.xml", initial, null, bytes => codec.Decode(bytes, "geurts.game"));
                    document.Revision = 2; byte[] proposed = codec.Encode(document); document.Revision = 3; byte[] external = codec.Encode(document);
                    typeof(SettingsFileStore).GetField("BeforePromotion", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(store, (Action)(() => File.WriteAllBytes(store.Resolve("CurrentSettings.xml"), external)));
                    Assert.Throws<IOException>(() => store.Write("CurrentSettings.xml", proposed, SettingsFileStore.Hash(initial), bytes => codec.Decode(bytes, "geurts.game")));
                    Assert.That(File.ReadAllBytes(Directory.GetFiles(Path.Combine(root, "Recovery")).Single()), Is.EqualTo(external));
                    Assert.That(store.Read("CurrentSettings.xml"), Is.EqualTo(proposed));
                    // The method failed explicitly; neither surviving version is silently acknowledged as saved.
                }
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
        /// <summary>Deletion removes only the selected library entry while retaining its exact bytes for recovery.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task DeletedPresetBytesRemainRecoverable()
        {
            string root = Path.Combine(Path.GetTempPath(), "GeurtsSettingsTests", Guid.NewGuid().ToString("N"));
            try
            {
                using (var service = new SettingsService())
                {
                    var store = new SettingsFileStore(root); service.ConfigureStorage(store); await service.InitializeAsync();
                    var preset = service.CreatePreset("Remove", "", Array.Empty<string>()); string path = "Presets/" + preset.Id.ToString("D") + ".xml"; byte[] original = store.Read(path);
                    service.DeletePreset(preset.Id, true, SettingsFileStore.Hash(original));
                    Assert.That(store.Read(path), Is.Null); Assert.That(store.Read("CurrentSettings.xml"), Is.Null);
                    Assert.That(File.ReadAllBytes(Directory.GetFiles(Path.Combine(root, "Recovery")).Single()), Is.EqualTo(original));
                }
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
        /// <summary>Repairing a damaged preset preserves its exact bytes and never changes current settings.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task PresetRecoveryIsScopedAndGuarded()
        {
            string root = Path.Combine(Path.GetTempPath(), "GeurtsSettingsTests", Guid.NewGuid().ToString("N"));
            try
            {
                using (var service = new SettingsService())
                {
                    var store = new SettingsFileStore(root); service.ConfigureStorage(store); await service.InitializeAsync();
                    var preset = service.CreatePreset("First", "", Array.Empty<string>()); service.RenamePreset(preset.Id, "Second", "");
                    string path = "Presets/" + preset.Id.ToString("D") + ".xml"; byte[] damaged = { 0, 1, 2, 3 }; File.WriteAllBytes(store.Resolve(path), damaged);
                    string backup = service.PresetBackups(preset.Id).Single();
                    Assert.Throws<InvalidOperationException>(() => service.RestorePreset(preset.Id, backup, "stale"));
                    var listed = service.ListPresets("Unreadable preset", 0, 10).Single();
                    Assert.That(listed.Id, Is.EqualTo(preset.Id));
                    Assert.That(listed.Fingerprint, Is.EqualTo(SettingsFileStore.Hash(damaged)));
                    service.RestorePreset(preset.Id, backup, listed.Fingerprint);
                    Assert.That(service.ListPresets("First", 0, 10).Single().Id, Is.EqualTo(preset.Id));
                    Assert.That(store.Read("CurrentSettings.xml"), Is.Null);
                    Assert.That(Directory.GetFiles(Path.Combine(root, "Recovery")).Any(file => File.ReadAllBytes(file).SequenceEqual(damaged)), Is.True);
                }
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
        /// <summary>Reserved device aliases cannot cross the scoped Windows file boundary.</summary>
        /// <param name="relative">Caller-supplied string input selecting the relative for this operation.</param>
        [TestCase("CON")] [TestCase("Presets/aux.xml")] [TestCase("Backups/COM1.txt")]
        public void WindowsReservedNamesAreRejected(string relative)
        {
            string root = Path.Combine(Path.GetTempPath(), "GeurtsSettingsTests", Guid.NewGuid().ToString("N"));
            try { using (var store = new SettingsFileStore(root)) Assert.Throws<IOException>(() => store.Resolve(relative)); }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
        /// <summary>A library beyond a thousand files remains paged and still permits creation.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task LargeLibraryIsPagedWithoutACountLimit()
        {
            string root = Path.Combine(Path.GetTempPath(), "GeurtsSettingsTests", Guid.NewGuid().ToString("N"));
            try
            {
                using (var service = new SettingsService())
                {
                    var store = new SettingsFileStore(root); service.ConfigureStorage(store); await service.InitializeAsync();
                    Directory.CreateDirectory(Path.Combine(root, "Presets")); var codec = new SettingsXmlCodec();
                    for (int index = 0; index < 1001; index++)
                    {
                        var document = new SettingsDocument { GameId = "geurts.game", IsPreset = true, Name = "Library " + index, Revision = 1, WriterSession = Guid.NewGuid() };
                        File.WriteAllBytes(store.Resolve("Presets/" + document.Id.ToString("D") + ".xml"), codec.Encode(document));
                    }
                    long before = GC.GetTotalMemory(true); var page = service.ListPresets("", 1000, 50); long retained = GC.GetTotalMemory(true) - before;
                    Assert.That(page.Count, Is.EqualTo(2)); Assert.That(retained, Is.LessThan(16 * 1024 * 1024));
                    Assert.That(service.CreatePreset("Beyond one thousand", "", Array.Empty<string>()).Id, Is.Not.EqualTo(Guid.Empty));
                    TestContext.WriteLine("1001-file library, page retained bytes: " + retained);
                }
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }
}
