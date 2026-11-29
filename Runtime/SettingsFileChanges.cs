// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Geurts.GameForge.Settings
{
    /// <summary>Thread-safe notification coalescing. Worker callbacks only record a timestamp; the owner thread reads files.</summary>
    public sealed class SettingsFileChanges : IDisposable
    {
        private FileSystemWatcher _watcher;
        private long _lastEvent;
        private long _handled;
        private long _lastPoll;
        private int _failed;
        private bool _disposed;
        private readonly double _quietSeconds, _pollSeconds;
        public bool Degraded => Volatile.Read(ref _failed) != 0;
        /// <summary>Watches the contained settings tree; unavailable watchers degrade to bounded polling.</summary>
        /// <param name="root">Explicit filesystem or visual root owned by the caller.</param>
        /// <param name="quietSeconds">Real-time quiet interval before reviewing file changes.</param>
        /// <param name="pollSeconds">Real-time interval between degraded watcher polls.</param>
        public SettingsFileChanges(string root, double quietSeconds = 0.5, double pollSeconds = 2)
        {
            if (quietSeconds <= 0 || pollSeconds <= 0 || double.IsNaN(quietSeconds) || double.IsNaN(pollSeconds) || double.IsInfinity(quietSeconds) || double.IsInfinity(pollSeconds)) throw new ArgumentOutOfRangeException(nameof(quietSeconds));
            _quietSeconds = quietSeconds; _pollSeconds = pollSeconds;
            try
            {
                _watcher = new FileSystemWatcher(root, "*.xml") { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size };
                _watcher.Changed += Changed; _watcher.Created += Changed; _watcher.Deleted += Changed; _watcher.Renamed += Renamed; _watcher.Error += Failed; _watcher.EnableRaisingEvents = true;
            }
            catch (Exception) { Interlocked.Exchange(ref _failed, 1); _watcher?.Dispose(); _watcher = null; }
        }
        /// <summary>Records the time of a relevant settings file event outside backup and recovery storage.</summary>
        /// <param name="sender">The native watcher that raised the event.</param>
        /// <param name="args">The changed path and change kind.</param>
        private void Changed(object sender, FileSystemEventArgs args) { if (!args.FullPath.Contains(Path.DirectorySeparatorChar + "Backups" + Path.DirectorySeparatorChar) && !args.FullPath.Contains(Path.DirectorySeparatorChar + "Recovery" + Path.DirectorySeparatorChar)) Interlocked.Exchange(ref _lastEvent, Stopwatch.GetTimestamp()); }
        /// <summary>Routes a rename event through the same settings file filters.</summary>
        /// <param name="sender">The native watcher that raised the event.</param>
        /// <param name="args">The rename notification.</param>
        private void Renamed(object sender, RenamedEventArgs args) => Changed(sender, args);
        /// <summary>Marks the native file watcher degraded so polling can resume.</summary>
        /// <param name="sender">The native watcher reporting failure.</param>
        /// <param name="args">The watcher error notification.</param>
        private void Failed(object sender, ErrorEventArgs args) { Interlocked.Exchange(ref _failed, 1); Interlocked.Exchange(ref _lastEvent, Stopwatch.GetTimestamp()); }
        /// <summary>Returns true once after a 500 ms quiet interval, or every two seconds after watcher failure.</summary>
        /// <returns>The should check result described above.</returns>
        public bool ShouldCheck()
        {
            if (_disposed) return false;
            long now = Stopwatch.GetTimestamp(), last = Interlocked.Read(ref _lastEvent);
            if (last != _handled && now - last >= Stopwatch.Frequency * _quietSeconds) { _handled = last; _lastPoll = now; return true; }
            if (Degraded && now - _lastPoll >= Stopwatch.Frequency * _pollSeconds) { _lastPoll = now; return true; }
            return false;
        }
        /// <summary>Releases all native watcher handles; repeated calls are harmless.</summary>
        public void Dispose() { if (_disposed) return; _disposed = true; _watcher?.Dispose(); _watcher = null; }
    }
}
