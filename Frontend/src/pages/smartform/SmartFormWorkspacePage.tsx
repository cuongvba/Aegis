import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { FileText, ScanLine, Plus, Download, ShieldCheck, FolderTree, CheckCircle2, Sparkles } from 'lucide-react';
import { LanguageSwitcher } from '@/widgets/app-header/LanguageSwitcher';
import { smartFormApi, SmartFormTemplateDto, DocumentTaxonomyNodeDto } from '@/components/smartform/smartFormApi';
import { SmartFormV2BridgePanel } from '@/components/smartform/SmartFormV2BridgePanel';
import { AssetAccountingPanel } from '@/components/smartform/AssetAccountingPanel';

interface TableRow {
  ServiceName: string;
  AccountNo: string;
  FeeRate: string;
}

export const SmartFormWorkspacePage: React.FC = () => {
  const { t } = useTranslation('smartform');
  const [templates, setTemplates] = useState<SmartFormTemplateDto[]>([]);
  const [taxonomy, setTaxonomy] = useState<DocumentTaxonomyNodeDto[]>([]);
  const [documents, setDocuments] = useState<any[]>([]);
  const [inspections, setInspections] = useState<any[]>([]);

  const [selectedTpl, setSelectedTpl] = useState('HD_DV_TAI_KHOAN');
  const [nfcPayload, setNfcPayload] = useState('079092001234|123456789|NGUYEN VAN AN|15081992|NAM|123 NGUYEN HUE Q1 TPHCM|12042022');
  const [customerVars, setCustomerVars] = useState<Record<string, string>>({
    'Customer.FullName': 'NGUYEN VAN AN',
    'Customer.CccdNumber': '079092001234',
    'Customer.Address': '123 NGUYEN HUE Q1 TPHCM',
    'Org.Name': 'CN SAI GON',
  });
  const [rows, setRows] = useState<TableRow[]>([
    { ServiceName: 'eKYC SmartAccount', AccountNo: '1008899001', FeeRate: '0 VND' },
    { ServiceName: 'SMS Banking Plus', AccountNo: '1008899001', FeeRate: '11,000 VND' },
  ]);
  const [previewHtml, setPreviewHtml] = useState('');
  const [statusMsg, setStatusMsg] = useState('');

  // OU/Group CRUDAPIE checker state
  const [callerOu, setCallerOu] = useState('OU_TELLER');
  const [callerGroups, setCallerGroups] = useState('GRP_SME_RM,GRP_OPS');
  const [isApprovedLocked, setIsApprovedLocked] = useState(false);
  const [permResult, setPermResult] = useState<{ effectiveMask: string; allowedActions: string[] } | null>(null);

  const loadAll = async () => {
    try {
      const [tpls, tax, docs, insps] = await Promise.all([
        smartFormApi.listTemplates(),
        smartFormApi.listTaxonomy(),
        smartFormApi.listDocuments(),
        smartFormApi.listInspections(),
      ]);
      setTemplates(tpls);
      setTaxonomy(tax);
      setDocuments(docs);
      setInspections(insps);
      if (tpls.length > 0 && !tpls.some(x => x.templateCode === selectedTpl)) {
        setSelectedTpl(tpls[0].templateCode);
      }
    } catch (e: any) {
      setStatusMsg(e?.message || 'Load failed');
    }
  };

  useEffect(() => {
    loadAll();
  }, []);

  const handleSeed = async () => {
    const res = await smartFormApi.seedDefaults();
    setStatusMsg(`Seeded: ${res.templatesAdded} templates, ${res.taxonomyAdded} nodes`);
    await loadAll();
  };

  const handleParseNfc = async () => {
    const res = await smartFormApi.parseNfcCccd(nfcPayload);
    if (res?.profile) {
      setCustomerVars(prev => ({
        ...prev,
        'Customer.FullName': res.profile.fullName || prev['Customer.FullName'],
        'Customer.CccdNumber': res.profile.cccdNumber || prev['Customer.CccdNumber'],
        'Customer.Address': res.profile.permanentAddress || prev['Customer.Address'],
      }));
      setStatusMsg(`NFC/QR CCCD OK: ${res.profile.fullName} (${res.asset?.assetCode || ''})`);
    }
    await loadAll();
  };

  const handlePreview = async () => {
    const res = await smartFormApi.renderHtml({
      templateCode: selectedTpl,
      variables: customerVars,
      tables: { Services: rows as unknown as Record<string, string>[] },
    });
    setPreviewHtml(res.html);
  };

  const handleDownloadDocx = async () => {
    const blob = await smartFormApi.downloadDocx({
      templateCode: selectedTpl,
      variables: customerVars,
      tables: { Services: rows as unknown as Record<string, string>[] },
    });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `${selectedTpl}.docx`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const handleSaveDoc = async () => {
    const doc = await smartFormApi.createDocument({
      title: `${selectedTpl} - ${customerVars['Customer.FullName'] || 'Customer'}`,
      docSubType: 'CONTRACT',
      parentPath: '/OP/KH/PRF/HD',
      orgTier: 'BR_L1',
      custodian: 'Teller01',
      supervisor: 'KSV01',
      policyCode: 'POL_CONTRACT_STD',
    });
    setStatusMsg(`Created Document Asset: ${doc.assetCode}`);
    await loadAll();
  };

  const handleInspect = async (assetId: string) => {
    const code = inspections[0]?.checklistCode || 'CHK_CONTRACT_BASIC';
    const res = await smartFormApi.inspectDocument(assetId, code, [
      { criterionKey: 'C1_ID_MATCH', passed: true },
      { criterionKey: 'C2_SIGN_STAMP', passed: false, note: 'Missing branch stamp' },
    ]);
    setStatusMsg(`Inspection ${res.overallPassed ? 'PASSED' : 'DEFECT'}: ${res.defectsCreated} defects`);
    await loadAll();
  };

  const handleCheckPerm = async () => {
    const res = await smartFormApi.checkPermission({
      policyMap: {
        'OU:OU_TELLER': 'CRU',
        'GRP:GRP_SME_RM': 'CRUD',
        'OU:OU_AUDIT': 'RIE',
        'ROLE:TENANT_ADMIN': 'CRUDAPIE',
      },
      callerOu,
      callerGroups: callerGroups.split(',').map(s => s.trim()).filter(Boolean),
      callerRole: 'USER',
      isApprovedLocked,
    });
    setPermResult(res);
  };

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100 p-4 md:p-6 space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4 border-b border-slate-800 pb-4">
        <div className="flex items-center gap-3">
          <FileText className="w-7 h-7 text-cyan-400" />
          <div>
            <h1 className="text-xl font-bold tracking-tight">{t('title')}</h1>
            <p className="text-xs text-slate-400">{t('subtitle')}</p>
          </div>
        </div>
        <div className="flex items-center gap-3">
          <button onClick={handleSeed} className="px-3 py-1.5 rounded-lg bg-cyan-600 hover:bg-cyan-500 text-xs font-semibold flex items-center gap-1.5">
            <Sparkles className="w-3.5 h-3.5" /> {t('seedBtn')}
          </button>
          <LanguageSwitcher />
        </div>
      </header>

      {statusMsg && (
        <div className="px-4 py-2 rounded-lg bg-emerald-950/60 border border-emerald-700/50 text-emerald-300 text-xs">{statusMsg}</div>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <section className="rounded-xl bg-slate-900/70 border border-slate-800 p-4 space-y-3">
          <div className="flex items-center gap-2 text-sm font-semibold text-cyan-300">
            <ScanLine className="w-4 h-4" /> {t('nfcTitle')}
          </div>
          <textarea
            value={nfcPayload}
            onChange={e => setNfcPayload(e.target.value)}
            rows={2}
            className="w-full rounded-lg bg-slate-950 border border-slate-700 p-2 text-xs font-mono"
          />
          <div className="flex flex-wrap gap-2 items-center">
            <button onClick={handleParseNfc} className="px-3 py-1.5 rounded-lg bg-indigo-600 hover:bg-indigo-500 text-xs font-semibold">
              {t('nfcBtn')}
            </button>
            <select
              value={selectedTpl}
              onChange={e => setSelectedTpl(e.target.value)}
              className="rounded-lg bg-slate-950 border border-slate-700 px-2.5 py-1.5 text-xs"
            >
              {templates.map(tpl => (
                <option key={tpl.templateCode} value={tpl.templateCode}>{tpl.name} ({tpl.templateCode})</option>
              ))}
            </select>
          </div>
          <div className="grid grid-cols-2 gap-2 text-xs">
            {Object.entries(customerVars).map(([k, v]) => (
              <div key={k} className="bg-slate-950/70 border border-slate-800 rounded p-2">
                <div className="text-[10px] text-slate-400">{k}</div>
                <input
                  value={v}
                  onChange={e => setCustomerVars(prev => ({ ...prev, [k]: e.target.value }))}
                  className="w-full bg-transparent text-slate-100 outline-none mt-0.5"
                />
              </div>
            ))}
          </div>
        </section>

        <section className="rounded-xl bg-slate-900/70 border border-slate-800 p-4 space-y-3">
          <div className="flex items-center justify-between">
            <span className="text-sm font-semibold text-amber-300">{t('tableTitle')}</span>
            <button
              onClick={() => setRows(r => [...r, { ServiceName: 'New Service', AccountNo: '1000000', FeeRate: '0 VND' }])}
              className="px-2.5 py-1 rounded bg-slate-800 hover:bg-slate-700 text-xs flex items-center gap-1"
            >
              <Plus className="w-3.5 h-3.5" /> {t('addRowBtn')}
            </button>
          </div>
          <div className="space-y-1.5 max-h-40 overflow-y-auto">
            {rows.map((r, idx) => (
              <div key={idx} className="grid grid-cols-3 gap-2 text-xs">
                <input value={r.ServiceName} onChange={e => setRows(prev => prev.map((x, i) => i === idx ? { ...x, ServiceName: e.target.value } : x))} className="bg-slate-950 border border-slate-700 rounded px-2 py-1" />
                <input value={r.AccountNo} onChange={e => setRows(prev => prev.map((x, i) => i === idx ? { ...x, AccountNo: e.target.value } : x))} className="bg-slate-950 border border-slate-700 rounded px-2 py-1" />
                <input value={r.FeeRate} onChange={e => setRows(prev => prev.map((x, i) => i === idx ? { ...x, FeeRate: e.target.value } : x))} className="bg-slate-950 border border-slate-700 rounded px-2 py-1" />
              </div>
            ))}
          </div>
          <div className="flex flex-wrap gap-2 pt-2">
            <button onClick={handlePreview} className="px-3 py-1.5 rounded-lg bg-cyan-600 hover:bg-cyan-500 text-xs font-semibold">{t('previewBtn')}</button>
            <button onClick={handleDownloadDocx} className="px-3 py-1.5 rounded-lg bg-emerald-600 hover:bg-emerald-500 text-xs font-semibold flex items-center gap-1">
              <Download className="w-3.5 h-3.5" /> {t('downloadDocxBtn')}
            </button>
            <button onClick={handleSaveDoc} className="px-3 py-1.5 rounded-lg bg-violet-600 hover:bg-violet-500 text-xs font-semibold">{t('saveDocBtn')}</button>
          </div>
          {previewHtml && <div className="p-3 rounded-lg bg-white text-slate-900 text-xs overflow-auto max-h-40" dangerouslySetInnerHTML={{ __html: previewHtml }} />}
        </section>

        <section className="rounded-xl bg-slate-900/70 border border-slate-800 p-4 space-y-3">
          <div className="flex items-center gap-2 text-sm font-semibold text-emerald-300">
            <FolderTree className="w-4 h-4" /> {t('taxonomyTitle')} ({taxonomy.length})
          </div>
          <div className="flex flex-wrap gap-1.5">
            {taxonomy.map(n => (
              <span key={n.nodeCode} className="px-2 py-0.5 rounded bg-slate-800 text-[11px] border border-slate-700">
                {n.nodeCode}: {n.displayName}
              </span>
            ))}
          </div>
          <div className="space-y-1.5 max-h-40 overflow-y-auto">
            {documents.map((d: any) => (
              <div key={d.id} className="flex items-center justify-between bg-slate-950/70 border border-slate-800 rounded px-3 py-1.5 text-xs">
                <div>
                  <span className="font-mono text-cyan-400 mr-2">{d.assetCode}</span>
                  <span>{d.name}</span>
                </div>
                <button onClick={() => handleInspect(d.id)} className="px-2 py-1 rounded bg-amber-600 hover:bg-amber-500 text-[11px] flex items-center gap-1">
                  <CheckCircle2 className="w-3 h-3" /> {t('inspectBtn')}
                </button>
              </div>
            ))}
          </div>
        </section>

        <section className="rounded-xl bg-slate-900/70 border border-slate-800 p-4 space-y-3">
          <div className="flex items-center gap-2 text-sm font-semibold text-rose-300">
            <ShieldCheck className="w-4 h-4" /> {t('ouGroupTitle')}
          </div>
          <div className="grid grid-cols-2 gap-2 text-xs">
            <input value={callerOu} onChange={e => setCallerOu(e.target.value)} placeholder="OU" className="bg-slate-950 border border-slate-700 rounded px-2 py-1.5" />
            <input value={callerGroups} onChange={e => setCallerGroups(e.target.value)} placeholder="Groups" className="bg-slate-950 border border-slate-700 rounded px-2 py-1.5" />
          </div>
          <label className="flex items-center gap-2 text-xs text-slate-300">
            <input type="checkbox" checked={isApprovedLocked} onChange={e => setIsApprovedLocked(e.target.checked)} />
            Approved Locked (Freeze U/D)
          </label>
          <button onClick={handleCheckPerm} className="px-3 py-1.5 rounded-lg bg-rose-600 hover:bg-rose-500 text-xs font-semibold">Evaluate CRUDAPIE</button>
          {permResult && (
            <div className="p-2.5 rounded bg-slate-950 border border-slate-800 text-xs font-mono">
              Mask: <span className="text-emerald-400">{permResult.effectiveMask}</span> | Actions: {permResult.allowedActions.join(', ')}
            </div>
          )}
        </section>
      </div>

      <SmartFormV2BridgePanel onDataIngested={loadAll} />
      <AssetAccountingPanel />
    </div>
  );
};
