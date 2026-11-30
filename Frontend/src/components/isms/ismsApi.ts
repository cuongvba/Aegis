import api from '@/services/api';

export interface IsmsControlItem {
  controlId: string;
  theme: string;
  title: string;
  applicable: boolean;
  status: string;
  evidenceSource: string;
  autoEvidence: boolean;
}

export interface IsmsAssetItem {
  id: string;
  assetCode?: string;
  name: string;
  category: string;
  classification: string;
  location?: string;
  warrantyStatus?: string;
  systemName?: string;
  owner: string;
  controlNote: string;
  inServerRoom?: boolean;
  monitoringProfile?: 'NONE' | 'PMC_02' | 'PMC_02_AND_AD_06';
  lifecycleHistory?: string[];
}

export interface IsmsRiskItem {
  id: string;
  title: string;
  assetName: string;
  likelihood: number;
  impact: number;
  controlEffectiveness: number;
  rawScore: number;
  residualScore: number;
  riskLevel: string;
  requiresRtp: boolean;
  treatmentOwner: string;
  dueDate: string;
  status: string;
  auditSeal: string;
}

export interface IsmsIncidentItem {
  id: string;
  title: string;
  description: string;
  severity: string;
  affectedAppCode?: string;
  escalationLevel?: string;
  impactedSystems?: string[];
  applicableLegalDocs?: string[];
  impactedAccountsCount?: number;
  assignee: string;
  dueDate: string;
  mappedControls: string[];
  containmentAction: string;
  capaChecklist: string[];
  status: string;
  auditSeal: string;
}

export interface LegalDocItem {
  id: string;
  category: string;
  docNumber: string;
  title: string;
  systemScope: string;
  issuedDate: string;
  issuer: string;
  summary?: string;
  hierarchyTier?: string;
  linkedDispatchId?: string;
  electronicDocUrl?: string;
  isApprovedLocked?: boolean;
  auditSeal?: string;
}

export interface CallerCrudapRights {
  role: string;
  canCreate: boolean;
  canRead: boolean;
  canUpdate: boolean;
  canDelete: boolean;
  canApprove: boolean;
}

export interface IsmsOverviewResponse {
  standard: string;
  compliancePercent: number;
  totpEnabledCount: number;
  highRiskCount: number;
  openIncidentCount: number;
  callerCrudap?: CallerCrudapRights;
  controls: IsmsControlItem[];
  assets: IsmsAssetItem[];
  risks: IsmsRiskItem[];
  incidents: IsmsIncidentItem[];
  legalDocs?: LegalDocItem[];
}

export const ismsApi = {
  async getOverview(scopeTier = 'TRAN_OFFICE'): Promise<IsmsOverviewResponse> {
    const res = await api.get<IsmsOverviewResponse>('/api/isms/overview', { params: { scopeTier } });
    return res.data;
  },
  async saveAsset(payload: Partial<IsmsAssetItem>) {
    const res = await api.post('/api/isms/assets', payload);
    return res.data;
  },
  async importAssetsExcel(file: File) {
    const form = new FormData();
    form.append('file', file);
    const res = await api.post('/api/isms/assets/import-excel', form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },
  async exportAssetsExcel() {
    const res = await api.get('/api/isms/assets/export-excel', { responseType: 'blob' });
    const url = URL.createObjectURL(res.data);
    const a = document.createElement('a');
    a.href = url;
    a.download = `DanhMucTaiSanCNTT_${new Date().toISOString().slice(0, 10)}.xlsx`;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
  },
  async importLegalDocsDocx(file: File) {
    const form = new FormData();
    form.append('file', file);
    const res = await api.post('/api/isms/legal-docs/import-docx', form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },
  async saveLegalDoc(payload: Partial<LegalDocItem>) {
    const res = await api.post('/api/isms/legal-docs', payload);
    return res.data;
  },
  async deleteLegalDoc(id: string) {
    const res = await api.delete(`/api/isms/legal-docs/${id}`);
    return res.data;
  },
  async approveLegalDoc(id: string, totpCode?: string) {
    const res = await api.post(`/api/isms/legal-docs/${id}/approve`, { totpCode });
    return res.data;
  },
  async linkLegalDocDispatch(id: string) {
    const res = await api.post(`/api/isms/legal-docs/${id}/link-dispatch`);
    return res.data;
  },
  async importPhapLyAppExcel(file: File) {
    const form = new FormData();
    form.append('file', file);
    const res = await api.post('/api/isms/import-phap-ly-app', form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },
  async saveRisk(payload: Partial<IsmsRiskItem>) {
    const res = await api.post('/api/isms/risks', payload);
    return res.data;
  },
  async approveRisk(id: string, totpCode?: string) {
    const res = await api.post(`/api/isms/risks/${id}/approve`, { totpCode });
    return res.data;
  },
  async toggleSoa(payload: { controlId: string; status: string; applicable: boolean; evidenceSource: string }) {
    const res = await api.post('/api/isms/soa/toggle', payload);
    return res.data;
  },
  async saveIncident(payload: Partial<IsmsIncidentItem>) {
    const res = await api.post('/api/isms/incidents', payload);
    return res.data;
  },
  async closeIncident(id: string, totpCode?: string) {
    const res = await api.post(`/api/isms/incidents/${id}/close`, { totpCode });
    return res.data;
  },
  async copilot(description: string) {
    const res = await api.post('/api/isms/copilot', { description });
    return res.data;
  },
  async exportAudit() {
    const res = await api.get('/api/isms/audit-export');
    return res.data;
  },
  async publishPolicy() {
    const res = await api.post('/api/isms/publish-policy');
    return res.data;
  },
  async triggerUnifiedItOperation(payload: {
    operationType: 'DAILY_CHECK' | 'BACKUP_PMC03' | 'CHANGE_PMC04' | 'MAINT_BTTB01' | 'AD_ADMIN_AD06';
    operatorName: string;
    targetName: string;
    assetId?: string;
    actionDetail?: string;
    temperature?: string;
    humidity?: string;
    equipmentHealth?: string;
    adHealth?: string;
    backupType?: string;
    mode?: string;
    enteredPmc?: boolean;
    issueNote?: string;
    evidenceImageBase64?: string;
    serverChecks?: { assetCode: string; assetName: string; status: string; issueTags?: string[]; note?: string }[];
    pmc02Checks?: { assetCode: string; deviceName: string; status: string; checkContent: string; evidenceSummary: string; evidenceDataUrl?: string }[];
    ad06Checks?: { assetCode: string; serverName: string; checkContent: string; status: string; evidenceSummary: string; evidenceDataUrl?: string; executor: string; executedAt: string; recommendation: string }[];
    totpCode?: string;
  }) {
    const res = await api.post('/api/isms/it-events/operation', payload);
    return res.data;
  },
  async getAd06Checklists(): Promise<Record<string, string[]>> {
    const res = await api.get('/api/isms/ad06-checklists');
    return res.data;
  },
  async saveAd06Checklist(assetCode: string, items: string[]) {
    const res = await api.post('/api/isms/ad06-checklists', { assetCode, items });
    return res.data;
  },
  async getItSchedules() {
    const res = await api.get('/api/isms/it-schedules');
    return res.data;
  },
  async saveItSchedule(ledgerId: string, cadence: string) {
    const res = await api.post('/api/isms/it-schedules', { ledgerId, cadence });
    return res.data;
  },
  async analyzeHardwarePhoto(payload: {
    sceneType: 'DOOR' | 'CAMERA' | 'THERMOMETER' | 'DEVICE_LED';
    deviceName?: string;
    redPct: number;
    amberPct: number;
    greenPct: number;
    brightness: number;
    imageBase64?: string;
  }) {
    const res = await api.post('/api/isms/it-events/analyze-photo', payload);
    return res.data;
  },
  async triggerServerRoomVisit(payload: {
    visitorName: string;
    purpose: string;
    temperature: string;
    humidity: string;
    bringDevice: boolean;
    deviceNameAndSerial?: string;
    isMaintenance: boolean;
    systemName?: string;
    totpCode?: string;
  }) {
    const res = await api.post('/api/isms/it-events/server-room-visit', payload);
    return res.data;
  },
  async triggerAssetLifecycle(
    assetId: string,
    payload: {
      eventType: 'HANDOVER_INSTALL' | 'MAINTENANCE' | 'GATE_OUT' | 'DISPOSE';
      newLocation?: string;
      newOwner?: string;
      performedBy?: string;
      mode?: string;
      note?: string;
      totpCode?: string;
    },
  ) {
    const res = await api.post(`/api/isms/assets/${assetId}/lifecycle-event`, payload);
    return res.data;
  },
  async syncUnifiedGraph() {
    const res = await api.post<{ syncedAssets: number; builtRelations: number }>('/api/isms/unified-assets/sync');
    return res.data;
  },
  async getUnifiedAssetGraph(idOrCode: string) {
    const res = await api.get(`/api/isms/unified-assets/${encodeURIComponent(idOrCode)}/graph`);
    return res.data;
  },
  async saveUnifiedAsset(payload: Record<string, unknown>) {
    const res = await api.post('/api/isms/unified-assets', payload);
    return res.data;
  },
  async getAssetSchemas(subType: string) {
    const res = await api.get('/api/isms/unified-assets/schemas', { params: { subType } });
    return res.data;
  },
  async saveAssetSchema(payload: {
    subType: string;
    fieldKey: string;
    label: string;
    dataType: string;
    options?: string[];
    excelHeader?: string;
    showInTable?: boolean;
    displayOrder?: number;
  }) {
    const res = await api.post('/api/isms/unified-assets/schemas', payload);
    return res.data;
  },
  async listDynamicLedgerTemplates(): Promise<{
    id: string;
    templateCode: string;
    categoryGroup: string;
    title: string;
    emoji: string;
    isItOrIsoIsolated: boolean;
    defaultCadence: string;
    columnsJson: string;
    sampleRowsJson: string;
  }[]> {
    const res = await api.get('/api/isms/ledger-templates');
    return res.data;
  },
  async saveDynamicLedgerTemplate(payload: {
    templateCode: string;
    categoryGroup: string;
    title: string;
    emoji?: string;
    isItOrIsoIsolated?: boolean;
    defaultCadence?: string;
    columnsJson: string;
    sampleRowsJson?: string;
  }) {
    const res = await api.post('/api/isms/ledger-templates', payload);
    return res.data;
  },
  async seedOperationsLedgerTemplates(): Promise<{ addedCount: number; assetsRegistered?: number; totalTemplates: number }> {
    const res = await api.post('/api/isms/ledger-templates/seed-ops');
    return res.data;
  },
  async listLedgerAssets(): Promise<{ id: string; assetCode: string; orgTier: string; name: string; ownerUnit: string; custodian: string; controlNote: string; auditSeal: string }[]> {
    const res = await api.get('/api/isms/ledger-assets');
    return res.data;
  },
  async registerLedgerAsAsset(payload: Record<string, unknown>) {
    const res = await api.post('/api/isms/ledger-assets/register', payload);
    return res.data;
  },
};
