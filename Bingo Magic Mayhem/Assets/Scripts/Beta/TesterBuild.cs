using System.Collections.Generic;
using BingoMagicMayhem.Infrastructure;
using UnityEngine;

// Tester build: the APK sent to the closed beta group (Docs/22_BETA_TESTER_READINESS.md).
// Active when built with Tools > Bingo Magic Mayhem > Build Android Tester APK (scripting define BMM_TESTER_BUILD), or in
// the editor/dev builds when "Preview Tester Build" is switched on in Prototype Settings.
// In a tester build, features that are still prototype shells open a "Coming soon" card instead of their screen.
public enum TesterFeature
{
    BewitchmentBazaar,
    MayhemMarket,
    Freebies,
    EnchantedTrail,
    RelicWall,
    Leaderboard,
}

public static class TesterBuild
{
    public const string PreviewPrefKey = "BMM.Dev.PreviewTesterBuild";

    // TODO(product): which shells stay hidden for the first 5 testers. Everything not listed here stays open.
    // Bazaar/Oracle (rewards and costs open), Market (no real-money purchases in Beta 1), Freebies (deep links not built),
    // Enchanted Trail (task and reward scope open), Relic Wall (badges not built), Leaders (no real players with local saves).
    private static readonly HashSet<TesterFeature> ComingSoon = new HashSet<TesterFeature>
    {
        TesterFeature.BewitchmentBazaar,
        TesterFeature.MayhemMarket,
        TesterFeature.Freebies,
        TesterFeature.EnchantedTrail,
        TesterFeature.RelicWall,
        TesterFeature.Leaderboard,
    };

    public static bool IsCompiledTesterBuild
    {
        get
        {
#if BMM_TESTER_BUILD
            return true;
#else
            return false;
#endif
        }
    }

    public static bool IsActive => IsCompiledTesterBuild || IsPreviewEnabled;

    public static bool IsPreviewEnabled => DurablePrefs.GetInt(PreviewPrefKey, 0) == 1;

    public static void SetPreview(bool enabled)
    {
        DurablePrefs.SetInt(PreviewPrefKey, enabled ? 1 : 0);
        DurablePrefs.Save();
    }

    public static bool IsComingSoon(TesterFeature feature)
    {
        return IsActive && ComingSoon.Contains(feature);
    }

    public static bool IsListedComingSoon(TesterFeature feature)
    {
        return ComingSoon.Contains(feature);
    }

    public static string DisplayName(TesterFeature feature)
    {
        switch (feature)
        {
            case TesterFeature.BewitchmentBazaar: return "Bewitchment Bazaar";
            case TesterFeature.MayhemMarket: return "Mayhem Market";
            case TesterFeature.EnchantedTrail: return "Enchanted Trail";
            case TesterFeature.RelicWall: return "Relic Wall";
            case TesterFeature.Leaderboard: return "Leaders";
            default: return feature.ToString();
        }
    }

    // Shown in the corner of every screen so a bug report can be matched to a build.
    public static string VersionLabel()
    {
        string kind = IsCompiledTesterBuild ? "Tester build" : IsPreviewEnabled ? "Dev (tester preview)" : "Dev build";
        return $"v{Application.version}  {kind}";
    }
}
