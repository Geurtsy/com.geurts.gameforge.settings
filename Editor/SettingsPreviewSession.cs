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
        /// <summary>Creates an isolated settings service from the supplied metadata and rules.</summary>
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
        /// <summary>Creates the isolated Settings preview session and awaits its required provider initialization.</summary>
        /// <param name="definitions">Caller-supplied IEnumerable&lt;ForgeSettingDescriptor&gt; input selecting the definitions for this operation.</param>
        /// <param name="rules">Caller-supplied IEnumerable&lt;ISettingsRule&gt; input selecting the rules for this operation.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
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
        /// <summary>Dismisses this preview's owned confirmation request without committing an unconfirmed transaction.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        public void DismissRequest(Guid id) => _engine.DismissRequest(id);
        /// <summary>Returns a detached snapshot of the current Settings preview transaction and its status.</summary>
        /// <returns>The IReadOnlyList&lt;ForgeSettingState&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<ForgeSettingState> Snapshot() => _engine.Snapshot();
        /// <summary>Stages a selected preview value for later validation and explicit application.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <param name="value">The ForgeSettingValue value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string Stage(string id, ForgeSettingValue value) => _engine.Stage(id, value);
        /// <summary>Stages the supported default values in this preview without applying them to runtime consumers.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string Reset(string id) => _engine.Reset(id);
        /// <summary>Cancels the owned pending preview work and confirmation; completed changes retain their reported outcome.</summary>
        public void Cancel() => _engine.Cancel();
        /// <summary>Checks the selected owner&apos;s inputs and reports unsupported configuration before dependent work proceeds.</summary>
        /// <returns>The IReadOnlyList&lt;ForgeSettingsConflict&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<ForgeSettingsConflict> Validate() => _engine.Validate();
        /// <summary>Validates and explicitly applies the preview transaction through the owning Settings service.</summary>
        /// <param name="cancellation">Caller-owned cancellation token; already completed changes retain their documented ownership.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public Task<ForgeSettingsResult> ApplyAsync(CancellationToken cancellation = default) => _engine.ApplyAsync(cancellation);
        /// <summary>Retries only the failed Settings persistence boundary and returns its actual asynchronous result.</summary>
        /// <param name="cancellation">Caller-owned cancellation token; already completed changes retain their documented ownership.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public Task<bool> RetrySaveAsync(CancellationToken cancellation = default) => _engine.RetrySaveAsync(cancellation);
        /// <summary>Attaches the supplied presentation adapter to the existing preview session; disposal remains owned by the session.</summary>
        /// <param name="presenter">Caller-supplied IForgeSettingsPresenter input selecting the presenter for this operation.</param>
        /// <returns>The IDisposable result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IDisposable AttachPresenter(IForgeSettingsPresenter presenter)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SettingsPreviewSession));
            if (presenter == null || _presenters.Contains(presenter)) throw new ArgumentException("Attach each preview presenter once.");
            _presenters.Add(presenter); return new Release(() => _presenters.Remove(presenter));
        }
        bool IForgeSettingsPresenter.Ready => !_disposed && _presenters.Any(presenter => presenter.Ready);
        /// <summary>Presents a staged preview choice and propagates cancellation to the owned request.</summary>
        Task<FORGE_SETTINGS_CHOICE> IForgeSettingsPresenter.PresentAsync(ForgeSettingsRequest request, CancellationToken cancellation)
        {
            var presenter = _presenters.LastOrDefault(item => item.Ready);
            return presenter == null ? Task.FromResult(FORGE_SETTINGS_CHOICE.CANCEL) : presenter.PresentAsync(request, cancellation);
        }
        /// <summary>Releases this owner&apos;s subscriptions, views and disposable resources; repeated cleanup retains unrelated state.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            _router?.Dispose(); _router = null; _presenters.Clear();
            foreach (var registration in _registrations.AsEnumerable().Reverse()) registration.Dispose();
            _registrations.Clear(); _engine.Dispose();
        }
        /// <summary>Owns the callback for releasing a preview subscription exactly once.</summary>
        private sealed class Release : IDisposable
        {
            private Action _release;
            /// <summary>Retains the release callback for this preview subscription.</summary>
            internal Release(Action release) { _release = release; }
            /// <summary>Clears and invokes the retained release callback on the first disposal.</summary>
            public void Dispose() { var release = _release; _release = null; release?.Invoke(); }
        }
    }
}
