// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Project-owned authoring data. Runtime edits are held by SettingsService, never these fields.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Settings/Definition", fileName = "DATA_Settings_Definition")]
    public sealed class SettingDefinition : ScriptableObject, IForgeSettingReference
    {
        [SerializeField, Tooltip("Stable owner-qualified identity. Label changes never rename this saved key."), ForgeSection("Identity"), BoxGroup("Identity/Values", false), Required]
        private string _id = "geurts.performance.foregroundFrameRateLimit";
        [SerializeField, Tooltip("Exact provider identity responsible for the effect."), ForgeSection("Identity"), BoxGroup("Identity/Values", false), Required]
        private string _owner = "com.geurts.gameforge.settings";
        [SerializeField, Tooltip("Human-readable player label."), ForgeSection("Identity"), BoxGroup("Identity/Values", false), Required]
        private string _label = "Frame rate limit";
        [SerializeField, Tooltip("Explains what this setting changes."), ForgeSection("Identity"), BoxGroup("Identity/Values", false), Required, TextArea]
        private string _description = "Maximum foreground frame rate. Use -1 for unlimited; vertical sync overrides this cap.";
        [SerializeField, Tooltip("Version of this definition's saved-value contract."), ForgeSection("Identity"), BoxGroup("Identity/Values", false), MinValue(1)]
        private int _version = 1;
        [SerializeField, Tooltip("Stable category used by generated menus and preset selection."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private string _category = "General";
        [SerializeField, Tooltip("Optional reusable category. Its stable identity overrides the legacy category text."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private SettingsCategory _categoryAsset;
        [SerializeField, Tooltip("Additional searchable words, separate from identity."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private string _searchTerms = "";
        [SerializeField, Tooltip("Preferred representation: empty for automatic, or slider for a bounded numeric setting."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private string _uiHint = "";
        [SerializeField, Tooltip("Hide from normal player menus outside a development build."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private bool _developerOnly = default;
        [SerializeField, Tooltip("Maximum permitted plain-text length."), ForgeSection("Value"), BoxGroup("Value/Values", false), Range(1, 32768)]
        private int _maximumLength = 32768;
        [SerializeField, Tooltip("Position within the category."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private int _order;
        [SerializeField, Tooltip("Unit suffix displayed next to numeric controls."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private string _units = "";
        [SerializeField, LabelText("Show in Auto Settings Menu"), Tooltip("Include in Auto Settings Menu. Hidden settings remain registered and validated."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private bool _exposed = true;
        [SerializeField, Tooltip("Hide unavailable controls; otherwise disable them with the reason."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private bool _hideUnavailable = default;
        [SerializeField, Tooltip("Allow inclusion in custom user presets."), ForgeSection("Presentation"), BoxGroup("Presentation/Values", false)]
        private bool _presetEligible = true;
        [SerializeField, Tooltip("Closed primitive type or an explicitly supported structured codec."), ForgeSection("Value"), BoxGroup("Value/Values", false)]
        private FORGE_SETTING_TYPE _type = FORGE_SETTING_TYPE.INTEGER;
        [SerializeField, Tooltip("Invariant default text. Capture a baseline explicitly; opening this asset never captures it."), ForgeSection("Value"), BoxGroup("Value/Values", false)]
        private string _defaultValue = "-1";
        [SerializeField, Tooltip("Codec identity for STRUCTURED values only."), ForgeSection("Value"), BoxGroup("Value/Values", false), ShowIf("IsStructured")]
        private string _codec = "";
        [SerializeField, Tooltip("Minimum numeric value."), ForgeSection("Value"), BoxGroup("Value/Values", false)]
        private double _minimum = -1;
        [SerializeField, Tooltip("Maximum numeric value."), ForgeSection("Value"), BoxGroup("Value/Values", false)]
        private double _maximum = 1000;
        [SerializeField, Tooltip("Numeric step. Zero permits any finite value within range."), ForgeSection("Value"), BoxGroup("Value/Values", false), MinValue(0)]
        private double _step = default;
        [SerializeField, Tooltip("Stable, non-localized choice identities."), ForgeSection("Value"), BoxGroup("Value/Values", false)]
        private string[] _choices = Array.Empty<string>();
        [SerializeField, Tooltip("Explicit owner activation boundary."), ForgeSection("Application"), BoxGroup("Application/Values", false)]
        private FORGE_SETTING_TIMING _timing;
        [SerializeField, Tooltip("Optional disjoint linked group. Members must use one timing and support restoration."), ForgeSection("Application"), BoxGroup("Application/Values", false)]
        private string _group = "";
        [SerializeField, Tooltip("Optional reusable linked transaction. Its identity and timing override the inline fields."), ForgeSection("Application"), BoxGroup("Application/Values", false)]
        private SettingsLinkedGroup _groupAsset = default;
        [SerializeField, Tooltip("External adapters must be explicitly acknowledged. Required providers must be included by the game's provider host."), ForgeSection("Application"), BoxGroup("Application/Values", false)]
        private bool _optionalProvider = default;
        public bool OptionalProvider => _optionalProvider;
        [SerializeField, Tooltip("Prerequisite setting identities applied before this setting."), ForgeSection("Application"), BoxGroup("Application/Values", false)]
        private string[] _dependencies = Array.Empty<string>();
        [SerializeField, Tooltip("Requires real display readback and explicit Keep/Revert confirmation."), ForgeSection("Application"), BoxGroup("Application/Values", false)]
        private bool _displayRisky;
        [SerializeField, Tooltip("Stable, code-registered adapter key. This is not a method name or reflection expression."), ForgeSection("Application"), BoxGroup("Application/Values", false), Required]
        private string _adapter = "performance.foregroundFrameRateLimit";
        public string Id => _id;
        public string Adapter => _adapter;
        public string Label => _label;
        public SettingsCategory CategoryAsset => _categoryAsset;
        private bool IsStructured => _type == FORGE_SETTING_TYPE.STRUCTURED;
        /// <summary>Creates validated immutable metadata; it never invokes the effect adapter.</summary>
        /// <returns>Validated immutable setting metadata.</returns>
        public ForgeSettingDescriptor Describe()
        {
            string codec = _type == FORGE_SETTING_TYPE.STRUCTURED ? _codec : _type == FORGE_SETTING_TYPE.BOOLEAN ? "Boolean" : _type == FORGE_SETTING_TYPE.INTEGER ? "Integer" : _type == FORGE_SETTING_TYPE.FLOAT ? "Float" : _type == FORGE_SETTING_TYPE.CHOICE ? "Choice" : "String";
            if (_categoryAsset) _categoryAsset.Validate();
            if (_groupAsset && !ForgeSettingDescriptor.ValidId(_groupAsset.Id)) throw new InvalidOperationException("The linked group needs a stable identity.");
            return new ForgeSettingDescriptor(_id, _owner, _label, _description, ForgeSettingValue.Parse(codec, _defaultValue), _categoryAsset ? _categoryAsset.Id : _category, _minimum, _maximum, _step, _choices, _groupAsset ? _groupAsset.Timing : _timing, _groupAsset ? _groupAsset.Id : _group, _dependencies, _displayRisky, _exposed, _hideUnavailable, _presetEligible, _units, _order, _version,
                _searchTerms, _uiHint, _categoryAsset ? _categoryAsset.Label : _category, _categoryAsset ? _categoryAsset.Order : 0, _developerOnly, _maximumLength);
        }
        /// <summary>Configures an in-memory authoring draft; the Editor caller owns Undo and targeted saving.</summary>
        /// <param name="id">Stable owner-qualified identity.</param>
        /// <param name="owner">Provider identity responsible for this value.</param>
        /// <param name="label">Human-readable label.</param>
        /// <param name="description">Explanation presented to the author or player.</param>
        /// <param name="defaultValue">Explicit authored default; never captured from runtime implicitly.</param>
        /// <param name="adapter">Registered effect adapter key.</param>
        /// <param name="minimum">Inclusive supported minimum.</param>
        /// <param name="maximum">Inclusive supported maximum.</param>
        /// <param name="choices">Stable supported choice identities.</param>
        /// <param name="group">Linked transaction identity, or empty for an independent value.</param>
        /// <param name="displayRisky">Whether acceptance requires confirmed display readback.</param>
        /// <param name="timing">Explicit activation boundary.</param>
        public void Configure(string id, string owner, string label, string description, ForgeSettingValue defaultValue, string adapter, double minimum = 0, double maximum = 100,
            string[] choices = null, string group = "", bool displayRisky = false, FORGE_SETTING_TIMING timing = FORGE_SETTING_TIMING.AFTER_APPLY)
        { _id = id; _owner = owner; _label = label; _description = description; _type = defaultValue.Type; _defaultValue = defaultValue.Text; _codec = defaultValue.Codec; _adapter = adapter; _minimum = minimum; _maximum = maximum; _choices = choices == null ? Array.Empty<string>() : (string[])choices.Clone(); _group = group; _displayRisky = displayRisky; _timing = timing; }
        /// <summary>Assigns a fresh identity to an explicitly duplicated authoring draft.</summary>
        public void AssignDuplicateIdentity() { _id = _id + "." + Guid.NewGuid().ToString("N"); _label += " Copy"; }
        /// <summary>Changes presentation only; callers own Undo and targeted saving.</summary>
        /// <param name="label">Human-readable label.</param>
        /// <param name="category">Reusable authored category, or null to use inline presentation.</param>
        public void ConfigurePresentation(string label, SettingsCategory category) { _label = label; _categoryAsset = category; }
        /// <summary>Configures menu presentation and the explicit plain-text bound without changing serialized identity.</summary>
        /// <param name="category">Caller-supplied string input selecting the category for this operation.</param>
        /// <param name="order">Caller-supplied int input selecting the order for this operation.</param>
        /// <param name="exposed">Caller-supplied bool input selecting the exposed for this operation.</param>
        /// <param name="units">Caller-supplied string input selecting the units for this operation.</param>
        /// <param name="maximumLength">Caller-supplied int input selecting the maximum length for this operation.</param>
        public void ConfigureMenu(string category, int order, bool exposed, string units = "", int maximumLength = 32768)
        { _category = category; _order = order; _exposed = exposed; _units = units; _maximumLength = maximumLength; }
        /// <summary>Explicitly adopts a reviewed baseline. Never called by registration or opening an inspector.</summary>
        /// <param name="value">Typed candidate value.</param>
        public void AdoptDefault(ForgeSettingValue value)
        { string error = Describe().Validate(value); if (error != null) throw new ArgumentException(error); _defaultValue = value.Text; }
        /// <summary>Validates this draft through the same descriptor rules as runtime registration.</summary>
        /// <returns>A validation explanation for this authoring draft.</returns>
        [Button("Validate definition")]
        public string ValidateDefinition() { try { Describe(); return "Valid definition. Adapter and menu coverage require catalogue validation."; } catch (Exception error) { return error.Message; } }
    }
}
