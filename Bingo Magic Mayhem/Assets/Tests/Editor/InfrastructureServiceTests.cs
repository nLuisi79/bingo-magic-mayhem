using System;
using System.Collections.Generic;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class InfrastructureServiceTests
{
    private readonly List<string> temporaryRoots = new List<string>();
    private readonly List<string> legacyPrefixes = new List<string>();

    [TearDown]
    public void TearDown()
    {
        foreach (string root in temporaryRoots)
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }

        temporaryRoots.Clear();

        foreach (string prefix in legacyPrefixes)
        {
            PlayerPrefs.DeleteKey(prefix + "AvatarId");
            PlayerPrefs.DeleteKey(prefix + "DisplayName");
            PlayerPrefs.DeleteKey(prefix + "FrameId");
            PlayerPrefs.DeleteKey(prefix + "DauberId");
            PlayerPrefs.DeleteKey(prefix + "SoundEnabled");
            PlayerPrefs.DeleteKey(prefix + "NotificationsEnabled");
        }

        PlayerPrefs.Save();
        legacyPrefixes.Clear();
    }

    [Test]
    public void DurableState_RoundTripsAndRecoversLastKnownGoodBackup()
    {
        string root = CreateTemporaryRoot();
        JsonFileDurableStateStore store = new JsonFileDurableStateStore(root);
        store.Save("profile", new TestState { Count = 1, Label = "first" });
        store.Save("profile", new TestState { Count = 2, Label = "second" });

        File.WriteAllText(Path.Combine(root, "profile.snapshot.json"), "malformed");

        Assert.That(store.TryLoad("profile", out TestState recovered), Is.True);
        Assert.That(recovered.Count, Is.EqualTo(1));
        Assert.That(recovered.Label, Is.EqualTo("first"));
    }

    [Test]
    public void ActionJournal_AppendsTransitionsAndContinuesMonotonicSequence()
    {
        string path = Path.Combine(CreateTemporaryRoot(), "actions.jsonl");
        JsonLinesActionJournal journal = new JsonLinesActionJournal(path);
        ActionJournalRecord action = journal.RecordAction("guest_1", "daily_bonus", "claim", idempotencyKey: "claim_day_1");
        ActionJournalRecord transition = journal.RecordStatus(
            action.ActionId,
            "guest_1",
            "daily_bonus",
            "claim",
            JournalActionStatus.AppliedLocal);

        JsonLinesActionJournal reopened = new JsonLinesActionJournal(path);
        ActionJournalRecord next = reopened.RecordAction("guest_1", "settings", "changed");
        IReadOnlyList<ActionJournalRecord> records = reopened.ReadAll();

        Assert.That(action.Sequence, Is.EqualTo(1));
        Assert.That(transition.Sequence, Is.EqualTo(2));
        Assert.That(transition.RecordKind, Is.EqualTo(JournalRecordKind.StatusTransition));
        Assert.That(next.Sequence, Is.EqualTo(3));
        Assert.That(records.Count, Is.EqualTo(3));
    }

    [Test]
    public void IdentityFacade_ReusesStableLocalGuestId()
    {
        string root = CreateTemporaryRoot();
        JsonFileDurableStateStore store = new JsonFileDurableStateStore(root);
        LocalIdentityFacade firstFacade = new LocalIdentityFacade(store);
        IdentitySession first = firstFacade.InitializeAsync().GetAwaiter().GetResult();

        LocalIdentityFacade secondFacade = new LocalIdentityFacade(store);
        IdentitySession second = secondFacade.InitializeAsync().GetAwaiter().GetResult();

        Assert.That(first.PlayerId, Does.StartWith("guest_"));
        Assert.That(second.PlayerId, Is.EqualTo(first.PlayerId));
        Assert.That(second.IsCloudAuthenticated, Is.False);
    }

    [Test]
    public void IdentitySafety_LocalGuestRemainsBlockedForCloudAuthUpgrade()
    {
        string root = CreateTemporaryRoot();
        JsonFileDurableStateStore store = new JsonFileDurableStateStore(root);
        LocalIdentityFacade identity = new LocalIdentityFacade(store);
        identity.InitializeAsync().GetAwaiter().GetResult();
        RemoteConfigSafetySnapshot remoteConfigSafety =
            RemoteConfigSafetyDiagnostics.Capture(new LocalRemoteConfigFacade(RemoteConfigSafetyDiagnostics.CreateLocalSafetyDefaults()));

        IdentitySafetySnapshot safety = IdentitySafetyDiagnostics.Capture(identity, remoteConfigSafety);

        Assert.That(safety.PolicyVersion, Is.EqualTo("identity_safety_v0.1"));
        Assert.That(safety.Provider, Is.EqualTo("local_guest"));
        Assert.That(safety.IsCloudAuthenticated, Is.False);
        Assert.That(safety.AllowsCloudSignIn, Is.False);
        Assert.That(safety.AllowsAccountLink, Is.False);
        Assert.That(safety.AllowsRecovery, Is.False);
        Assert.That(safety.RemoteFlagsRequestLiveAuth, Is.False);
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Local guest identity" && check.Status == BackendPreflightStatus.Pass));
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Account linking" && check.Status == BackendPreflightStatus.Blocked));
    }

    [Test]
    public void IdentitySafety_RemoteFlagsCannotBypassLocalGuestBlockers()
    {
        string root = CreateTemporaryRoot();
        JsonFileDurableStateStore store = new JsonFileDurableStateStore(root);
        LocalIdentityFacade identity = new LocalIdentityFacade(store);
        identity.InitializeAsync().GetAwaiter().GetResult();
        RemoteConfigSafetySnapshot remoteConfigSafety = RemoteConfigSafetyDiagnostics.Capture(
            new LocalRemoteConfigFacade(new[]
            {
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.UgsAdaptersEnabledKey, "true"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.CloudProfileSyncEnabledKey, "true"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.JournalUploadEnabledKey, "true"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.AnalyticsUploadEnabledKey, "true"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.DiagnosticsExportEnabledKey, "true")
            }));

        IdentitySafetySnapshot safety = IdentitySafetyDiagnostics.Capture(identity, remoteConfigSafety);

        Assert.That(safety.RemoteFlagsRequestLiveAuth, Is.True);
        Assert.That(safety.LiveRuntimeChangeAllowed, Is.False);
        Assert.That(safety.AllowsCloudSignIn, Is.False);
        Assert.That(safety.AllowsAccountLink, Is.False);
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Remote Config bypass" && check.Status == BackendPreflightStatus.Blocked));
    }

    [Test]
    public void RemoteConfig_ParsesTypedDefaultsAndUsesFallbacks()
    {
        LocalRemoteConfigFacade config = new LocalRemoteConfigFacade(new[]
        {
            new RemoteConfigEntry("test.integer", "12"),
            new RemoteConfigEntry("test.float", "2.5"),
            new RemoteConfigEntry("test.enabled", "true")
        });

        Assert.That(config.GetInt("test.integer"), Is.EqualTo(12));
        Assert.That(config.GetFloat("test.float"), Is.EqualTo(2.5f));
        Assert.That(config.GetBool("test.enabled"), Is.True);
        Assert.That(config.GetInt("missing", 7), Is.EqualTo(7));
    }

    [Test]
    public void RemoteConfigSafety_DefaultsKeepLiveInfrastructureDisabled()
    {
        LocalRemoteConfigFacade config = new LocalRemoteConfigFacade(RemoteConfigSafetyDiagnostics.CreateLocalSafetyDefaults());

        RemoteConfigSafetySnapshot safety = RemoteConfigSafetyDiagnostics.Capture(config);

        Assert.That(safety.PolicyVersion, Is.EqualTo("infra_remote_config_safety_v0.1"));
        Assert.That(safety.UgsAdaptersEnabled, Is.False);
        Assert.That(safety.CloudProfileSyncEnabled, Is.False);
        Assert.That(safety.JournalUploadEnabled, Is.False);
        Assert.That(safety.AnalyticsUploadEnabled, Is.False);
        Assert.That(safety.DiagnosticsExportEnabled, Is.True);
        Assert.That(safety.LiveRuntimeChangeAllowed, Is.False);
        Assert.That(safety.MissingRequiredKeyCount, Is.EqualTo(0));
        Assert.That(safety.UnknownKeyCount, Is.EqualTo(0));
        Assert.That(safety.RiskyEnabledKeyCount, Is.EqualTo(0));
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Risky enable flags" && check.Status == BackendPreflightStatus.Pass));
    }

    [Test]
    public void RemoteConfigSafety_FlagsRiskyAndUnknownKeysWithoutEnablingRuntime()
    {
        LocalRemoteConfigFacade config = new LocalRemoteConfigFacade(new[]
        {
            new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.UgsAdaptersEnabledKey, "true"),
            new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.CloudProfileSyncEnabledKey, "true"),
            new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.JournalUploadEnabledKey, "true"),
            new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.AnalyticsUploadEnabledKey, "true"),
            new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.DiagnosticsExportEnabledKey, "false"),
            new RemoteConfigEntry("economy.hidden_tuning", "999")
        });

        RemoteConfigSafetySnapshot safety = RemoteConfigSafetyDiagnostics.Capture(config);

        Assert.That(safety.UgsAdaptersEnabled, Is.True);
        Assert.That(safety.CloudProfileSyncEnabled, Is.True);
        Assert.That(safety.JournalUploadEnabled, Is.True);
        Assert.That(safety.AnalyticsUploadEnabled, Is.True);
        Assert.That(safety.DiagnosticsExportEnabled, Is.False);
        Assert.That(safety.LiveRuntimeChangeAllowed, Is.False);
        Assert.That(safety.RiskyEnabledKeyCount, Is.EqualTo(4));
        Assert.That(safety.UnknownKeyCount, Is.EqualTo(1));
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Risky enable flags" && check.Status == BackendPreflightStatus.Blocked));
        Assert.That(safety.Entries, Has.Some.Matches<RemoteConfigSafetyEntry>(entry =>
            entry.Key == "economy.hidden_tuning" && entry.IsKnownInfrastructureKey == false));
    }

    [Test]
    public void Diagnostics_ReportsRemoteConfigSafetyDefaults()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.RemoteConfigSafety, Is.Not.Null);
        Assert.That(diagnostics.RemoteConfigSafety.MissingRequiredKeyCount, Is.EqualTo(0));
        Assert.That(diagnostics.RemoteConfigSafety.RiskyEnabledKeyCount, Is.EqualTo(0));
        Assert.That(diagnostics.RemoteConfigSafety.UgsAdaptersEnabled, Is.False);
        Assert.That(diagnostics.RemoteConfigSafety.CloudProfileSyncEnabled, Is.False);
        Assert.That(diagnostics.RemoteConfigSafety.JournalUploadEnabled, Is.False);
        Assert.That(diagnostics.RemoteConfigSafety.AnalyticsUploadEnabled, Is.False);
    }

    [Test]
    public void Composition_DefaultsToLocalFirstProviders()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        Assert.That(services.Composition.DesiredIdentityProvider, Is.EqualTo("local_guest"));
        Assert.That(services.Composition.ActiveIdentityProvider, Is.EqualTo("local_guest"));
        Assert.That(services.Composition.DesiredAnalyticsProvider, Is.EqualTo("local_journal"));
        Assert.That(services.Composition.ActiveAnalyticsProvider, Is.EqualTo("local_journal"));
        Assert.That(services.Composition.DesiredProfileCloudSyncProvider, Is.EqualTo("disabled_local"));
        Assert.That(services.Composition.ActiveProfileCloudSyncProvider, Is.EqualTo("disabled_local"));
        Assert.That(services.Composition.UsesLocalFallback, Is.False);
    }

    [Test]
    public void ProviderFactory_BuildsLocalDefaultProviders()
    {
        string root = CreateTemporaryRoot();
        JsonFileDurableStateStore durableState = new JsonFileDurableStateStore(Path.Combine(root, "state"));
        JsonLinesActionJournal actionJournal = new JsonLinesActionJournal(Path.Combine(root, "journal", "actions.jsonl"));

        InfrastructureProviderSet providers = InfrastructureProviderFactory.Create(durableState, actionJournal);

        Assert.That(providers.Composition.DesiredIdentityProvider, Is.EqualTo("local_guest"));
        Assert.That(providers.Composition.ActiveIdentityProvider, Is.EqualTo("local_guest"));
        Assert.That(providers.Identity, Is.TypeOf<LocalIdentityFacade>());
        Assert.That(providers.Analytics, Is.TypeOf<LocalAnalyticsFacade>());
        Assert.That(providers.ProfileCloudSync, Is.TypeOf<DisabledProfileSettingsCloudSync>());
    }

    [Test]
    public void ProviderFactory_RequestedUgsProvidersStillResolveThroughSingleFallbackSeam()
    {
        string root = CreateTemporaryRoot();
        JsonFileDurableStateStore durableState = new JsonFileDurableStateStore(Path.Combine(root, "state"));
        JsonLinesActionJournal actionJournal = new JsonLinesActionJournal(Path.Combine(root, "journal", "actions.jsonl"));

        InfrastructureProviderSet providers = InfrastructureProviderFactory.Create(
            durableState,
            actionJournal,
            new InfrastructureCompositionOptions
            {
                Identity = IdentityProviderPreference.UgsAnonymous,
                Analytics = AnalyticsProviderPreference.UgsAnalytics,
                ProfileCloudSync = ProfileCloudSyncPreference.UgsCloudSave
            });

        Assert.That(providers.Composition.UsesLocalFallback, Is.True);
        Assert.That(providers.Composition.ActiveIdentityProvider, Is.EqualTo("local_guest"));
        Assert.That(providers.Composition.ActiveAnalyticsProvider, Is.EqualTo("local_journal"));
        Assert.That(providers.Composition.ActiveProfileCloudSyncProvider, Is.EqualTo("disabled_local"));
        Assert.That(providers.Composition.FallbackReason, Is.Not.Empty);
    }

    [Test]
    public void Composition_RequestedUgsProvidersFallbackToLocalWhenCompileGateIsAbsent()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateConfigured(
            compositionOptions: new InfrastructureCompositionOptions
            {
                Identity = IdentityProviderPreference.UgsAnonymous,
                Analytics = AnalyticsProviderPreference.UgsAnalytics,
                ProfileCloudSync = ProfileCloudSyncPreference.UgsCloudSave
            },
            storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        Assert.That(services.Composition.DesiredIdentityProvider, Is.EqualTo("ugs_anonymous"));
        Assert.That(services.Composition.ActiveIdentityProvider, Is.EqualTo("local_guest"));
        Assert.That(services.Composition.DesiredAnalyticsProvider, Is.EqualTo("ugs_analytics"));
        Assert.That(services.Composition.ActiveAnalyticsProvider, Is.EqualTo("local_journal"));
        Assert.That(services.Composition.DesiredProfileCloudSyncProvider, Is.EqualTo("ugs_cloud_save"));
        Assert.That(services.Composition.ActiveProfileCloudSyncProvider, Is.EqualTo("disabled_local"));
        Assert.That(services.Composition.UsesLocalFallback, Is.True);
        Assert.That(services.Composition.FallbackReason, Does.Contain("compile gate is absent"));
    }

    [Test]
    public void Diagnostics_ReportsIdentitySafetyDefaults()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.IdentitySafety, Is.Not.Null);
        Assert.That(diagnostics.IdentitySafety.Provider, Is.EqualTo("local_guest"));
        Assert.That(diagnostics.IdentitySafety.IsCloudAuthenticated, Is.False);
        Assert.That(diagnostics.IdentitySafety.AllowsCloudSignIn, Is.False);
        Assert.That(diagnostics.IdentitySafety.AllowsAccountLink, Is.False);
        Assert.That(diagnostics.IdentitySafety.AllowsRecovery, Is.False);
    }

    [Test]
    public void Diagnostics_ReportsDesiredVsActiveInfrastructureComposition()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateConfigured(
            compositionOptions: new InfrastructureCompositionOptions
            {
                Identity = IdentityProviderPreference.UgsAnonymous,
                Analytics = AnalyticsProviderPreference.UgsAnalytics
            },
            storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.Composition, Is.Not.Null);
        Assert.That(diagnostics.Composition.DesiredIdentityProvider, Is.EqualTo("ugs_anonymous"));
        Assert.That(diagnostics.Composition.ActiveIdentityProvider, Is.EqualTo("local_guest"));
        Assert.That(diagnostics.Composition.DesiredAnalyticsProvider, Is.EqualTo("ugs_analytics"));
        Assert.That(diagnostics.Composition.ActiveAnalyticsProvider, Is.EqualTo("local_journal"));
        Assert.That(diagnostics.Composition.UsesLocalFallback, Is.True);
    }

    [Test]
    public void ExportSafety_DefaultsToLocalPayloadFreeFilesOnly()
    {
        DiagnosticsExportSafetySnapshot safety = ExportSafetyDiagnostics.Capture(
            RemoteConfigSafetyDiagnostics.Capture(new LocalRemoteConfigFacade(RemoteConfigSafetyDiagnostics.CreateLocalSafetyDefaults())),
            new JournalRetentionPolicySnapshot());

        Assert.That(safety.PolicyVersion, Is.EqualTo("diagnostics_export_safety_v0.1"));
        Assert.That(safety.LocalFileExportEnabled, Is.True);
        Assert.That(safety.PayloadFreeOnly, Is.True);
        Assert.That(safety.ExternalShareEnabled, Is.False);
        Assert.That(safety.InAppShareEnabled, Is.False);
        Assert.That(safety.ClipboardCopyEnabled, Is.False);
        Assert.That(safety.RemoteConfigRequestsExportEnabled, Is.True);
        Assert.That(safety.RemoteConfigCanDisableLocalExport, Is.False);
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "External share flow" && check.Status == BackendPreflightStatus.Blocked));
    }

    [Test]
    public void ExportSafety_RemoteConfigCannotSilentlyDisableLocalSupportExport()
    {
        DiagnosticsExportSafetySnapshot safety = ExportSafetyDiagnostics.Capture(
            RemoteConfigSafetyDiagnostics.Capture(new LocalRemoteConfigFacade(new[]
            {
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.UgsAdaptersEnabledKey, "false"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.CloudProfileSyncEnabledKey, "false"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.JournalUploadEnabledKey, "false"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.AnalyticsUploadEnabledKey, "false"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.DiagnosticsExportEnabledKey, "false")
            })),
            new JournalRetentionPolicySnapshot());

        Assert.That(safety.LocalFileExportEnabled, Is.True);
        Assert.That(safety.RemoteConfigRequestsExportEnabled, Is.False);
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Remote Config authority" && check.Status == BackendPreflightStatus.Warning));
    }

    [Test]
    public void AnalyticsSafety_DefaultsKeepUploadBlocked()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.AnalyticsSafety, Is.Not.Null);
        Assert.That(diagnostics.AnalyticsSafety.PolicyVersion, Is.EqualTo("analytics_safety_v0.1"));
        Assert.That(diagnostics.AnalyticsSafety.LiveUploadEnabled, Is.False);
        Assert.That(diagnostics.AnalyticsSafety.AllowsRuntimeUpload, Is.False);
        Assert.That(diagnostics.AnalyticsSafety.RemoteFlagsRequestUpload, Is.False);
        Assert.That(diagnostics.AnalyticsSafety.AllowlistedAnalyticsRecordCount, Is.GreaterThanOrEqualTo(1));
        Assert.That(diagnostics.AnalyticsSafety.BlockedAnalyticsRecordCount, Is.EqualTo(0));
    }

    [Test]
    public void AnalyticsSafety_AllowlistsFirstPrototypeFeatureEvents()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        services.Analytics.Track(PrototypeAnalyticsEvents.RoomEntered, "{\"RoomIndex\":1}");
        services.Analytics.Track(PrototypeAnalyticsEvents.RoundStarted, "{\"EntryCost\":100}");
        services.Analytics.Track(PrototypeAnalyticsEvents.BingoClaimed, "{\"ClaimedCount\":1}");
        services.Analytics.Track(PrototypeAnalyticsEvents.RoundCompleted, "{\"Reason\":\"test\"}");
        services.Analytics.Track(PrototypeAnalyticsEvents.DailyBonusClaimed, "{\"StreakDay\":1}");
        services.Analytics.Track(PrototypeAnalyticsEvents.DailySpinClaimed, "{\"RewardIndex\":2}");
        services.Analytics.Track(PrototypeAnalyticsEvents.InboxItemClaimed, "{\"Category\":\"Gifts\"}");
        services.Analytics.Track(PrototypeAnalyticsEvents.InboxMessageRead, "{\"Category\":\"Messages\"}");
        services.Analytics.Track(PrototypeAnalyticsEvents.InboxCategoryCleared, "{\"Category\":\"Cards\"}");

        AnalyticsSafetySnapshot safety = AnalyticsSafetyDiagnostics.Capture(
            services.ActionJournal.ReadAll(),
            RemoteConfigSafetyDiagnostics.Capture(new LocalRemoteConfigFacade(RemoteConfigSafetyDiagnostics.CreateLocalSafetyDefaults())));

        Assert.That(safety.TotalAnalyticsRecordCount, Is.GreaterThanOrEqualTo(10));
        Assert.That(safety.AllowlistedAnalyticsRecordCount, Is.EqualTo(safety.TotalAnalyticsRecordCount));
        Assert.That(safety.BlockedAnalyticsRecordCount, Is.EqualTo(0));
    }

    [Test]
    public void AnalyticsSafety_AllowlistsNormalizedRewardAndSocialContextEvents()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        services.Analytics.Track(PrototypeAnalyticsEvents.RoundRewardsCollected, "{\"Source\":\"round_rewards\",\"Mana\":250}");
        services.Analytics.Track(PrototypeAnalyticsEvents.RoomRestored, "{\"RoomIndex\":1,\"RestoreRewardMana\":1000}");
        services.Analytics.Track(PrototypeAnalyticsEvents.AlbumRewardClaimed, "{\"Album\":\"grimoire\",\"RewardScope\":\"entry\"}");
        services.Analytics.Track(PrototypeAnalyticsEvents.SocialFreebieRedeemed, "{\"Source\":\"Social Freebie\",\"Code\":\"social-spark\"}");
        services.Analytics.Track(PrototypeAnalyticsEvents.SocialHelpRequestSent, "{\"Context\":\"ingredient_help\",\"DailyLimit\":7}");
        services.Analytics.Track(PrototypeAnalyticsEvents.FriendManaSent, "{\"Amount\":10}");
        services.Analytics.Track(PrototypeAnalyticsEvents.FriendManaReceived, "{\"Amount\":10}");
        services.Analytics.Track(PrototypeAnalyticsEvents.CovenOrbsContributed, "{\"Contributed\":5}");
        services.Analytics.Track(PrototypeAnalyticsEvents.WildCardUsed, "{\"Album\":\"grimoire\",\"CardId\":\"card_1\"}");
        services.Analytics.Track(PrototypeAnalyticsEvents.CovenWishGiftSent, "{\"WishType\":\"ingredient\",\"ItemName\":\"Moonpetal\"}");
        services.Analytics.Track(PrototypeAnalyticsEvents.CovenEmporiumPurchase, "{\"OfferId\":\"coven_chest\",\"OrbCost\":12}");
        services.Analytics.Track(PrototypeAnalyticsEvents.JackpotCollected, "{\"CollectedMana\":500,\"ResetPot\":false}");

        AnalyticsSafetySnapshot safety = AnalyticsSafetyDiagnostics.Capture(
            services.ActionJournal.ReadAll(),
            RemoteConfigSafetyDiagnostics.Capture(new LocalRemoteConfigFacade(RemoteConfigSafetyDiagnostics.CreateLocalSafetyDefaults())));

        Assert.That(safety.AllowlistedAnalyticsRecordCount, Is.EqualTo(safety.TotalAnalyticsRecordCount));
        Assert.That(safety.BlockedAnalyticsRecordCount, Is.EqualTo(0));
    }

    [Test]
    public void AnalyticsSafety_FlagsNonAllowlistedEventsAsLocalOnly()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        services.Analytics.Track("custom_debug_marker", "{}");

        AnalyticsSafetySnapshot safety = AnalyticsSafetyDiagnostics.Capture(
            services.ActionJournal.ReadAll(),
            RemoteConfigSafetyDiagnostics.Capture(new LocalRemoteConfigFacade(RemoteConfigSafetyDiagnostics.CreateLocalSafetyDefaults())));

        Assert.That(safety.TotalAnalyticsRecordCount, Is.GreaterThanOrEqualTo(2));
        Assert.That(safety.BlockedAnalyticsRecordCount, Is.EqualTo(1));
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Event allowlist" && check.Status == BackendPreflightStatus.Warning));
    }

    [Test]
    public void AnalyticsCatalog_RejectsUnknownEvents()
    {
        Assert.That(PrototypeAnalyticsEvents.IsAllowlisted(PrototypeAnalyticsEvents.RoundCompleted), Is.True);
        Assert.That(PrototypeAnalyticsEvents.IsAllowlisted("custom_debug_marker"), Is.False);
    }

    [Test]
    public void AnalyticsPayloadFactory_BuildsRoomContextFromActivePrototypeRoom()
    {
        RealmContentCatalog.SetActivePrototypeRealm(0);
        RealmContentCatalog.SetActivePrototypeRoom(0);

        PrototypeRoomAnalyticsPayload payload = PrototypeAnalyticsPayloadFactory.BuildRoomContext(4, 25, false);

        Assert.That(payload.RealmIndex, Is.EqualTo(1));
        Assert.That(payload.RoomIndex, Is.EqualTo(1));
        Assert.That(payload.RoomName, Is.EqualTo(RealmContentCatalog.ActivePrototypeRoom.Name));
        Assert.That(payload.RoomMode, Is.EqualTo(RealmContentCatalog.ActivePrototypeRoom.ModeLabel));
        Assert.That(payload.SelectedCardCount, Is.EqualTo(4));
        Assert.That(payload.ManaBetPerCard, Is.EqualTo(25));
        Assert.That(payload.RoomRestored, Is.False);
    }

    [Test]
    public void AnalyticsPayloadFactory_BuildsInboxPayloadWithoutMessageBody()
    {
        PrototypeInboxItem item = PrototypeInboxItem.FromRewardGrant(
            PrototypeInboxCategory.Messages,
            "Message from Luna",
            "keep this out of analytics",
            new PrototypeRewardGrant("Inbox Message", 0, 5, 0, 0, new List<PrototypeRewardItem> { new PrototypeRewardItem("Single Sigil", 1) }),
            "Friends",
            null);

        PrototypeInboxAnalyticsPayload payload = PrototypeAnalyticsPayloadFactory.BuildInboxPayload(item, false);

        Assert.That(payload.Category, Is.EqualTo("Messages"));
        Assert.That(payload.ClaimAll, Is.False);
        Assert.That(payload.RewardSource, Is.EqualTo("Inbox Message"));
        Assert.That(payload.Crystals, Is.EqualTo(5));
        Assert.That(payload.ItemName, Is.EqualTo("Single Sigil"));
        string serialized = JsonUtility.ToJson(payload);
        Assert.That(serialized, Does.Not.Contain("keep this out of analytics"));
    }

    [Test]
    public void AnalyticsPayloadFactory_BuildsWildCardUsePayload()
    {
        GrimoireEntryDefinition entry = CardAlbumCatalog.GrimoireOneEntries[0];
        AlbumCardDefinition card = entry.Cards[0];

        string serialized = PrototypeAnalyticsPayloadFactory.CreateWildCardUsedJson(entry, card, 3);

        Assert.That(serialized, Does.Contain("\"Context\":\"grimoire_use_wild\""));
        Assert.That(serialized, Does.Contain("\"Album\":\"grimoire\""));
        Assert.That(serialized, Does.Contain($"\"EntryNumber\":{entry.EntryNumber}"));
        Assert.That(serialized, Does.Contain($"\"CardId\":\"{card.Id}\""));
        Assert.That(serialized, Does.Contain("\"RemainingWildCards\":3"));
    }

    [Test]
    public void AnalyticsPayloadFactory_BuildsJackpotCollectPayload()
    {
        string serialized = PrototypeAnalyticsPayloadFactory.CreateJackpotCollectedJson(1200, 3, true, 0);

        Assert.That(serialized, Does.Contain("\"Context\":\"jackpot_wheel_collect\""));
        Assert.That(serialized, Does.Contain("\"CollectedMana\":1200"));
        Assert.That(serialized, Does.Contain("\"SpinResultCount\":3"));
        Assert.That(serialized, Does.Contain("\"ResetPot\":true"));
        Assert.That(serialized, Does.Contain("\"PendingSpinsRemaining\":0"));
    }

    [Test]
    public void AnalyticsSafety_RemoteConfigCannotEnableUpload()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        AnalyticsSafetySnapshot safety = AnalyticsSafetyDiagnostics.Capture(
            services.ActionJournal.ReadAll(),
            RemoteConfigSafetyDiagnostics.Capture(new LocalRemoteConfigFacade(new[]
            {
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.UgsAdaptersEnabledKey, "false"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.CloudProfileSyncEnabledKey, "false"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.JournalUploadEnabledKey, "false"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.AnalyticsUploadEnabledKey, "true"),
                new RemoteConfigEntry(RemoteConfigSafetyDiagnostics.DiagnosticsExportEnabledKey, "true")
            })));

        Assert.That(safety.RemoteFlagsRequestUpload, Is.True);
        Assert.That(safety.LiveUploadEnabled, Is.False);
        Assert.That(safety.AllowsRuntimeUpload, Is.False);
        Assert.That(safety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Remote Config bypass" && check.Status == BackendPreflightStatus.Blocked));
    }

    [Test]
    public void Diagnostics_ReportsAllowlistedFeatureAnalyticsWithoutBlocking()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        services.Analytics.Track(PrototypeAnalyticsEvents.RoomEntered, "{\"RoomIndex\":1}");
        services.Analytics.Track(PrototypeAnalyticsEvents.DailyBonusClaimed, "{\"StreakDay\":3}");

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.AnalyticsSafety, Is.Not.Null);
        Assert.That(diagnostics.AnalyticsSafety.AllowlistedAnalyticsRecordCount, Is.GreaterThanOrEqualTo(3));
        Assert.That(diagnostics.AnalyticsSafety.BlockedAnalyticsRecordCount, Is.EqualTo(0));
        Assert.That(diagnostics.EventCounts, Has.Some.Matches<DiagnosticsEventCount>(entry =>
            entry.Event == "analytics/" + PrototypeAnalyticsEvents.RoomEntered && entry.Count == 1));
    }

    [Test]
    public void Diagnostics_ReportsNormalizedRewardAndSocialAnalyticsEventCounts()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        services.Analytics.Track(PrototypeAnalyticsEvents.AlbumRewardClaimed, "{\"Album\":\"grimoire\"}");
        services.Analytics.Track(PrototypeAnalyticsEvents.SocialFreebieRedeemed, "{\"Code\":\"social-spark\"}");

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.AnalyticsSafety.BlockedAnalyticsRecordCount, Is.EqualTo(0));
        Assert.That(diagnostics.EventCounts, Has.Some.Matches<DiagnosticsEventCount>(entry =>
            entry.Event == "analytics/" + PrototypeAnalyticsEvents.AlbumRewardClaimed && entry.Count == 1));
        Assert.That(diagnostics.EventCounts, Has.Some.Matches<DiagnosticsEventCount>(entry =>
            entry.Event == "analytics/" + PrototypeAnalyticsEvents.SocialFreebieRedeemed && entry.Count == 1));
    }

    [Test]
    public void ProfileSettings_MigratesCompatibilityStateAndResetsOnlyCosmetics()
    {
        string root = CreateTemporaryRoot();
        string prefix = "BMM.Tests." + Guid.NewGuid().ToString("N") + ".";
        legacyPrefixes.Add(prefix);
        PlayerPrefs.SetString(prefix + "AvatarId", "avatar_garden_seer");
        PlayerPrefs.SetInt(prefix + "SoundEnabled", 0);

        JsonFileDurableStateStore store = new JsonFileDurableStateStore(Path.Combine(root, "state"));
        JsonLinesActionJournal journal = new JsonLinesActionJournal(Path.Combine(root, "actions.jsonl"));
        LocalIdentityFacade identity = new LocalIdentityFacade(store);
        identity.InitializeAsync().GetAwaiter().GetResult();
        ProfileSettingsPersistence persistence = new ProfileSettingsPersistence(store, journal, identity, prefix);

        ProfileSettingsState migrated = persistence.Load();
        Assert.That(migrated.AvatarId, Is.EqualTo("avatar_garden_seer"));
        Assert.That(migrated.SoundEnabled, Is.False);
        Assert.That(migrated.BackgroundId, Is.EqualTo(ProfileSettingsState.DefaultBackgroundId));

        migrated.BackgroundId = "background_pink_stars";
        migrated.DauberId = "dauber_garden_bloom";
        migrated.DisplayName = "Garden Mage";
        persistence.Save(migrated, "dauber_selected");
        ProfileSettingsState reloaded = new ProfileSettingsPersistence(store, journal, identity, prefix).Load();
        Assert.That(reloaded.DauberId, Is.EqualTo("dauber_garden_bloom"));
        Assert.That(reloaded.BackgroundId, Is.EqualTo("background_pink_stars"));
        Assert.That(reloaded.DisplayName, Is.EqualTo("Garden Mage"));
        Assert.That(journal.ReadAll(), Has.None.Matches<ActionJournalRecord>(record =>
            record.PayloadJson.Contains("Garden Mage")));

        ProfileSettingsState reset = persistence.ResetProfileIdentityPreservingPreferences(reloaded);
        Assert.That(reset.DisplayName, Is.EqualTo(ProfileSettingsState.DefaultDisplayName));
        Assert.That(reset.AvatarId, Is.EqualTo(ProfileSettingsState.DefaultAvatarId));
        Assert.That(reset.DauberId, Is.EqualTo(ProfileSettingsState.DefaultDauberId));
        Assert.That(reset.SoundEnabled, Is.False);
    }

    [Test]
    public void DisplayNameValidator_UsesExplicitLocalBetaRules()
    {
        DisplayNameValidationResult valid = ProfileDisplayNameValidator.ValidateBeta("  Luna   Star-Caller  ");
        DisplayNameValidationResult invalid = ProfileDisplayNameValidator.ValidateBeta("Luna✨");

        Assert.That(valid.IsValid, Is.True);
        Assert.That(valid.NormalizedName, Is.EqualTo("Luna Star-Caller"));
        Assert.That(invalid.IsValid, Is.False);
    }

    [Test]
    public void ProfileSettings_VersionOneMigratesToDisplayNameSchema()
    {
        string root = CreateTemporaryRoot();
        LocalStateMigrationRegistry migrations = new LocalStateMigrationRegistry();
        migrations.RegisterState(ProfileSettingsPersistence.StateName, ProfileSettingsState.CurrentSchemaVersion);
        migrations.RegisterMigration(ProfileSettingsPersistence.StateName, 1, ProfileSettingsPersistence.MigrateV1ToV2);
        SnapshotEnvelopeForTest envelope = new SnapshotEnvelopeForTest
        {
            SchemaVersion = 1,
            StateSchemaVersion = 1,
            SavedAtUtc = DateTime.UtcNow.ToString("O"),
            PayloadJson = JsonUtility.ToJson(new LegacyProfileSettingsV1
            {
                SchemaVersion = 1,
                AvatarId = "avatar_sun_mage",
                FrameId = "frame_violet_gem",
                DauberId = "dauber_moon_drop",
                SoundEnabled = false,
                NotificationsEnabled = true
            })
        };
        File.WriteAllText(
            Path.Combine(root, ProfileSettingsPersistence.StateName + ".snapshot.json"),
            JsonUtility.ToJson(envelope));

        JsonFileDurableStateStore store = new JsonFileDurableStateStore(root, migrations);

        Assert.That(store.TryLoad(ProfileSettingsPersistence.StateName, out ProfileSettingsState migrated), Is.True);
        Assert.That(migrated.SchemaVersion, Is.EqualTo(2));
        Assert.That(migrated.DisplayName, Is.EqualTo(ProfileSettingsState.DefaultDisplayName));
        Assert.That(migrated.AvatarId, Is.EqualTo("avatar_sun_mage"));
        Assert.That(migrated.SoundEnabled, Is.False);
    }

    [Test]
    public void CompositionRoot_JournalsSnapshotRecovery()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        services.DurableState.Save("recovery_test", new TestState { Count = 1 });
        services.DurableState.Save("recovery_test", new TestState { Count = 2 });
        File.WriteAllText(Path.Combine(root, "state", "recovery_test.snapshot.json"), "malformed");

        Assert.That(services.DurableState.TryLoad("recovery_test", out TestState recovered), Is.True);
        Assert.That(recovered.Count, Is.EqualTo(1));
        Assert.That(services.ActionJournal.ReadAll(), Has.Some.Matches<ActionJournalRecord>(record =>
            record.Source == "persistence" && record.Type == "snapshot_recovered"));
    }

    [Test]
    public void DurableState_AppliesOrderedSchemaMigrationAndPersistsCurrentVersion()
    {
        string root = CreateTemporaryRoot();
        LocalStateMigrationRegistry migrations = new LocalStateMigrationRegistry();
        migrations.RegisterState("migrating", 2);
        migrations.RegisterMigration("migrating", 1, payload =>
        {
            LegacyStateV1 legacy = JsonUtility.FromJson<LegacyStateV1>(payload);
            return JsonUtility.ToJson(new MigratedStateV2
            {
                SchemaVersion = 2,
                Count = legacy.Count,
                Label = "migrated"
            });
        });

        SnapshotEnvelopeForTest envelope = new SnapshotEnvelopeForTest
        {
            SchemaVersion = 1,
            StateSchemaVersion = 1,
            SavedAtUtc = DateTime.UtcNow.ToString("O"),
            PayloadJson = JsonUtility.ToJson(new LegacyStateV1 { SchemaVersion = 1, Count = 9 })
        };
        File.WriteAllText(Path.Combine(root, "migrating.snapshot.json"), JsonUtility.ToJson(envelope));

        JsonFileDurableStateStore store = new JsonFileDurableStateStore(root, migrations);
        SnapshotMigrationInfo observedMigration = null;
        store.StateMigrated += migration => observedMigration = migration;

        Assert.That(store.TryLoad("migrating", out MigratedStateV2 migrated), Is.True);
        Assert.That(migrated.Count, Is.EqualTo(9));
        Assert.That(migrated.Label, Is.EqualTo("migrated"));
        Assert.That(observedMigration, Is.Not.Null);
        Assert.That(observedMigration.FromVersion, Is.EqualTo(1));
        Assert.That(observedMigration.ToVersion, Is.EqualTo(2));
        Assert.That(store.CaptureSnapshotDiagnostics(), Has.Some.Matches<SnapshotDiagnosticsEntry>(entry =>
            entry.StateName == "migrating" && entry.SchemaVersion == 2 && entry.Health == "healthy"));
    }

    [Test]
    public void DiagnosticsExport_RedactsIdentityAndOmitsJournalPayloads()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        string fullPlayerId = services.Identity.Current.PlayerId;
        services.ActionJournal.RecordAction(
            fullPlayerId,
            "test",
            "safe_event",
            "{\"secret\":\"never-export-this\"}",
            status: JournalActionStatus.AppliedLocal);

        string exportPath = services.Diagnostics.ExportSafeSummary();
        string export = File.ReadAllText(exportPath);

        Assert.That(File.Exists(exportPath), Is.True);
        Assert.That(export, Does.Not.Contain(fullPlayerId));
        Assert.That(export, Does.Not.Contain("never-export-this"));
        Assert.That(export, Does.Contain("test/safe_event"));
    }

    [Test]
    public void BackendPreflight_ReportsResolvedPackagesAndDisabledLiveAdapters()
    {
        BackendPreflightSnapshot preflight = UgsPreflightDiagnostics.Capture(ServiceEnvironment.Prototype);

        Assert.That(preflight.PackageState, Is.EqualTo("resolved_lockfile_cache"));
        Assert.That(preflight.AdapterDefine, Is.EqualTo("absent"));
        Assert.That(preflight.LiveCloudCallsEnabled, Is.False);
        Assert.That(preflight.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "UGS packages" && check.Status == BackendPreflightStatus.Pass));
        Assert.That(preflight.BlockedCount, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void UgsAdapterRuntimePolicy_DefaultsBlockAuthenticationAndAnalytics()
    {
        UgsAdapterRuntimePolicySnapshot policy = UgsAdapterRuntimePolicy.Capture(false);

        Assert.That(policy.PolicyVersion, Is.EqualTo("ugs_adapter_runtime_policy_v0.1"));
        Assert.That(policy.AdapterCompiled, Is.False);
        Assert.That(policy.AllowsAuthentication, Is.False);
        Assert.That(policy.AllowsAnalytics, Is.False);
        Assert.That(policy.AllowsCloudSave, Is.False);
        Assert.That(policy.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Adapter compile gate" && check.Status == BackendPreflightStatus.Blocked));
    }

    [Test]
    public void UgsAdapterRuntimePolicy_RequiresConsentForAnalyticsEvenWhenOtherGatesPass()
    {
        UgsAdapterRuntimePolicySnapshot policy = UgsAdapterRuntimePolicy.Capture(
            true,
            new UgsAdapterRuntimeOptions
            {
                ProjectLinked = true,
                EnvironmentApproved = true,
                ServicesInitialized = true,
                AuthenticationApproved = true,
                AnalyticsApproved = true,
                ConsentApproved = false
            });

        Assert.That(policy.AllowsAuthentication, Is.True);
        Assert.That(policy.AllowsAnalytics, Is.False);
        Assert.That(policy.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Analytics runtime approval" && check.Status == BackendPreflightStatus.Blocked));
    }

    [Test]
    public void DisabledProfileCloudSync_BlocksUploadAndDownload()
    {
        DisabledProfileSettingsCloudSync sync = new DisabledProfileSettingsCloudSync();

        CloudProfileSyncStatus status = sync.RefreshStatusAsync().GetAwaiter().GetResult();
        bool uploaded = sync.TryUploadAsync(new ProfileSettingsState()).GetAwaiter().GetResult();
        ProfileSettingsState downloaded = sync.TryDownloadAsync().GetAwaiter().GetResult();

        Assert.That(status.Service, Is.EqualTo("ugs_cloud_save_profile_settings"));
        Assert.That(status.CloudKey, Is.EqualTo("bmm.profile_settings.v2"));
        Assert.That(status.LiveSyncEnabled, Is.False);
        Assert.That(status.AdapterCompiled, Is.False);
        Assert.That(status.CanUpload, Is.False);
        Assert.That(status.CanDownload, Is.False);
        Assert.That(uploaded, Is.False);
        Assert.That(downloaded, Is.Null);
        Assert.That(status.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Conflict policy" && check.Status == BackendPreflightStatus.Blocked));
        Assert.That(status.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Gameplay/economy scope" && check.Status == BackendPreflightStatus.Pass));
        Assert.That(status.ConflictPolicy.LocalSnapshotAuthoritative, Is.True);
        Assert.That(status.ConflictPolicy.AllowsRemoteOverwrite, Is.False);
        Assert.That(status.ConflictPolicy.AllowsAutomaticMerge, Is.False);
        Assert.That(status.ConflictPolicy.AllowsGameplayStateSync, Is.False);
    }

    [Test]
    public void Diagnostics_ReportsDisabledProfileCloudSync()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.ProfileCloudSync, Is.Not.Null);
        Assert.That(diagnostics.ProfileCloudSync.LiveSyncEnabled, Is.False);
        Assert.That(diagnostics.ProfileCloudSync.CanUpload, Is.False);
        Assert.That(diagnostics.ProfileCloudSync.CanDownload, Is.False);
        Assert.That(diagnostics.ProfileCloudSync.CloudKey, Is.EqualTo("bmm.profile_settings.v2"));
        Assert.That(diagnostics.ProfileCloudSync.ConflictPolicy.PolicyVersion, Is.EqualTo("profile_cloud_conflict_policy_v0.1"));
        Assert.That(diagnostics.ProfileCloudSync.ConflictPolicy.ConflictMode, Is.EqualTo("blocked_until_product_policy"));
    }

    [Test]
    public void CloudProfileConflictPolicy_BlocksRiskySyncPathsUntilApproved()
    {
        CloudProfileConflictPolicySnapshot policy = CloudProfileSyncDiagnostics.CaptureConflictPolicy();

        Assert.That(policy.StateName, Is.EqualTo(ProfileSettingsPersistence.StateName));
        Assert.That(policy.CloudKey, Is.EqualTo("bmm.profile_settings.v2"));
        Assert.That(policy.LocalSnapshotAuthoritative, Is.True);
        Assert.That(policy.AllowsUpload, Is.False);
        Assert.That(policy.AllowsDownload, Is.False);
        Assert.That(policy.AllowsAutomaticMerge, Is.False);
        Assert.That(policy.AllowsRemoteOverwrite, Is.False);
        Assert.That(policy.AllowsGameplayStateSync, Is.False);
        Assert.That(policy.RequiredApprovalCount, Is.EqualTo(5));
        Assert.That(policy.BlockedGateCount, Is.EqualTo(5));
        Assert.That(policy.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Timestamp authority" && check.Status == BackendPreflightStatus.Blocked));
        Assert.That(policy.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Gameplay/economy isolation" && check.Status == BackendPreflightStatus.Pass));
        Assert.That(policy.LocalWinsRule, Does.Contain("OPEN"));
        Assert.That(policy.RemoteWinsRule, Does.Contain("OPEN"));
        Assert.That(policy.OfflineRetryRule, Does.Contain("OPEN"));
    }

    [Test]
    public void JournalPolicy_StagesSafeEventsWithoutUploadingSensitivePayloads()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        string playerId = services.Identity.Current.PlayerId;
        services.ActionJournal.RecordAction(
            playerId,
            "profile_settings",
            "avatar_selected",
            "{\"AvatarId\":\"avatar_moon_witch\"}",
            status: JournalActionStatus.AppliedLocal);
        services.ActionJournal.RecordAction(
            playerId,
            "friend_message",
            "sent",
            "{\"message\":\"keep-this-local\"}",
            status: JournalActionStatus.AppliedLocal);

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.JournalSyncPolicy.LiveUploadsEnabled, Is.False);
        Assert.That(diagnostics.JournalSyncPolicy.ActiveUploadEligibleRecordCount, Is.EqualTo(0));
        Assert.That(diagnostics.JournalSyncPolicy.FutureUploadEligibleRecordCount, Is.GreaterThanOrEqualTo(2));
        Assert.That(diagnostics.JournalSyncPolicy.BlockedSensitiveRecordCount, Is.EqualTo(1));
        Assert.That(diagnostics.JournalSyncPolicy.SourceSummaries, Has.Some.Matches<JournalPolicySourceSummary>(summary =>
            summary.Event == "friend_message/sent" && summary.BlockedSensitiveCount == 1));

        string export = File.ReadAllText(services.Diagnostics.ExportSafeSummary());
        Assert.That(export, Does.Not.Contain("keep-this-local"));
        Assert.That(export, Does.Not.Contain(playerId));
    }

    [Test]
    public void JournalRetentionPolicy_CountsCandidatesButKeepsAllControlsBlocked()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        string playerId = services.Identity.Current.PlayerId;
        ActionJournalRecord action = services.ActionJournal.RecordAction(
            playerId,
            "daily_bonus",
            "claim",
            "{\"day\":1}",
            status: JournalActionStatus.Pending);
        services.ActionJournal.RecordStatus(
            action.ActionId,
            playerId,
            "daily_bonus",
            "claim",
            JournalActionStatus.Synced,
            "{\"result\":\"ok\"}");

        JournalRetentionPolicySnapshot retention = JournalPolicyDiagnostics.CaptureRetentionPolicy(services.ActionJournal.ReadAll());

        Assert.That(retention.PolicyVersion, Is.EqualTo("journal_retention_policy_v0.1"));
        Assert.That(retention.RetentionEnabled, Is.False);
        Assert.That(retention.ArchiveEnabled, Is.False);
        Assert.That(retention.CompactionEnabled, Is.False);
        Assert.That(retention.DeleteEnabled, Is.False);
        Assert.That(retention.TotalRecordCount, Is.EqualTo(3));
        Assert.That(retention.RetainedRecordCount, Is.EqualTo(3));
        Assert.That(retention.ArchiveCandidateCount, Is.EqualTo(1));
        Assert.That(retention.CompactionCandidateCount, Is.EqualTo(1));
        Assert.That(retention.DeleteCandidateCount, Is.EqualTo(1));
        Assert.That(retention.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Delete/clear gate" && check.Status == BackendPreflightStatus.Blocked));
    }

    [Test]
    public void JournalRetentionPolicy_BlocksSensitiveRowsFromUnsafeExportPlanning()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();
        services.ActionJournal.RecordAction(
            services.Identity.Current.PlayerId,
            "friend_message",
            "sent",
            "{\"message\":\"secret hello\"}",
            status: JournalActionStatus.AppliedLocal);

        JournalRetentionPolicySnapshot retention = JournalPolicyDiagnostics.CaptureRetentionPolicy(services.ActionJournal.ReadAll());

        Assert.That(retention.ExportAllowed, Is.True);
        Assert.That(retention.SensitivePayloadRedactionRequired, Is.True);
        Assert.That(retention.ExportBlockedRecordCount, Is.EqualTo(1));
        Assert.That(retention.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Export redaction" && check.Status == BackendPreflightStatus.Warning));
    }

    [Test]
    public void Diagnostics_ReportsJournalRetentionPolicyDefaults()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.JournalRetentionPolicy, Is.Not.Null);
        Assert.That(diagnostics.JournalRetentionPolicy.RetentionEnabled, Is.False);
        Assert.That(diagnostics.JournalRetentionPolicy.ArchiveEnabled, Is.False);
        Assert.That(diagnostics.JournalRetentionPolicy.CompactionEnabled, Is.False);
        Assert.That(diagnostics.JournalRetentionPolicy.DeleteEnabled, Is.False);
        Assert.That(diagnostics.JournalRetentionPolicy.TotalRecordCount, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void Diagnostics_ReportsExportSafetyDefaults()
    {
        string root = CreateTemporaryRoot();
        GameInfrastructureServices services = GameInfrastructureServices.CreateLocal(storageRoot: root);
        services.InitializeAsync().GetAwaiter().GetResult();

        InfrastructureDiagnosticsSnapshot diagnostics = services.Diagnostics.Capture();

        Assert.That(diagnostics.ExportSafety, Is.Not.Null);
        Assert.That(diagnostics.ExportSafety.LocalFileExportEnabled, Is.True);
        Assert.That(diagnostics.ExportSafety.ExternalShareEnabled, Is.False);
        Assert.That(diagnostics.ExportSafety.InAppShareEnabled, Is.False);
        Assert.That(diagnostics.ExportSafety.PayloadFreeOnly, Is.True);
        Assert.That(diagnostics.ExportSafety.Checks, Has.Some.Matches<BackendPreflightCheck>(check =>
            check.Name == "Payload-free contract" && check.Status == BackendPreflightStatus.Pass));
    }

    [Test]
    public void DurableState_RejectsNewerSnapshotWithoutDowngradingToBackup()
    {
        string root = CreateTemporaryRoot();
        LocalStateMigrationRegistry migrations = new LocalStateMigrationRegistry();
        migrations.RegisterState("future", 1);
        SnapshotEnvelopeForTest future = new SnapshotEnvelopeForTest
        {
            SchemaVersion = 1,
            StateSchemaVersion = 2,
            SavedAtUtc = DateTime.UtcNow.ToString("O"),
            PayloadJson = JsonUtility.ToJson(new MigratedStateV2 { SchemaVersion = 2, Count = 12 })
        };
        SnapshotEnvelopeForTest olderBackup = new SnapshotEnvelopeForTest
        {
            SchemaVersion = 1,
            StateSchemaVersion = 1,
            SavedAtUtc = DateTime.UtcNow.AddMinutes(-1).ToString("O"),
            PayloadJson = JsonUtility.ToJson(new LegacyStateV1 { SchemaVersion = 1, Count = 3 })
        };
        File.WriteAllText(Path.Combine(root, "future.snapshot.json"), JsonUtility.ToJson(future));
        File.WriteAllText(Path.Combine(root, "future.snapshot.json.bak"), JsonUtility.ToJson(olderBackup));

        JsonFileDurableStateStore store = new JsonFileDurableStateStore(root, migrations);

        LogAssert.Expect(
            LogType.Error,
            "Cannot load local state 'future': Snapshot 'future' uses schema 2, newer than supported schema 1.");

        Assert.That(store.TryLoad("future", out MigratedStateV2 loaded), Is.False);
        Assert.That(loaded, Is.Null);
        Assert.That(store.LastRecoveredState, Is.EqualTo("none"));
    }

    private string CreateTemporaryRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        temporaryRoots.Add(root);
        return root;
    }

    [Serializable]
    private sealed class TestState
    {
        public int Count;
        public string Label = "";
    }

    [Serializable]
    private sealed class LegacyStateV1
    {
        public int SchemaVersion;
        public int Count;
    }

    [Serializable]
    private sealed class MigratedStateV2 : IVersionedLocalState
    {
        public int SchemaVersion;
        public int Count;
        public string Label = "";

        int IVersionedLocalState.SchemaVersion => SchemaVersion;
    }

    [Serializable]
    private sealed class SnapshotEnvelopeForTest
    {
        public int SchemaVersion;
        public int StateSchemaVersion;
        public string SavedAtUtc = "";
        public string PayloadJson = "";
    }

    [Serializable]
    private sealed class LegacyProfileSettingsV1
    {
        public int SchemaVersion;
        public string AvatarId = "";
        public string FrameId = "";
        public string DauberId = "";
        public bool SoundEnabled;
        public bool NotificationsEnabled;
    }
}
