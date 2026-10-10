// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
namespace Geurts.GameForge.Examples
{
    /// <summary>Registers a game-owned effect setting whose application remains an explicit global Settings transaction.</summary>
    public sealed class GameEffectSetting : IDisposable
    {
        public const string Id = "game.example.effect_intensity";
        private readonly SettingsService _service;
        private IDisposable _registration;
        /// <summary>Registers callbacks to the real game target; construction alone does not apply or save a proposal.</summary>
        /// <param name="service">Existing ready Settings service, owned by the bootstrap.</param>
        /// <param name="read">Reads the game target's effective intensity.</param>
        /// <param name="apply">Applies and restores intensity to the same game target.</param>
        public GameEffectSetting(SettingsService service, Func<float> read, Action<float> apply)
        {
            this._service = service ?? throw new ArgumentNullException(nameof(service));
            if (read == null || apply == null) throw new ArgumentNullException("Assign target read and apply callbacks.");
            var definition = new ForgeSettingDescriptor(Id, "game.example", "Effect intensity", "Controls the game's visual effect intensity.",
                ForgeSettingValue.Float(1), minimum: 0, maximum: 1);
            var adapter = new SettingsValueAdapter(() => ForgeSettingValue.Float(read()), value => apply((float)value.AsNumber()));
            _registration = service.Register(new SettingsProvider("game.example", new[] { new ForgeSettingRegistration(definition, adapter) }));
        }
        /// <summary>Stages one value without changing the target, ready for a user-confirmed Apply or Cancel.</summary>
        /// <param name="intensity">Value from zero to one.</param>
        /// <returns>Null when staged; otherwise an actionable rejection.</returns>
        public string Stage(float intensity)
        {
            if (_registration == null) return "This game target is no longer registered.";
            return _service.Stage(Id, ForgeSettingValue.Float(intensity));
        }
        /// <summary>Commits the user's reviewed Settings draft, which may include other settings; never call automatically.</summary>
        /// <param name="cancellation">Cancels the Settings transaction through its supported owner.</param>
        /// <returns>The actual persistence, conflict and per-setting outcomes.</returns>
        public Task<ForgeSettingsResult> ApplyReviewedDraftAsync(CancellationToken cancellation = default) => _service.ApplyAsync(cancellation);
        /// <summary>Withdraws only this provider; saved user values remain owned by Settings.</summary>
        public void Dispose() { var owned = _registration; _registration = null; owned?.Dispose(); }
    }
}
