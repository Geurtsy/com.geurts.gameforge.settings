# Acceptance evidence - 0.2.1

This ledger maps all 116 specified scenarios to actual evidence and limits. A scenario is not automatically passed because its implementation exists. The user waived checks requiring desktop/device control; that waiver does not certify visuals, display transitions, physical input or audible FMOD output. Automated evidence may cover only the stated part of a mixed scenario. Full-suite totals and exact paths are in [Progress and Evidence](11_ProgressAndEvidence.md).

| Scenario | Evidence status | Evidence or limitation |
|---|---|---|
| A001 — God-only dependency | AUTOMATED / SOURCE EVIDENCE | God-only and UI-only compile logs; God018/BoundaryGraphics Settings-only suite. Full player builds are separately recorded. |
| A002 - Repeated start and stop | AUTOMATED / SOURCE EVIDENCE | LifecycleWaitsForGodAndLeavesProjectContentUnchanged and RuntimeShutdownWithdrawsProvidersBeforeServiceDisposal; owned providers withdraw synchronously before service disposal. |
| A003 — Domain reload disabled | IMPLEMENTED; PARTIAL EVIDENCE | Explicit teardown/reconnection implemented; repeated domain-reload-disabled Editor sessions not separately automated. |
| A004 — Missing prerequisites | IMPLEMENTED; PARTIAL EVIDENCE | Real God/Odin/Quantum Console asmdef prerequisites retained. Negative missing-license/package fixtures not executed. |
| A005 — Brick identity preservation | AUTOMATED / SOURCE EVIDENCE | PackageContractMatchesManifestAndPreservation; Windows IL2CPP Medium stripping build/player. |
| A006 — Late optional provider | AUTOMATED / SOURCE EVIDENCE | LateProviderRestoresSavedDesiredAtOwnedActivation; neutral provider connection lifecycle tests. |
| A007 — Provider becomes unavailable | AUTOMATED / SOURCE EVIDENCE | A007_ProviderWithdrawalPreservesInertValues. |
| A008 — Registration has no effects | AUTOMATED / SOURCE EVIDENCE | A008_A011_RegistrationStageAndCancelHaveNoEffects; PrimaryMenuIsTruthfulAndReadOnly. |
| A009 — Duplicate setting identity | AUTOMATED / SOURCE EVIDENCE | A009_DuplicateOwnerAndIdentityAreRejected. |
| A010 — Disposal failure isolation | IMPLEMENTED; PARTIAL EVIDENCE | SettingsProviderHost isolates cleanup failures and releases remaining tokens. A dedicated throwing teardown fixture is not recorded. |
| A011 — Pending, Apply and Cancel | AUTOMATED / SOURCE EVIDENCE | A008_A011_RegistrationStageAndCancelHaveNoEffects; A011_A024_ApplySavesExactlyOnce; Windows player. |
| A012 — Default-following provenance | AUTOMATED / SOURCE EVIDENCE | A012_DefaultProvenanceSurvivesEqualNumbers; AuthoringRefreshPreservesOverrideProvenanceAndApplyBoundary. |
| A013 — Runtime/source isolation | AUTOMATED / SOURCE EVIDENCE | StageThenApplyChangesRuntimeCloneOnly; CameraOwnershipAndExternalChangesRemainDistinct; BloomUsesDeepProfileCloneWithoutChangingAuthoredComponent. |
| A014 — Invalid definition | AUTOMATED / SOURCE EVIDENCE | A019_LocalValidationRetainsValidDraft; ConditionalRulesRetainAllParticipants; RequiredAdapterNeedsConnectedHostSource. |
| A015 — Editor-only new setting workflow | AUTOMATED / SOURCE EVIDENCE | AuthoredReceiverActivatesOnlyAcceptedValuesAndReconnects; Windows authored receiver/sample probe. Native editing workflow is waived. |
| A016 — New behaviour extension | AUTOMATED / SOURCE EVIDENCE | SettingsValueAdapter game-owned receiver and fake Sound extension; no core change required. |
| A017 — Binding initialisation | AUTOMATED / SOURCE EVIDENCE | TwoViewsHydrateSilentlyAndShareOneDraft; late provider and authored receiver tests. |
| A018 — Duplicate asset identity | IMPLEMENTED; PARTIAL EVIDENCE | Explicit duplication generates fresh IDs; duplicate identity validation remains rejecting. Native Unity duplicate/Undo checks waived. |
| A019 — Typed validation | AUTOMATED / SOURCE EVIDENCE | A019_LocalValidationRetainsValidDraft; FloatReadbackHasCanonicalPrecision; bounded codec rejection. |
| A020 — Reset every setting | AUTOMATED / SOURCE EVIDENCE | Default provenance and shared binding tests; physical menu interaction waived. |
| A021 — Editable conflict dialog | AUTOMATED / SOURCE EVIDENCE | A022_ConflictsBlockAllEffects; presenter conflict rows bind the shared editable proposal. Visual review waived. |
| A022 — Whole candidate prevalidation | AUTOMATED / SOURCE EVIDENCE | A022_ConflictsBlockAllEffects; typed conditional rules. |
| A023 — Independent partial success | AUTOMATED / SOURCE EVIDENCE | A023_A024_IndependentSuccessSurvivesFailure. |
| A024 — Partial persistence | AUTOMATED / SOURCE EVIDENCE | A023_A024_IndependentSuccessSurvivesFailure; Windows new-process reload. |
| A025 — Failed prerequisite closure | AUTOMATED / SOURCE EVIDENCE | A025_FailedDependencySkipsDependent. |
| A026 — Linked group restoration | AUTOMATED / SOURCE EVIDENCE | A026_LinkedGroupRestoresEarlierEffects; GroupHasOneOperationAndWholeSnapshotRestoration. |
| A027 — Incomplete group rollback | AUTOMATED / SOURCE EVIDENCE | Readback mismatch, noncooperative timeout and late group restoration tests; failed native restoration waived. |
| A028 — Unconfirmed display exclusion | AUTOMATED / SOURCE EVIDENCE | RiskyRevertRestoresAndNeverSavesCandidate and independent-success tests; native display excluded. |
| A029 — Confirmed display acceptance | AUTOMATED / SOURCE EVIDENCE | RiskyKeepPersistsOnlyAfterAnswer; native transition/confirmation waived. |
| A030 — Display timeout rollback | AUTOMATED / SOURCE EVIDENCE | RiskyRevertRestoresAndNeverSavesCandidate; real-time Play Mode clock test; native expiry waived. |
| A031 — Termination during display trial | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A032 — Operation serialisation | AUTOMATED / SOURCE EVIDENCE | Service CheckMutable/IsBusy and existing UI operation ownership regressions; no parallel transactions accepted. |
| A033 — Desired versus effective | AUTOMATED / SOURCE EVIDENCE | A033_A084_DeferredValuesNeedExplicitBoundary. |
| A034 — First launch | AUTOMATED / SOURCE EVIDENCE | A034_FirstLaunchDoesNotCreatePreferenceXml; isolated Windows player. |
| A035 — XML round trip | AUTOMATED / SOURCE EVIDENCE | A035_A101_UnknownDataAndCommentsRoundTrip; Windows separate-process reload. |
| A036 — Storage ownership | AUTOMATED / SOURCE EVIDENCE | Scoped file-store tests and source separation; no God/UI preference migration. |
| A037 — Confirmed full-volume error | AUTOMATED / SOURCE EVIDENCE | StorageFailureRetainsTruthfulUnsavedStateAndRetry(112): injected Windows disk-full result. No physical drive was filled. |
| A038 — Permissions and locks | AUTOMATED / SOURCE EVIDENCE | StorageFailureRetainsTruthfulUnsavedStateAndRetry(5); Windows writer lease tests. No permission elevation. |
| A039 — Unknown write failure | AUTOMATED / SOURCE EVIDENCE | StorageFailureRetainsTruthfulUnsavedStateAndRetry(999). |
| A040 — Failure before promotion | AUTOMATED / SOURCE EVIDENCE | Injected write-failure tests preserve original data and retry without applying effects again. |
| A041 — Backup and replacement | AUTOMATED / SOURCE EVIDENCE | A041_BackupRotationRetainsThree; guarded replacement tests. |
| A042 — Player-choice corruption recovery | AUTOMATED / SOURCE EVIDENCE | A042_CorruptionNeverSilentlyReplacesOriginal; RecoveryRequiresApplyAndPreservesOriginal. |
| A043 — Scoped recovery choice | AUTOMATED / SOURCE EVIDENCE | BackupRecoveryRestoresSelectedRevision; CancelRecoveryKeepsDamagedSource; PresetRecoveryIsScopedAndGuarded. |
| A044 — Automatic supported migration | AUTOMATED / SOURCE EVIDENCE | CompatibleMigrationPreservesOriginalAndRenamesIdentity verifies a registered migration, exact original preservation, accepted readback and saved renamed identity. |
| A045 — One protected Default | AUTOMATED / SOURCE EVIDENCE | A045_A048_PartialPresetStagesWithoutEffects; Default GUID protection in preset operations. |
| A046 — No artificial preset count | AUTOMATED / SOURCE EVIDENCE | LargeLibraryIsPagedWithoutACountLimit: 1001 files and a bounded 50-item page. |
| A047 — Partial selection snapshot | AUTOMATED / SOURCE EVIDENCE | Preset masks store explicit identity sets; partial preset test. UI category state is synchronized. |
| A048 — Preset load stages only | AUTOMATED / SOURCE EVIDENCE | A045_A048_PartialPresetStagesWithoutEffects. |
| A049 - Applied versus pending source | AUTOMATED; PARTIAL MATRIX | A049_PresetCaptureSeparatesDeferredPendingAndAppliedValues verifies immediate, deferred, pending and withdrawn/unknown states with no early effects. Risky-trial exclusions and failed states have separate coordinator coverage; the entire combined UI matrix remains unverified. |
| A050 — Preset names and identity | AUTOMATED / SOURCE EVIDENCE | A050_A052_PresetIdentityAndDeleteScope; ImportUsesValidatedFileNameWhenNoReplacementIsEntered. |
| A051 — Import and export | AUTOMATED / SOURCE EVIDENCE | ImportUsesValidatedFileNameWhenNoReplacementIsEntered; PresetSelectionFingerprintGuardsEveryExistingFileAction; NativeFileDialogStructureHasCorrectWindowsSize. Actual OS dialog interaction waived. |
| A052 — Delete scope | AUTOMATED / SOURCE EVIDENCE | A050_A052_PresetIdentityAndDeleteScope; DeletedPresetBytesRemainRecoverable. |
| A053 — Preset dependency checking | IMPLEMENTED; PARTIAL EVIDENCE | The shared candidate validator revalidates staged preset contents and dependencies; separate UI partial-preset dependency matrix not executed. |
| A054 — Two views, one draft | AUTOMATED / SOURCE EVIDENCE | TwoViewsHydrateSilentlyAndShareOneDraft. |
| A055 — Silent hydration | AUTOMATED / SOURCE EVIDENCE | TwoViewsHydrateSilentlyAndShareOneDraft. |
| A056 — Early-apply listener detection | IMPLEMENTED; PARTIAL EVIDENCE | UiSettingsBuildValidation rejects legacy/game-action channels on Setting controls; no automatic effect listener is created. |
| A057 — All required control renderers | AUTOMATED / SOURCE EVIDENCE | Typed shared renderers, numeric slider/text, InputBinding and custom Resources renderer registration compile. Native renderer interaction waived. |
| A058 — Dirty exit choices | AUTOMATED / SOURCE EVIDENCE | DismissRequestPreservesCallerUntilDecision; explicit RequestQuit uses the same dirty-exit decision. Native close/quit matrix waived. |
| A059 — Modal editing and navigation | AUTOMATED / SOURCE EVIDENCE | Existing navigator regressions and presenter disposal tests; native modal focus checks waived. |
| A060 — Missing presenter | AUTOMATED / SOURCE EVIDENCE | RiskyApplyWithoutPresenterHasNoEffect; DetachedPresenterIsNotReady; DisplayDismissalNeverMeansKeep. |
| A061 — Invalid choice presentation | AUTOMATED / SOURCE EVIDENCE | Binding retains unavailable/invalid values with explanations; normalizes neither choice nor numeric proposal. Native rendering waived. |
| A062 — Existing UI preservation | AUTOMATED / SOURCE EVIDENCE | Existing menu/draft/Appearance regression suite; no old demo or menu asset was adopted. |
| A063 — Opening editor is read-only | AUTOMATED / SOURCE EVIDENCE | PrimaryMenuIsTruthfulAndReadOnly; LifecycleWaitsForGodAndLeavesProjectContentUnchanged. |
| A064 — Draft creation and cancellation | IMPLEMENTED; PARTIAL EVIDENCE | Existing draft creation/cancellation regressions; Settings Prepare/Discard stays in memory until explicit creation. |
| A065 — Undo and asset persistence | AUTOMATED / SOURCE EVIDENCE | Unity Undo and targeted asset writes in SettingsWindow; full native Undo/Redo authoring workflow waived. |
| A066 — Shared Editor theme | AUTOMATED / SOURCE EVIDENCE | Shared ForgeEditorTheme and ForgeThemedEditor adoption; native theme/scaling matrix waived. |
| A067 — Build validation | AUTOMATED / SOURCE EVIDENCE | RequiredAdapterNeedsConnectedHostSource; coherent display field construction; definition/rule/renderer build checks. |
| A068 — Authored defaults export | AUTOMATED / SOURCE EVIDENCE | Serialized authoring definition and applied receiver included in Windows player; runtime XML remains outside Assets. |
| A069 — Assembly separation | AUTOMATED / SOURCE EVIDENCE | God-only, UI-without-Settings and Settings-without-UI/Audio/Diagnostics/URP fixtures. |
| A070 — Workspace boundaries | AUTOMATED / SOURCE EVIDENCE | Protected-file comparison: 190 of 196 original hashes match; six independent live edits retained. No whole-workspace unchanged claim. |
| A071 — Navigation without changing simulation | AUTOMATED / SOURCE EVIDENCE | Settings never changes Time.timeScale; player navigation visual interaction waived. |
| A072 — Shared input suspension | AUTOMATED / SOURCE EVIDENCE | ApplyDoesNotReleaseAnotherInputOwner; existing God suspension tests. Physical console/gameplay overlap waived. |
| A073 - View disposal | AUTOMATED / SOURCE EVIDENCE | Shared binding/provider membership/disposal tests; DisposingSettingsBeneathAnotherPopupPreservesTheOtherOwner verifies hidden view removal and reconnection. Full native-panel PlayMode suite passes after isolating the fixture EventSystem owner; physical input remains unverified. |
| A074 — Keyboard and mouse navigation | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A075 — Gamepad support evidence | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A076 — Rebinding is pending | AUTOMATED / SOURCE EVIDENCE | StageThenApplyChangesRuntimeCloneOnly; pending capture implementation. Physical capture waived. |
| A077 — Capture cancellation | AUTOMATED / SOURCE EVIDENCE | CancelCaptureHasNoEffect; device disconnect/timeout/Escape cleanup implemented. Physical device tests waived. |
| A078 — Stable binding IDs | IMPLEMENTED; PARTIAL EVIDENCE | GUID-encoded input values and stable lookup; source-clone tests. Full saved reorder/missing-binding fixture not separately executed. |
| A079 — Contexts, composites and chords | AUTOMATED / SOURCE EVIDENCE | ModifierConflictUsesWholeChord; SuspendedCoactiveMapsStillRejectDuplicates; DuplicateBindingBlocksApply. |
| A080 — Recovery menu controls | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A081 — Actual adapter readback | AUTOMATED / SOURCE EVIDENCE | Real camera, URP clone and Volume readback tests; Windows applied receiver sample. Other hardware effects waived, not certified. |
| A082 - Availability and defaults | AUTOMATED / SOURCE EVIDENCE | A007_ProviderWithdrawalPreservesInertValues; TwoDimensionalRendererReportsShadowUnavailable; OpenScreenTracksProviderMembershipWithoutReopening also verifies category addition/removal with no staged hydration. |
| A083 — Supported activation timing | AUTOMATED / SOURCE EVIDENCE | Runtime timing/group validation and build preflight; explicit unsupported boundaries are rejected. |
| A084 — Explicit scene/run events | AUTOMATED / SOURCE EVIDENCE | A033_A084_DeferredValuesNeedExplicitBoundary; SettingsActivationConnection exposes successful lifecycle hooks. |
| A085 — Timeout and late callback | AUTOMATED / SOURCE EVIDENCE | NonCooperativeAdapterIsBoundedAndLateEffectRestored; LateGroupRestoresEveryMemberBeforeUnblocking. |
| A086 — Provider loss during apply | AUTOMATED / SOURCE EVIDENCE | LostGroupCannotCommitOrInvokeStoppedOwner; ProviderWithdrawalDuringConsentRestoresCapturedOwner. |
| A087 — Display transition verification | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A088 — Unscaled real-time clock | AUTOMATED / SOURCE EVIDENCE | Real-time clock Play Mode test passed; native frozen/focus scenarios waived. |
| A089 — Focus loss | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A090 — Presenter loss during trial | AUTOMATED / SOURCE EVIDENCE | DisplayDismissalNeverMeansKeep; provider-loss/consent tests. Physical host/display trial waived. |
| A091 — Monitor/feature changes | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A092 — Safe-start preservation | AUTOMATED / SOURCE EVIDENCE | SafeStartPreservesSavedBindingWithoutActivatingIt; native safe-start display transition waived. |
| A093 — Safe-start limitation | AUTOMATED / SOURCE EVIDENCE | Authoring.md documents pre-initialization/graphics-device limitation and no OS/driver repair. |
| A094 — Display compound ownership | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A095 — Secure XML | AUTOMATED / SOURCE EVIDENCE | A095_DtdIsRejected. |
| A096 — Bounded untrusted input | AUTOMATED / SOURCE EVIDENCE | A096_A097_A101_UnsafeDocumentsAreRejected; bounded file reads and codec limits. |
| A097 — Path containment | AUTOMATED / SOURCE EVIDENCE | Traversal tests; WindowsReservedNamesAreRejected. Junction privilege coverage remains among inherited platform skips. |
| A098 — Single writer | AUTOMATED / SOURCE EVIDENCE | A098_SecondWriterIsReadOnly uses distinct handles; SeparateProcessWriterLeasePreventsMutation additionally verifies a separate Windows process and reacquisition after release. |
| A099 — Known external drift before save | AUTOMATED / SOURCE EVIDENCE | A099_ExternalDriftBlocksSave; stale preset and external-review fingerprints. |
| A100 — Final replacement race | AUTOMATED / SOURCE EVIDENCE | FinalPromotionRacePreservesActuallyReplacedBytes: deterministic injection after final precheck and actual Windows File.Replace. |
| A101 — Unknown and future data | AUTOMATED / SOURCE EVIDENCE | A035_A101_UnknownDataAndCommentsRoundTrip; A096_A097_A101_UnsafeDocumentsAreRejected. |
| A102 — Large preset library | AUTOMATED / SOURCE EVIDENCE | LargeLibraryIsPagedWithoutACountLimit measures retained memory for a 1001-file library; result is in XML test output. |
| A103 — Stripping and serialization | AUTOMATED / SOURCE EVIDENCE | Windows Mono and IL2CPP Medium stripping builds; authored receiver/sample plus separate-process persistence. |
| A104 — Idle and mutation costs | IMPLEMENTED; PARTIAL EVIDENCE | Runtime host is interval-driven with no scene search. Large-library retained-memory measurement exists; a whole-game idle allocation profile is not claimed. |
| A105 — Visual evidence | DESKTOP CHECK WAIVED | Requires native desktop, display or physical input control and was excluded at the user's request. |
| A106 — Watch coalescing and own writes | AUTOMATED / SOURCE EVIDENCE | Stable fingerprint/debounce tests; own saved fingerprint short-circuits notifications. |
| A107 — External partial write | AUTOMATED / SOURCE EVIDENCE | ExternalPartialWriteWaitsForStableValidBytes. |
| A108 — Watcher loss/rescan | AUTOMATED / SOURCE EVIDENCE | MissingWatcherFallsBackToBoundedAllocationFreePolling verifies unavailable native watcher recovery and zero idle check allocations; forced OS buffer overflow is not separately exercised. |
| A109 — Non-overlapping three-way merge | AUTOMATED / SOURCE EVIDENCE | A109_A110_ThreeWayMergeDoesNotReplaceWholeState. |
| A110 — Overlapping merge choices | AUTOMATED / SOURCE EVIDENCE | ExternalMergeRequiresChoiceAndStagesOnly; A109_A110_ThreeWayMergeDoesNotReplaceWholeState. |
| A111 — Reset/deletion merge semantics | AUTOMATED / SOURCE EVIDENCE | A111_DeletionIsAnExplicitResetConflict; preset selection fingerprints reject deletion/change races. |
| A112 — Postponed external review | AUTOMATED / SOURCE EVIDENCE | ExternalReviewRejectsStaleDisk; A099_ExternalDriftBlocksSave. |
| A113 — Sound optional contract | AUTOMATED / SOURCE EVIDENCE | Settings-only and UI-only compile matrix; FakeSoundProviderOnlyReceivesAcceptedValues. Audio source remains separate. |
| A114 - Real audio effect | NATIVE BACKEND IMPLEMENTED; PARTIAL ACCEPTANCE | Audio 0.3.0 supplies actual FMOD VCA base-gain read/apply/restore and a single Settings persistence authority. Native backend and combined fixture evidence is recorded in current Validation/SoundIntegration; audible output, devices and physical UI acceptance remain unverified. |
| A115 - Audio coverage honesty | SOURCE / BACKEND EVIDENCE | SoundIntegration.md lists the six real Audio 0.3.0 VCA adapters and distinguishes base gain from snapshot-modulated output. Voice, devices and other unsupported owner features remain explicit gaps. |
| A116 — Quantum Console policy | AUTOMATED / SOURCE EVIDENCE | Read-only bounded Quantum Console developer commands and optional ForgeLog path compile in the licensed fixture; interactive console execution waived. |

## Release interpretation

Automated suites and players validate the declared exercised configuration. Rows marked partial evidence remain verification limitations, not hardware excuses or invented passes. Conditional owner gates are recorded separately in CatalogueCoverage.md. Publication, immutable catalogue pins and live-project installation have not occurred. A native-certified stable release is not claimed.
