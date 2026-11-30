<#
.SYNOPSIS
    AegisGlobal Living Documentation Sync Verifier (ALDS v1.0 Zero-Drift Gate)
.DESCRIPTION
    Verifies codebase inventory alignment, required SSoT documentation files,
    entry-point synchronization (README.md, docs/README.md, docs/INDEX.md),
    and core module coverage across Master Spec, REST API, and Data Models.
#>
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "=== AEGIS LIVING DOC SYNC VERIFIER ===" -ForegroundColor Cyan

# 1. Ground-Truth Codebase Inventory
$controllers = (Get-ChildItem -Path "Backend/src/Aegis.API/Controllers" -Filter "*.cs").Count
$testSuites = (Get-ChildItem -Path "Backend/tests/Aegis.UnitTests" -Filter "*.cs").Count
$frontendPages = (Get-ChildItem -Path "Frontend/src/pages" -Directory).Count
$docCount = (Get-ChildItem -Path "docs" -Recurse -Filter "*.md").Count

Write-Host "[1/4] Codebase Inventory: Controllers=$controllers | TestSuites=$testSuites | FrontendModules=$frontendPages | MarkdownDocs=$docCount"

$failures = New-Object System.Collections.Generic.List[string]

# 2. Required SSoT Documents
$requiredDocs = @(
    "README.md",
    "docs/README.md",
    "docs/INDEX.md",
    "docs/AEGIS_UNIFIED_MASTER_SPECIFICATION.md",
    "docs/AEGIS_GLOBAL_MASTER_OVERVIEW.md",
    "docs/api/REST_API_REFERENCE.md",
    "docs/architecture/DATA_MODELS.md",
    "docs/architecture/AEGIS_ISMS_AND_OMNIWORK_SYSTEM_DOSSIER.md",
    "docs/architecture/AEGIS_GLOBAL_HOLISTIC_EVALUATION_AND_FUTURE_SUPREMACY_2026.md",
    "docs/AEGIS_SYS_AI_MANIFEST.json",
    "docs/schemas/aegis-sys-manifest.schema.json",
    "llms.txt",
    "docs/manuals/AEGIS_OMNIWORK_AND_ISMS_USER_PLAYBOOK.md",
    ".agents/skills/aegis-living-doc-sync-guardian/SKILL.md",
    ".agents/rules/aegis_living_doc_sync_rule.md"
)

foreach ($doc in $requiredDocs) {
    if (-not (Test-Path $doc)) {
        $failures.Add("Missing required doc/artifact: $doc")
    }
}
Write-Host "[2/4] Checked $($requiredDocs.Count) required SSoT artifacts."

# 3. Entry-Point Sync Checks
$rootReadme = Get-Content "README.md" -Raw -Encoding UTF8
$docsReadme = Get-Content "docs/README.md" -Raw -Encoding UTF8
$docsIndex = Get-Content "docs/INDEX.md" -Raw -Encoding UTF8

foreach ($token in @("OmniWork", "ISMS", "Kids", "docker compose", "AEGIS_GLOBAL_HOLISTIC_EVALUATION_AND_FUTURE_SUPREMACY_2026.md")) {
    if ($rootReadme -notmatch [regex]::Escape($token)) {
        $failures.Add("README.md missing coverage for: $token")
    }
}

foreach ($token in @("AEGIS_ISMS_AND_OMNIWORK_SYSTEM_DOSSIER.md", "AEGIS_GLOBAL_HOLISTIC_EVALUATION_AND_FUTURE_SUPREMACY_2026.md", "AEGIS_OMNIWORK_AND_ISMS_USER_PLAYBOOK.md", "AEGIS_KIDS_WORLD_CHARTER_AND_GUIDE.md", "AEGIS_OFFICE_FREE_STUDIO_GUIDE.md")) {
    if ($docsReadme -notmatch [regex]::Escape($token)) {
        $failures.Add("docs/README.md missing index entry: $token")
    }
}

if ($docsIndex -notmatch [regex]::Escape("AEGIS_GLOBAL_HOLISTIC_EVALUATION_AND_FUTURE_SUPREMACY_2026.md")) {
    $failures.Add("docs/INDEX.md missing AEGIS_GLOBAL_HOLISTIC_EVALUATION_AND_FUTURE_SUPREMACY_2026.md")
}
Write-Host "[3/4] Verified README.md, docs/README.md, and docs/INDEX.md synchronization."

# 4. Master Spec, API Reference & Data Models Coverage Checks
$masterSpec = Get-Content "docs/AEGIS_UNIFIED_MASTER_SPECIFICATION.md" -Raw -Encoding UTF8
$restApi = Get-Content "docs/api/REST_API_REFERENCE.md" -Raw -Encoding UTF8
$dataModels = Get-Content "docs/architecture/DATA_MODELS.md" -Raw -Encoding UTF8

if ($masterSpec -notmatch "OmniWork OS" -or $masterSpec -notmatch "Kids World") {
    $failures.Add("docs/AEGIS_UNIFIED_MASTER_SPECIFICATION.md missing OmniWork OS / Kids World section.")
}
if ($restApi -notmatch "/api/omniwork" -or $restApi -notmatch "/api/isms") {
    $failures.Add("docs/api/REST_API_REFERENCE.md missing /api/omniwork or /api/isms endpoints.")
}
if ($dataModels -notmatch "ORG_WORK_ITEMS" -or $dataModels -notmatch "ISMS_UNIFIED_ASSETS") {
    $failures.Add("docs/architecture/DATA_MODELS.md missing ORG_WORK_ITEMS or ISMS_UNIFIED_ASSETS schema.")
}
try {
    $manifest = Get-Content "docs/AEGIS_SYS_AI_MANIFEST.json" -Raw -Encoding UTF8 | ConvertFrom-Json
    $sys = $manifest.AegisSys
    if (-not $sys -or -not $sys.subsystems -or -not $sys.ai_onboarding_protocol -or -not $sys.architectural_invariants -or -not $sys.inter_subsystem_edges) {
        $failures.Add("docs/AEGIS_SYS_AI_MANIFEST.json missing required v2.0 top-level nodes.")
    } else {
        $anchorCount = 0
        foreach ($prop in $sys.subsystems.PSObject.Properties) {
            $sub = $prop.Value
            if (-not $sub.version_history -or $sub.version_history.Count -lt 1) {
                $failures.Add("Subsystem '$($prop.Name)' missing append-only version_history[].")
            }
            foreach ($p in @($sub.code_anchors) + @($sub.unit_tests)) {
                if ($p) {
                    $anchorCount++
                    if (-not (Test-Path $p)) {
                        $failures.Add("Manifest broken anchor in '$($prop.Name)': $p")
                    }
                }
            }
        }
        Write-Host "[4/4] Verified Master Spec, REST API, Data Models & AI Manifest v2.0 ($anchorCount live anchors verified)."
    }
} catch {
    $failures.Add("docs/AEGIS_SYS_AI_MANIFEST.json is not valid JSON: $_")
}

if ($failures.Count -gt 0) {
    Write-Host "`nDOC SYNC FAILURES ($($failures.Count)):" -ForegroundColor Red
    $failures | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }
    exit 1
}

Write-Host "`nALL DOC SYNC CHECKS PASSED (0 drift)." -ForegroundColor Green
exit 0
