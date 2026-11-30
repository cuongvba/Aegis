import api from '@/services/api';

export interface SmartFormTemplateDto {
  id: string;
  templateCode: string;
  docSubType: string;
  name: string;
  outputFormat: string;
  bodyTemplate: string;
  defaultApprovalMode: string;
  defaultPolicyCode: string;
}

export interface DocumentTaxonomyNodeDto {
  id: string;
  nodeCode: string;
  displayName: string;
  parentNodeCode: string;
  defaultPolicyCode: string;
  defaultInspectionCode: string;
  displayOrder: number;
}

export const smartFormApi = {
  async seedDefaults() {
    const res = await api.post('/api/smart-form/seed-defaults');
    return res.data;
  },
  async listTemplates(): Promise<SmartFormTemplateDto[]> {
    const res = await api.get('/api/smart-form/templates');
    return res.data;
  },
  async listTaxonomy(): Promise<DocumentTaxonomyNodeDto[]> {
    const res = await api.get('/api/smart-form/taxonomy');
    return res.data;
  },
  async parseNfcCccd(rawPayload: string, orgTier = 'BR_L1') {
    const res = await api.post('/api/smart-form/nfc-cccd/parse', { rawPayload, orgTier });
    return res.data;
  },
  async renderHtml(payload: {
    templateCode: string;
    variables: Record<string, string>;
    tables: Record<string, Record<string, string>[]>;
  }): Promise<{ html: string }> {
    const res = await api.post('/api/smart-form/render', { ...payload, outputFormat: 'HTML' });
    return res.data;
  },
  async downloadDocx(payload: {
    templateCode: string;
    variables: Record<string, string>;
    tables: Record<string, Record<string, string>[]>;
  }): Promise<Blob> {
    const res = await api.post('/api/smart-form/render', { ...payload, outputFormat: 'DOCX' }, { responseType: 'blob' });
    return res.data;
  },
  async listDocuments(pathPrefix?: string) {
    const res = await api.get('/api/smart-form/documents', { params: { pathPrefix } });
    return res.data;
  },
  async createDocument(payload: {
    title: string;
    docSubType: string;
    parentPath: string;
    orgTier: string;
    custodian: string;
    supervisor: string;
    policyCode: string;
  }) {
    const res = await api.post('/api/smart-form/documents', payload);
    return res.data;
  },
  async listInspections() {
    const res = await api.get('/api/smart-form/inspections');
    return res.data;
  },
  async inspectDocument(assetId: string, checklistCode: string, items: { criterionKey: string; passed: boolean; note?: string }[]) {
    const res = await api.post(`/api/smart-form/documents/${assetId}/inspect`, { checklistCode, items });
    return res.data;
  },
  async checkPermission(payload: {
    policyMap: Record<string, string>;
    callerOu?: string;
    callerGroups?: string[];
    callerRole?: string;
    isApprovedLocked: boolean;
  }) {
    const res = await api.post('/api/smart-form/permissions/check', payload);
    return res.data;
  },
  async transpileHtml5(legacyTemplate: string) {
    const res = await api.post('/api/smart-form/transpile-html5', { legacyTemplate });
    return res.data;
  },
  async renderV2(payload: {
    html5Ir: string;
    outputFormat: 'HTML5' | 'XLSX';
    variables: Record<string, string>;
    tables?: Record<string, Record<string, string>[]>;
    sheetTitle?: string;
    headers?: string[];
    sumColumns?: string[];
  }) {
    if (payload.outputFormat === 'XLSX') {
      const res = await api.post('/api/smart-form/render-v2', payload, { responseType: 'blob' });
      return res.data;
    }
    const res = await api.post('/api/smart-form/render-v2', payload);
    return res.data;
  },
  async profileCsv(csvContent: string) {
    const res = await api.post('/api/smart-form/data-bridge/profile-csv', { csvContent });
    return res.data;
  },
  async ingestCsvData(payload: {
    profileCode: string;
    targetSubType: string;
    orgTier: string;
    csvContent: string;
  }) {
    const res = await api.post('/api/smart-form/data-bridge/ingest', payload);
    return res.data;
  },
};
