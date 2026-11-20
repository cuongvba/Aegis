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
};
