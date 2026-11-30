using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;

namespace Aegis.Infrastructure.Services;

public enum AegisWorldProfile
{
    SOVEREIGN_VAULT = 1,
    NANO_LITE = 2
}

public sealed record SystemCapabilitiesSnapshot(
    string WorldProfile,
    string ImpactMode,
    bool IsNanoLite,
    bool StrictJwtAuth,
    bool EnableBackgroundWorkers,
    bool EnableEnterpriseBilling,
    bool EnableKeycloak,
    bool EnableOfflineSync,
    int RecommendedMemoryBudgetMb,
    IReadOnlyList<string> EnabledModules);

public sealed record CommonsRawItem(
    string? Title,
    string? Subject,
    string? Content,
    string? AnswerKey,
    string? TenantId,
    string? AuthorEmail,
    string? AuthorPhone);

public sealed record CommonsSanitizedItem(
    string Title,
    string Subject,
    string Content,
    string AnswerKey,
    string SanitizedScope);

public sealed record AegisCommonsPack(
    string PackVersion,
    DateTime SanitizedAtUtc,
    string SourceWorld,
    int ItemCount,
    IReadOnlyList<CommonsSanitizedItem> Items);

/// <summary>
/// Resolves "One Core - Two Worlds" runtime behavior from AEGIS_IMPACT_MODE and configuration,
/// plus provides 1-for-100 PII-sanitized Commons Pack export for Nano Nodes.
/// </summary>
public sealed class AegisRuntimeProfile
{
    public AegisWorldProfile WorldProfile { get; }
    public string ImpactMode { get; }
    public bool IsNanoLite => WorldProfile == AegisWorldProfile.NANO_LITE;
    public bool StrictJwtAuth { get; }
    public bool EnableOfflineTts { get; }

    private AegisRuntimeProfile(
        AegisWorldProfile worldProfile,
        string impactMode,
        bool strictJwtAuth,
        bool enableOfflineTts)
    {
        WorldProfile = worldProfile;
        ImpactMode = impactMode;
        StrictJwtAuth = strictJwtAuth;
        EnableOfflineTts = enableOfflineTts;
    }

    public static AegisRuntimeProfile Resolve(IConfiguration config)
    {
        var rawMode = (config["AEGIS_IMPACT_MODE"]
            ?? config["Aegis:ImpactMode"]
            ?? Environment.GetEnvironmentVariable("AEGIS_IMPACT_MODE")
            ?? "sovereign").Trim().ToLowerInvariant();

        var isLite = rawMode is "lite" or "nano" or "nano_lite" or "impact-lite";
        var profile = isLite ? AegisWorldProfile.NANO_LITE : AegisWorldProfile.SOVEREIGN_VAULT;

        var strictJwt = bool.TryParse(config["OmniWork:RequireStrictJwtAuth"], out var parsedStrict) && parsedStrict;
        var hasOfflineTts = !string.IsNullOrWhiteSpace(config["AEGIS_TTS_ENDPOINT"] ?? Environment.GetEnvironmentVariable("AEGIS_TTS_ENDPOINT"));

        return new AegisRuntimeProfile(profile, isLite ? "lite" : "sovereign", strictJwt, hasOfflineTts);
    }

    public SystemCapabilitiesSnapshot ToSnapshot()
    {
        var modules = IsNanoLite
            ? new[] { "PRACTICE", "QUIZ", "ARENA", "VISUAL_LAB", "OFFICE_STUDIO", "KIDS_WORLD", "OFFLINE_SYNC" }
            : new[] { "PRACTICE", "QUIZ", "ARENA", "VISUAL_LAB", "OFFICE_STUDIO", "KIDS_WORLD", "OFFLINE_SYNC", "AI_SYMPOSIUM", "ISMS", "OMNIWORK", "BILLING", "KEYCLOAK_OIDC" };

        return new SystemCapabilitiesSnapshot(
            WorldProfile: WorldProfile.ToString(),
            ImpactMode: ImpactMode,
            IsNanoLite: IsNanoLite,
            StrictJwtAuth: StrictJwtAuth,
            EnableBackgroundWorkers: !IsNanoLite,
            EnableEnterpriseBilling: !IsNanoLite,
            EnableKeycloak: !IsNanoLite,
            EnableOfflineSync: true,
            RecommendedMemoryBudgetMb: IsNanoLite ? 768 : 8192,
            EnabledModules: modules);
    }

    /// <summary>
    /// Strips tenant identifiers and personal contact info before exporting educational assets
    /// from Sovereign Vault (World 1) to Nano Nodes (World 2) under the 1-for-100 Charter.
    /// </summary>
    public static AegisCommonsPack SanitizeForCommons(IEnumerable<CommonsRawItem> rawItems, string sourceWorld = "SOVEREIGN_VAULT")
    {
        var sanitized = rawItems
            .Where(x => !string.IsNullOrWhiteSpace(x.Title) || !string.IsNullOrWhiteSpace(x.Content))
            .Select(x => new CommonsSanitizedItem(
                Title: (x.Title ?? "Untitled").Trim(),
                Subject: string.IsNullOrWhiteSpace(x.Subject) ? "GENERAL" : x.Subject.Trim(),
                Content: (x.Content ?? string.Empty).Trim(),
                AnswerKey: (x.AnswerKey ?? string.Empty).Trim(),
                SanitizedScope: "GLOBAL_COMMONS_PII_STRIPPED"))
            .ToList();

        return new AegisCommonsPack(
            PackVersion: "1.0",
            SanitizedAtUtc: DateTime.UtcNow,
            SourceWorld: sourceWorld,
            ItemCount: sanitized.Count,
            Items: sanitized);
    }
}
