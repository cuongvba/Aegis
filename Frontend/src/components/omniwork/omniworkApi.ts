import axios from 'axios';

export interface ChecklistStepDto {
  title: string;
  done: boolean;
  note?: string;
}

export interface OrgWorkItemDto {
  id: string;
  itemCode: string;
  title: string;
  description: string;
  sourceOrigin: 'DISPATCH' | 'ITSM' | 'SCHEDULED' | 'CSKH' | 'AD_HOC' | string;
  sourceRefId: string;
  department: string;
  orgTier: string;
  visibilityScope: 'TENANT_SHARED' | 'DEPT_ONLY' | 'IT_ISMS_ONLY' | string;
  priority: string;
  status: string;
  assigneeName: string;
  assigneeEmail: string;
  reporterName: string;
  slaTargetHours: number;
  dueAt: string;
  slaState: 'ON_TRACK' | 'WARNING_75' | 'BREACHED_100' | 'PAUSED' | 'MET' | string;
  pausedMinutes: number;
  escalatedTo: string;
  progressPercent: number;
  checklistStateJson: string;
  resolutionSummary: string;
  evidenceJson: string;
  csatScore?: number | null;
  csatComment: string;
  requesterActorType?: string;
  executorActorType?: string;
  referralCode?: string;
  hitlRequired?: boolean;
  hitlApprovedBy?: string;
  hopCount?: number;
  createdAt: string;
  updatedAt: string;
  completedAt?: string | null;
}

export interface WorkflowTemplateDto {
  id: string;
  templateCode: string;
  name: string;
  department: string;
  orgTier: string;
  cadence: string;
  defaultSlaHours: number;
  defaultPriority: string;
  visibilityScope: string;
  autoAssignRole: string;
  escalationTarget: string;
  isActive: boolean;
}

export interface WorkItemLogDto {
  id: string;
  workItemId: string;
  actorName: string;
  actionType: string;
  note: string;
  prevSeal: string;
  auditSeal: string;
  createdAt: string;
}

export interface ChainVerificationDto {
  isValid: boolean;
  verifiedCount: number;
  brokenAtLogId?: string | null;
  message: string;
}

export interface OmniWorkKpiDto {
  totalItems: number;
  openItems: number;
  resolvedOrClosedItems: number;
  onTrackCount: number;
  warning75Count: number;
  breached100Count: number;
  slaCompliancePercent: number;
  averageResolutionHours: number;
  averageCsatScore: number;
  csatResponseCount: number;
  bottleneckDepartment: string;
  internalAdvocacyCount: number;
  partnerCoDeliveryCount: number;
  aiRobotExecutedCount: number;
  machineCustomerCount: number;
  hitlPendingCount: number;
  totalHoursSavedByDag: number;
  automationRatioPercent: number;
  byOrigin: Record<string, number>;
  byDepartment: Record<string, number>;
  byOrgTier: Record<string, number>;
}

export interface OmniWorkSweepDto {
  generatedFromTemplates: number;
  warned75Count: number;
  escalated100Count: number;
  sweptAt: string;
}

export interface DispatchAggregatedProgressDto {
  dispatchId: string;
  totalTasks: number;
  completedTasks: number;
  averageProgressPercent: number;
  breachedTasks: number;
}

export interface WorkDomainDto {
  code: string;
  name: string;
  defaultScope: string;
  description: string;
}

export interface WorkforceActorDto {
  id: string;
  actorCode: string;
  displayName: string;
  actorType: string;
  department: string;
  humanSponsorId: string;
  confidenceThreshold: number;
  maxConcurrentTasks: number;
  isActive: boolean;
}

export interface PartnerAgreementDto {
  id: string;
  agreementCode: string;
  partnerName: string;
  partnerTenantCode: string;
  sharedCustomerScope: string;
  crossOrgSlaHours: number;
  isActive: boolean;
}

export interface ProactiveRecommendationDto {
  id: string;
  category: string;
  severity: string;
  title: string;
  rationale: string;
  suggestedAction: string;
  targetTemplateId?: string | null;
  suggestedCadence?: string | null;
}

export interface CausalDagNodeDto {
  nodeId: string;
  title: string;
  executorType: string;
  dependsOn: string[];
  durationHours: number;
  estimatedCost: number;
  status: string;
  qaScore: number;
  evidenceNote: string;
}

export interface LegacyConnectorDto {
  connectorCode: string;
  name: string;
  sourceSystemType: string;
  targetWorkDomain: string;
  defaultSlaHours: number;
  defaultPriority: string;
}

export interface LegacyIngestResultDto {
  connectorCode: string;
  createdCount: number;
  skippedDuplicates: number;
  createdItemCodes: string[];
}

export interface IoTSensorDto {
  id: string;
  sensorCode: string;
  sensorName: string;
  sensorCategory: string;
  locationLabel: string;
  targetWorkDomain: string;
  visibilityScope: string;
  geoLat: number;
  geoLng: number;
  geofenceRadiusMeters: number;
  lastReadingJson: string;
  lastSeenAt?: string | null;
}

export interface GeofenceVerifyDto {
  withinGeofence: boolean;
  distanceMeters: number;
  mapUrl: string;
  message: string;
}

export interface IndustryDomainPackDto {
  packCode: string;
  industryName: string;
  description: string;
}

export interface OmniResourceDto {
  id: string;
  resourceCode: string;
  name: string;
  resourceType: string;
  unit: string;
  quantityOnHand: number;
  minSafetyStock: number;
  status: string;
  locationLabel: string;
}

export interface OptimizedRouteDto {
  orderedStops: { stopId: string; label: string; lat: number; lng: number }[];
  totalDistanceMeters: number;
}

export interface GovernanceApprovalCaseDto {
  id: string;
  caseCode: string;
  title: string;
  approvalMode: string;
  currentStage: string;
  makerUserId: string;
  checkerUserId: string;
  publisherUserId: string;
  totalEligibleWeight: number;
  thresholdPercent: number;
  requireStrictGreaterThan: boolean;
  votesJson: string;
  auditSeal: string;
}

export interface HierarchicalPermissionPolicyDto {
  id: string;
  policyCode: string;
  displayName: string;
  targetScope: string;
  targetCode: string;
  parentPolicyCode: string;
  orgTierScope: string;
  roleCrudapieMapJson: string;
  inheritFromParent: boolean;
  isApprovedLocked: boolean;
}

export interface CausalWorkFlowDto {
  id: string;
  flowCode: string;
  title: string;
  workDomain: string;
  status: string;
  targetOutcomeJson: string;
  nodesJson: string;
  criticalPathHours: number;
  sequentialSumHours: number;
  outcomeScore: number;
  outcomePassed: boolean;
  auditSeal: string;
  createdAt: string;
  completedAt?: string | null;
}

export const omniworkApi = {
  async listItems(params: { origin?: string; department?: string; status?: string; slaState?: string; includeItIsms?: boolean } = {}) {
    const res = await axios.get<OrgWorkItemDto[]>('/api/omniwork/items', { params });
    return res.data;
  },
  async createItem(payload: Partial<OrgWorkItemDto>) {
    const res = await axios.post<OrgWorkItemDto>('/api/omniwork/items', payload);
    return res.data;
  },
  async transitionItem(id: string, payload: { status: string; assigneeName?: string; actorName?: string; note?: string; resolutionSummary?: string; evidenceRefs?: string[] }) {
    const res = await axios.post<OrgWorkItemDto>(`/api/omniwork/items/${id}/transition`, payload);
    return res.data;
  },
  async updateChecklist(id: string, steps: ChecklistStepDto[]) {
    const res = await axios.post<OrgWorkItemDto>(`/api/omniwork/items/${id}/checklist`, { steps });
    return res.data;
  },
  async getLogs(id: string) {
    const res = await axios.get<WorkItemLogDto[]>(`/api/omniwork/items/${id}/logs`);
    return res.data;
  },
  async verifyChain(id: string) {
    const res = await axios.get<ChainVerificationDto>(`/api/omniwork/items/${id}/verify-chain`);
    return res.data;
  },
  async fanOutFromDispatch(dispatchId: string, payload: {
    dispatchNumber: string;
    dispatchTitle: string;
    priority?: string;
    targets: { department: string; orgTier: string; assigneeName: string; assigneeEmail?: string; slaTargetHours?: number; note?: string }[];
  }) {
    const res = await axios.post<{ dispatchId: string; createdCount: number; items: OrgWorkItemDto[] }>(
      `/api/omniwork/from-dispatch/${encodeURIComponent(dispatchId)}`,
      payload
    );
    return res.data;
  },
  async getDispatchProgress(dispatchId: string) {
    const res = await axios.get<DispatchAggregatedProgressDto>(`/api/omniwork/dispatch-progress/${encodeURIComponent(dispatchId)}`);
    return res.data;
  },
  async createIsmsItsm(payload: { title: string; description?: string; assetCode?: string; incidentId?: string; priority?: string; assigneeName?: string; slaTargetHours?: number }) {
    const res = await axios.post<OrgWorkItemDto>('/api/omniwork/from-isms-itsm', payload);
    return res.data;
  },
  async listTemplates() {
    const res = await axios.get<WorkflowTemplateDto[]>('/api/omniwork/templates');
    return res.data;
  },
  async createTemplate(payload: Partial<WorkflowTemplateDto>) {
    const res = await axios.post<WorkflowTemplateDto>('/api/omniwork/templates', payload);
    return res.data;
  },
  async seedEnterpriseTemplates() {
    const res = await axios.post<{ addedCount: number }>('/api/omniwork/templates/seed-enterprise');
    return res.data;
  },
  async updateTemplate(id: string, payload: Partial<WorkflowTemplateDto>) {
    const res = await axios.put<WorkflowTemplateDto>(`/api/omniwork/templates/${id}`, payload);
    return res.data;
  },
  async listDomains() {
    const res = await axios.get<WorkDomainDto[]>('/api/omniwork/domains');
    return res.data;
  },
  async saveDomain(payload: WorkDomainDto) {
    const res = await axios.post<WorkDomainDto>('/api/omniwork/domains', payload);
    return res.data;
  },
  async getAdvisor(includeItIsms = true) {
    const res = await axios.get<ProactiveRecommendationDto[]>('/api/omniwork/advisor', { params: { includeItIsms } });
    return res.data;
  },
  async triggerSweep() {
    const res = await axios.post<OmniWorkSweepDto>('/api/omniwork/sweep');
    return res.data;
  },
  async getKpi(includeItIsms = true) {
    const res = await axios.get<OmniWorkKpiDto>('/api/omniwork/kpi', { params: { includeItIsms } });
    return res.data;
  },
  async submitCskh(payload: {
    customerOrStaffName: string;
    contactInfo?: string;
    orgTier?: string;
    category?: string;
    title: string;
    description?: string;
    priority?: string;
    requesterActorType?: string;
    referralCode?: string;
  }) {
    const res = await axios.post<{ id: string; itemCode: string; status: string; slaState: string; slaTargetHours: number; dueAt: string; assigneeName: string }>(
      '/api/omniwork/cskh/submit',
      payload
    );
    return res.data;
  },
  async approveHitl(id: string, note?: string) {
    const res = await axios.post<OrgWorkItemDto>(`/api/omniwork/items/${id}/hitl-approve`, { note });
    return res.data;
  },
  async listActors() {
    const res = await axios.get<WorkforceActorDto[]>('/api/omniwork/actors');
    return res.data;
  },
  async saveActor(payload: Partial<WorkforceActorDto>) {
    const res = await axios.post<WorkforceActorDto>('/api/omniwork/actors', payload);
    return res.data;
  },
  async listPartners() {
    const res = await axios.get<PartnerAgreementDto[]>('/api/omniwork/partners');
    return res.data;
  },
  async savePartner(payload: Partial<PartnerAgreementDto>) {
    const res = await axios.post<PartnerAgreementDto>('/api/omniwork/partners', payload);
    return res.data;
  },
  async submitM2M(payload: { machineActorId: string; title: string; description?: string; executorActorType?: string; priority?: string; confidenceScore?: number }) {
    const res = await axios.post<{ item: OrgWorkItemDto; guard: { allowed: boolean; injectionFlagged: boolean; reason: string } }>('/api/omniwork/m2m/intake', payload);
    return res.data;
  },
  async listDags() {
    const res = await axios.get<CausalWorkFlowDto[]>('/api/omniwork/dags');
    return res.data;
  },
  async createDag(payload: { title: string; workDomain?: string; minQualityScore?: number; maxSlaHours?: number; budgetCost?: number }) {
    const res = await axios.post<CausalWorkFlowDto>('/api/omniwork/dags', payload);
    return res.data;
  },
  async advanceDagNode(id: string, payload: { nodeId: string; qaScore?: number; evidenceNote?: string }) {
    const res = await axios.post<CausalWorkFlowDto>(`/api/omniwork/dags/${id}/advance-node`, payload);
    return res.data;
  },
  async trackCskh(itemCode: string) {
    const res = await axios.get<{
      itemCode: string;
      title: string;
      status: string;
      slaState: string;
      slaTargetHours: number;
      dueAt: string;
      assigneeName: string;
      department: string;
      progressPercent: number;
      resolutionSummary: string;
      csatScore?: number | null;
      csatComment: string;
      updatedAt: string;
    }>(`/api/omniwork/cskh/track/${encodeURIComponent(itemCode)}`);
    return res.data;
  },
  async rateCskh(payload: { itemCode: string; score: number; comment?: string }) {
    const res = await axios.post<{ itemCode: string; csatScore: number; csatComment: string }>('/api/omniwork/cskh/rate', payload);
    return res.data;
  },
  async listLegacyConnectors() {
    const res = await axios.get<LegacyConnectorDto[]>('/api/omniwork/legacy/connectors');
    return res.data;
  },
  async ingestLegacy(connectorCode: string, records: { externalId: string; title: string; description?: string; assigneeName?: string; orgTier?: string; slaHours?: number }[]) {
    const res = await axios.post<LegacyIngestResultDto>('/api/omniwork/legacy/intake', { connectorCode, records });
    return res.data;
  },
  async listIoTSensors() {
    const res = await axios.get<IoTSensorDto[]>('/api/omniwork/iot/sensors');
    return res.data;
  },
  async saveIoTSensor(payload: Partial<IoTSensorDto> & { thresholds?: Record<string, number> }) {
    const res = await axios.post<IoTSensorDto>('/api/omniwork/iot/sensors', payload);
    return res.data;
  },
  async ingestIoTTelemetry(payload: { sensorCode: string; metrics: Record<string, number>; binaryAlertFlag?: boolean; snapshotUrl?: string }) {
    const res = await axios.post<{ evaluation: { isAnomaly: boolean; severity: string; alertTitle: string; alertDetail: string }; triggeredWorkItem?: OrgWorkItemDto | null }>('/api/omniwork/iot/telemetry', payload);
    return res.data;
  },
  async verifyGeofence(payload: { userLat: number; userLng: number; siteLat: number; siteLng: number; radiusMeters?: number }) {
    const res = await axios.post<GeofenceVerifyDto>('/api/omniwork/geo/verify', payload);
    return res.data;
  },
  async listPacks() {
    const res = await axios.get<IndustryDomainPackDto[]>('/api/omniwork/packs');
    return res.data;
  },
  async installPack(packCode: string) {
    const res = await axios.post<{ packCode: string; domainsAdded: number; templatesAdded: number }>(`/api/omniwork/packs/${encodeURIComponent(packCode)}/install`);
    return res.data;
  },
  async listResources() {
    const res = await axios.get<OmniResourceDto[]>('/api/omniwork/resources');
    return res.data;
  },
  async saveResource(payload: Partial<OmniResourceDto>) {
    const res = await axios.post<OmniResourceDto>('/api/omniwork/resources', payload);
    return res.data;
  },
  async adjustResource(id: string, deltaQty: number, newStatus?: string) {
    const res = await axios.post<{ item: OmniResourceDto; restockWorkItem?: OrgWorkItemDto | null }>(`/api/omniwork/resources/${id}/adjust`, { deltaQty, newStatus });
    return res.data;
  },
  async optimizeRoute(startLat: number, startLng: number, stops: { stopId: string; label: string; lat: number; lng: number }[]) {
    const res = await axios.post<OptimizedRouteDto>('/api/omniwork/route/optimize', { startLat, startLng, stops });
    return res.data;
  },
  async listGovernanceCases() {
    const res = await axios.get<GovernanceApprovalCaseDto[]>('/api/omniwork/governance');
    return res.data;
  },
  async createGovernanceCase(payload: { title: string; approvalMode: string; makerUserId: string; totalEligibleWeight?: number; thresholdPercent?: number; strictGreaterThan?: boolean }) {
    const res = await axios.post<GovernanceApprovalCaseDto>('/api/omniwork/governance', payload);
    return res.data;
  },
  async transitionGovernanceStage(id: string, actorId: string, action: string) {
    const res = await axios.post<GovernanceApprovalCaseDto>(`/api/omniwork/governance/${id}/stage`, { actorId, action });
    return res.data;
  },
  async voteGovernance(id: string, payload: { voterId: string; voterName: string; weight: number; decision: string; comment?: string }) {
    const res = await axios.post<{ governanceCase: GovernanceApprovalCaseDto; summary: { approvePercent: number; passed: boolean } }>(`/api/omniwork/governance/${id}/vote`, payload);
    return res.data;
  },
  async listPermissionPolicies() {
    const res = await axios.get<HierarchicalPermissionPolicyDto[]>('/api/omniwork/permissions/policies');
    return res.data;
  },
  async savePermissionPolicy(payload: { policyCode: string; displayName: string; targetScope: string; targetCode: string; parentPolicyCode: string; orgTierScope: string; roleCrudapieMap: Record<string, string>; inheritFromParent: boolean }) {
    const res = await axios.post<HierarchicalPermissionPolicyDto>('/api/omniwork/permissions/policies', payload);
    return res.data;
  },
  async seedPermissionPolicies() {
    const res = await axios.post<{ addedCount: number }>('/api/omniwork/permissions/policies/seed-defaults');
    return res.data;
  },
  async resolvePermissionPolicy(payload: { targetCode: string; callerRole: string; callerOrgTier: string }) {
    const res = await axios.post<{ effectiveFlags: string; appliedPolicyChain: string[]; reason: string }>('/api/omniwork/permissions/resolve', payload);
    return res.data;
  },
};
