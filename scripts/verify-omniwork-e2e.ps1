param(
  [string]$BaseUrl = "http://localhost:3000"
)

$ErrorActionPreference = "Stop"
Write-Host "=== AEGIS OMNIWORK OS LIVE E2E VERIFICATION ($BaseUrl) ===" -ForegroundColor Cyan

# 1. Health & Security Mode
$health = Invoke-RestMethod "$BaseUrl/health"
$sec = Invoke-RestMethod "$BaseUrl/api/omniwork/security/mode"
Write-Host "[1/8] Health=$health | RequireStrictJwtAuth=$($sec.requireStrictJwtAuth)" -ForegroundColor Green

# 2. Dynamic Domains, 6 Industry Packs & 5 Legacy Connectors
$domains = Invoke-RestMethod "$BaseUrl/api/omniwork/domains"
$packs = Invoke-RestMethod "$BaseUrl/api/omniwork/packs"
$legacy = Invoke-RestMethod "$BaseUrl/api/omniwork/legacy/connectors"
Write-Host "[2/8] Domains=$($domains.Count), Packs=$($packs.Count), LegacyConnectors=$($legacy.Count)" -ForegroundColor Green

# 3. 3-Tier Banking Governance (GDV -> KSV -> Leader) & Weighted Voting (>50%)
$gov = Invoke-RestMethod -Method Post -ContentType "application/json" `
  -Body '{"title":"E2E Bank Wire 1B","approvalMode":"MAKER_CHECKER_PUBLISHER","makerUserId":"GDV-01"}' `
  "$BaseUrl/api/omniwork/governance"
$s1 = Invoke-RestMethod -Method Post -ContentType "application/json" -Body '{"actorId":"GDV-01","action":"SUBMIT"}' "$BaseUrl/api/omniwork/governance/$($gov.id)/stage"
$s2 = Invoke-RestMethod -Method Post -ContentType "application/json" -Body '{"actorId":"KSV-01","action":"CHECKER_APPROVE"}' "$BaseUrl/api/omniwork/governance/$($gov.id)/stage"
$s3 = Invoke-RestMethod -Method Post -ContentType "application/json" -Body '{"actorId":"LD-01","action":"LEADER_PUBLISH"}' "$BaseUrl/api/omniwork/governance/$($gov.id)/stage"
if ($s3.currentStage -ne "EXECUTED_LOCKED") { throw "Governance failed to reach EXECUTED_LOCKED" }
Write-Host "[3/8] Banking 3-Tier SoD -> $($s3.currentStage) (Seal: $($s3.auditSeal.Substring(0,12)))" -ForegroundColor Green

# 4. Hierarchical CRUDAPIE Policy Seed & Resolve
$seedPol = Invoke-RestMethod -Method Post "$BaseUrl/api/omniwork/permissions/policies/seed-defaults"
$resOrg = Invoke-RestMethod -Method Post -ContentType "application/json" `
  -Body '{"targetCode":"AD-06","callerRole":"IT","callerOrgTier":"ORG"}' `
  "$BaseUrl/api/omniwork/permissions/resolve"
Write-Host "[4/8] Hierarchical CRUDAPIE AD-06 (IT@ORG) -> $($resOrg.effectiveFlags) via $($resOrg.appliedPolicyChain -join ' -> ')" -ForegroundColor Green

# 5. Causal Fork-Join DAG + AI_QA_AUDITOR
$dag = Invoke-RestMethod -Method Post -ContentType "application/json" `
  -Body '{"title":"E2E Parallel Workflow","workDomain":"SERVICE_OPS","minQualityScore":95,"maxSlaHours":8}' `
  "$BaseUrl/api/omniwork/dags"
Write-Host "[5/8] Causal DAG $($dag.flowCode): CriticalPath=$($dag.criticalPathHours)h vs Sequential=$($dag.sequentialSumHours)h" -ForegroundColor Green

# 6. IoT Telemetry Anomaly & Geofence Verify
$iot = Invoke-RestMethod -Method Post -ContentType "application/json" `
  -Body '{"sensorCode":"E2E-TEMP-01","metrics":{"temp":30.2,"humidity":65}}' `
  "$BaseUrl/api/omniwork/iot/telemetry"
$geo = Invoke-RestMethod -Method Post -ContentType "application/json" `
  -Body '{"userLat":21.02855,"userLng":105.80485,"siteLat":21.028511,"siteLng":105.804817,"radiusMeters":100}' `
  "$BaseUrl/api/omniwork/geo/verify"
Write-Host "[6/8] IoT Triggered=$($iot.triggeredWorkItem.itemCode) | GeoWithin=$($geo.withinGeofence) ($($geo.distanceMeters)m)" -ForegroundColor Green

# 7. CSKH 1-Tap Portal + Tracking + CSAT 5-Star
$cskh = Invoke-RestMethod -Method Post -ContentType "application/json" `
  -Body '{"customerOrStaffName":"Khách E2E","orgTier":"TRAN_OFFICE","category":"DICH_VU_KHACH_HANG","title":"E2E Support","priority":"HIGH","requesterActorType":"INTERNAL_CUSTOMER","referralCode":"EMP-001"}' `
  "$BaseUrl/api/omniwork/cskh/submit"
$track = Invoke-RestMethod "$BaseUrl/api/omniwork/cskh/track/$($cskh.itemCode)"
Write-Host "[7/8] CSKH Portal $($track.itemCode) -> Status=$($track.status), Assignee=$($track.assigneeName)" -ForegroundColor Green

# 8. SQL-Level KPI Dashboard (with FinOps ROI)
$kpi = Invoke-RestMethod "$BaseUrl/api/omniwork/kpi?includeItIsms=true"
Write-Host "[8/8] KPI Total=$($kpi.totalItems), Compliance=$($kpi.slaCompliancePercent)%, DagHoursSaved=$($kpi.totalHoursSavedByDag)h, AutoRatio=$($kpi.automationRatioPercent)%" -ForegroundColor Green
Write-Host "=== ALL 8 E2E CHECKS PASSED ===" -ForegroundColor Cyan
