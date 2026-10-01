// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>One isolated engine shared by any number of independent preview trees. No runtime adapters, targets, files or brick lifecycle are reached.</summary>
    public sealed class SettingsPreviewSession : IForgeSettingsService, IForgeSettingsPresenter, IDisposable
    {
        private readonly SettingsService _engine;
        private readonly List<IDisposable> _registrations = new List<IDisposable>();
        private readonly List<IForgeSettingsPresenter> _presenters = new List<IForgeSettingsPresenter>();
        private IDisposable _router;
        private bool _disposed;
        public bool IsDisposed => _disposed;
        public string Notice => "Preview values only. Apply and Cancel affect this shared preview. Files, import/export, quit and real effects are unavailable.";
        private SettingsPreviewSession(IEnumerable<ForgeSettingDescriptor> definitions, IEnumerable<ISettingsRule> rules)
        {
            _engine = new SettingsService(); _engine.ConfigureStorage(new SettingsMemoryStore());
            try
            {
                foreach (var group in definitions.GroupBy(definition => definition.Owner))
                {
                    var settings = group.Select(definition =>
                    {
                        ForgeSettingValue applied = definition.Default;
                        return new ForgeSettingRegistration(definition, new SettingsValueAdapter(() => applied, value => applied = value,
                            timings: new[] { FORGE_SETTING_TIMING.AFTER_APPLY, FORGE_SETTING_TIMING.NEXT_SCENE, FORGE_SETTING_TIMING.NEXT_RUN, FORGE_SETTING_TIMING.RESTART }));
                    }).ToArray();
                    _registrations.Add(_engine.Register(new SettingsProvider(group.Key, settings)));
                }
                foreach (var rule in rules ?? Array.Empty<ISettingsRule>()) _registrations.Add(_engine.RegisterRule(rule));
                _router = _engine.AttachPresenter(this);
            }
            catch { Dispose(); throw; }
        }
        public static async Task<SettingsPreviewSession> CreateAsync(IEnumerable<ForgeSettingDescriptor> definitions, IEnumerable<ISettingsRule> rules = null)
        {
            var session = new SettingsPreviewSession(definitions.ToArray(), rules);
            try { await session._engine.InitializeAsync(); return session; } catch { session.Dispose(); throw; }
        }
        public bool IsBusy => _engine.IsBusy;
        public bool HasPending => _engine.HasPending;
        public long Revision => _engine.Revision;
        public double Now => _engine.Now;
        public event Action Changed { add => _engine.Changed += value; remove => _engine.Changed -= value; }
        public IReadOnlyList<ForgeSettingsRequest> Requests => _engine.Requests;
        public void DismissRequest(Guid id) => _engine.DismissRequest(id);
        public IReadOnlyList<ForgeSettingState> Snapshot() => _engine.Snapshot();
        public string Stage(string id, ForgeSettingValue value) => _engine.Stage(id, value);
        public string Reset(string id) => _engine.Reset(id);
        public void Cancel() => _engine.Cancel();
        public IReadOnlyList<ForgeSettingsConflict> Validate() => _engine.Validate();
        public Task<ForgeSettingsResult> ApplyAsync(CancellationToken cancellation = default) => _engine.ApplyAsync(cancellation);
        public Task<bool> RetrySaveAsync(CancellationToken cancellation = default) => _engine.RetrySaveAsync(cancellation);
        public IDisposable AttachPresenter(IForgeSettingsPresenter presenter)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SettingsPreviewSession));
            if (presenter == null || _presenters.Contains(presenter)) throw new ArgumentException("Attach each preview presenter once.");
            _presenters.Add(presenter); return new Release(() => _presenters.Remove(presenter));
        }
        bool IForgeSettingsPresenter.Ready => !_disposed && _presenters.Any(presenter => presenter.Ready);
        Task<FORGE_SETTINGS_CHOICE> IForgeSettingsPresenter.PresentAsync(ForgeSettingsRequest request, CancellationToken cancellation)
        {
            var presenter = _presenters.LastOrDefault(item => item.Ready);
            return presenter == null ? Task.FromResult(FORGE_SETTINGS_CHOICE.CANCEL) : presenter.PresentAsync(request, cancellation);
        }
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            _router?.Dispose(); _router = null; _presenters.Clear();
            foreach (var registration in _registrations.AsEnumerable().Reverse()) registration.Dispose();
            _registrations.Clear(); _engine.Dispose();
        }
        private sealed class Release : IDisposable
        {
            private Action _release;
            internal Release(Action release) { _release = release; }
            public void Dispose() { var release = _release; _release = null; release?.Invoke(); }
        }
    }
}
