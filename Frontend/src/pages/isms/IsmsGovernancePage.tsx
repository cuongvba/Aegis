import React, { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { Home, ShieldCheck, Sparkles, Lock, CheckCircle2, Plus } from 'lucide-react';
import { LanguageSwitcher } from '@/widgets/app-header/LanguageSwitcher';
import { ismsApi, type IsmsOverviewResponse } from '@/components/isms/ismsApi';
import { omniworkApi } from '@/components/omniwork/omniworkApi';
import { IsmsOverviewCards } from '@/components/isms/IsmsOverviewCards';
import { ItAutomationPanel } from '@/components/isms/ItAutomationPanel';
import { IsmsLegalHierarchyPanel } from '@/components/isms/IsmsLegalHierarchyPanel';
import { UnifiedAssetDetailModal } from '@/components/isms/UnifiedAssetDetailModal';
import { AssetSchemaManagerModal } from '@/components/isms/AssetSchemaManagerModal';
import { IsmsItLedgerViewer } from '@/components/isms/IsmsItLedgerViewer';
import { IsmsWeeklyOpsBanner } from '@/components/isms/IsmsWeeklyOpsBanner';
import { IsmsPeriodicReminderBar } from '@/components/isms/IsmsPeriodicReminderBar';
import { type SmartLedgerDoc } from '@/components/ledger/smartLedgerRegistry';

type TabKey = 'IT_OPS' | 'ASSETS' | 'RISKS' | 'INCIDENTS' | 'SOA';

export const IsmsGovernancePage: React.FC = () => {
  const { t } = useTranslation('isms');
  const navigate = useNavigate();
  const [data, setData] = useState<IsmsOverviewResponse | null>(null);
  const [tab, setTab] = useState<TabKey>('IT_OPS');
  const [scopeTier, setScopeTier] = useState('TRAN_OFFICE');
  const [assetCat, setAssetCat] = useState('ALL');
  const [soaTheme, setSoaTheme] = useState('ALL');
  const [soaQuery, setSoaQuery] = useState('');
  const [totpCode, setTotpCode] = useState('');
  const [notice, setNotice] = useState('');
  const [selectedAssetCode, setSelectedAssetCode] = useState<string | null>(null);
  const [schemaModalOpen, setSchemaModalOpen] = useState(false);
  const [itLedgers, setItLedgers] = useState<SmartLedgerDoc[]>([]);
  const [ledgerRefreshKey, setLedgerRefreshKey] = useState(0);
  const mainPanelRef = useRef<HTMLDivElement>(null);

  // Quick form states
  const [assetName, setAssetName] = useState('');
  const [assetClass, setAssetClass] = useState('CONFIDENTIAL');
  const [riskTitle, setRiskTitle] = useState('');
  const [likelihood, setLikelihood] = useState(4);
  const [impact, setImpact] = useState(4);
  const [incTitle, setIncTitle] = useState('');
  const [incDesc, setIncDesc] = useState('');
  const [incSeverity, setIncSeverity] = useState('P2');
  const [incAppCode, setIncAppCode] = useState('IPCAS');

  const load = async (tier = scopeTier) => {
    try {
      setData(await ismsApi.getOverview(tier));
    } catch { /* ignore */ }
  };

  useEffect(() => { void load(scopeTier); }, [scopeTier]);

  const handleExport = async () => {
    const res = await ismsApi.exportAudit();
    const blob = new Blob([JSON.stringify(res, null, 2)], { type: 'application/json' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `Aegis-ISO27001-Audit-${new Date().toISOString().slice(0, 10)}.json`;
    a.click();
    URL.revokeObjectURL(url);
    setNotice(`Đã xuất Hồ sơ Audit (SHA-256: ${String(res.sha256Seal).slice(0, 16)}...)`);
  };

  const addAsset = async () => {
    if (!assetName.trim()) return;
    await ismsApi.saveAsset({ name: assetName.trim(), classification: assetClass, category: 'DATA', owner: 'CISO / CNTT' });
    setAssetName('');
    await load();
  };

  const addRisk = async () => {
    if (!riskTitle.trim()) return;
    const saved = await ismsApi.saveRisk({ title: riskTitle.trim(), likelihood, impact, controlEffectiveness: 0.5, treatmentOwner: 'Phòng CNTT & ATTT' });
    setRiskTitle('');
    setNotice(saved.requiresRtp ? `Rủi ro ${saved.riskLevel} (${saved.rawScore}/25) — Đã tự động tạo RTP & đồng bộ /work-ledger!` : 'Đã lưu hồ sơ rủi ro.');
    await load();
  };

  const approveRisk = async (id: string) => {
    try {
      await ismsApi.approveRisk(id, totpCode.trim() || undefined);
      setTotpCode('');
      setNotice('Đã phê duyệt chấp nhận/đóng rủi ro (SHA-256 Sealed).');
      await load();
    } catch (e: any) {
      setNotice(e?.response?.data?.error ?? 'Cần mã Authenticator (2FA) hợp lệ.');
    }
  };

  const addIncident = async () => {
    if (!incTitle.trim()) return;
    const saved = await ismsApi.saveIncident({
      title: incTitle.trim(),
      description: incDesc.trim(),
      severity: incSeverity,
      affectedAppCode: incAppCode.trim(),
      assignee: 'Đội Ứng cứu Sự cố',
    });
    setIncTitle('');
    setIncDesc('');
    setNotice(`Sự cố ${saved.severity} (${saved.escalationLevel}) — Hệ thống liên đới: ${saved.impactedSystems?.join(', ') || 'Không'} • TK bị ảnh hưởng: ${saved.impactedAccountsCount ?? 0}`);
    await load();
  };

  const closeIncident = async (id: string) => {
    try {
      await ismsApi.closeIncident(id, totpCode.trim() || undefined);
      setTotpCode('');
      setNotice('Đã nghiệm thu & đóng sự cố CAPA (SHA-256 Sealed).');
      await load();
    } catch (e: any) {
      setNotice(e?.response?.data?.error ?? 'Cần mã Authenticator (2FA) hợp lệ.');
    }
  };

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100 p-3 sm:p-5">
      <div className="max-w-[1550px] mx-auto space-y-4">
        <header className="rounded-2xl bg-slate-900 border border-slate-800 px-4 py-3 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-2.5">
            <button onClick={() => navigate('/')} className="inline-flex items-center gap-1 rounded-xl bg-slate-800 hover:bg-slate-700 border border-slate-700 px-3 py-2 text-xs font-bold">
              <Home className="w-4 h-4 text-sky-400" /> {t('header.home')}
            </button>
            <div>
              <h1 className="text-sm sm:text-base font-black text-white flex items-center gap-1.5">
                <ShieldCheck className="w-4 h-4 text-emerald-400" /> {t('header.title')}
              </h1>
              <p className="text-[11px] text-slate-400">{t('header.subtitle')}</p>
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2 text-xs">
            <LanguageSwitcher />
            <input
              value={totpCode}
              onChange={(e) => setTotpCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
              placeholder="2FA TOTP..."
              maxLength={6}
              className="w-32 rounded-xl bg-slate-950 border border-emerald-500/40 px-2.5 py-1.5 text-center font-mono font-bold tracking-widest text-white"
            />
            <button onClick={() => navigate('/mission-hub')} className="px-3 py-2 rounded-xl bg-amber-600/20 border border-amber-500/40 text-amber-300 font-bold">Mission Hub</button>
            <button onClick={async () => { const r = await ismsApi.publishPolicy(); setNotice(r.message); await load(); }} className="px-3 py-2 rounded-xl bg-emerald-600 text-white font-bold">Policy (A.5.1)</button>
            <button onClick={() => navigate('/dispatches')} className="px-3 py-2 rounded-xl bg-slate-800 text-slate-200 font-bold">/dispatches</button>
            <button onClick={() => navigate('/work-ledger')} className="px-3 py-2 rounded-xl bg-indigo-600 text-white font-bold">/work-ledger</button>
            <button
              onClick={async () => {
                const res = await omniworkApi.createIsmsItsm({
                  title: 'ITSM Request from ISMS (/isms)',
                  description: 'ITSM ticket originated from Information Security Management.',
                  priority: 'HIGH',
                  slaTargetHours: 8,
                });
                setNotice(`ITSM ${res.itemCode} (IT_ISMS_ONLY) -> OmniWork OS.`);
              }}
              className="px-3 py-2 rounded-xl bg-amber-600 text-white font-bold"
            >
              + ITSM (IT_ISMS_ONLY)
            </button>
            <button onClick={() => navigate('/omniwork')} className="px-3 py-2 rounded-xl bg-sky-600 text-white font-bold">{t('header.omniwork')}</button>
          </div>
        </header>

        {notice && <div className="rounded-xl border border-indigo-500/30 bg-indigo-950/40 px-4 py-2 text-xs font-semibold text-indigo-200">{notice}</div>}

        {data && (
          <IsmsOverviewCards
            data={data}
            onExport={handleExport}
            onNavigateTab={(targetTab) => {
              setTab(targetTab);
              setTimeout(() => mainPanelRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' }), 50);
            }}
          />
        )}

        <div ref={mainPanelRef} className="flex flex-wrap items-center justify-between gap-3 rounded-2xl bg-slate-900 border border-slate-800 px-4 py-2.5 text-xs">
          <div className="flex flex-wrap items-center gap-2.5">
            <span className="font-black text-emerald-400 uppercase tracking-wider">Phân hệ / Loại Sổ ISMS:</span>
            <select
              value={tab}
              onChange={(e) => setTab(e.target.value as TabKey)}
              className="w-full sm:w-auto sm:min-w-[300px] max-w-full rounded-xl bg-slate-950 border border-emerald-500/40 px-3.5 py-2 font-black text-white"
            >
              <option value="IT_OPS">{t('tabs.IT_OPS')}</option>
              <option value="ASSETS">{t('tabs.ASSETS')} ({(data?.assets.length ?? 0) + (data?.legalDocs?.length ?? 0)})</option>
              <option value="RISKS">{t('tabs.RISKS')} ({data?.risks.length ?? 0})</option>
              <option value="INCIDENTS">{t('tabs.INCIDENTS')} ({data?.incidents.length ?? 0})</option>
              <option value="SOA">{t('tabs.SOA')}</option>
            </select>
          </div>
          <span className="text-[11px] text-slate-400">
            Tất cả Sổ IT &amp; ISO 27001 được cô lập bảo mật hoàn toàn tại /isms
          </span>
        </div>

        <div className="rounded-2xl bg-slate-900 border border-slate-800 p-4 text-xs space-y-3">
          {tab === 'IT_OPS' && (
            <div className="space-y-3">
              <IsmsPeriodicReminderBar refreshKey={ledgerRefreshKey} onNotice={setNotice} />
              <IsmsWeeklyOpsBanner
                ledgers={itLedgers}
                incidents={data?.incidents || []}
                totpCode={totpCode}
                onUpdated={async (msg) => { setNotice(msg); await load(); setLedgerRefreshKey((k) => k + 1); }}
              />
              <ItAutomationPanel
                totpCode={totpCode}
                assets={data?.assets || []}
                onSuccess={async (msg) => { setNotice(msg); await load(); setLedgerRefreshKey((k) => k + 1); }}
              />
              <IsmsItLedgerViewer refreshKey={ledgerRefreshKey} onLedgersLoaded={setItLedgers} />
            </div>
          )}
          {tab === 'SOA' && (
            <div className="flex flex-wrap items-center justify-between gap-2 pb-2 border-b border-slate-800">
              <div className="flex flex-wrap gap-1.5">
                {['ALL', 'A.5', 'A.6', 'A.7', 'A.8'].map((t) => (
                  <button key={t} onClick={() => setSoaTheme(t)} className={`px-2.5 py-1 rounded-lg font-bold ${soaTheme === t ? 'bg-sky-600 text-white' : 'bg-slate-950 text-slate-400'}`}>
                    {t === 'ALL' ? `Tất cả (${data?.controls.length ?? 93})` : t}
                  </button>
                ))}
              </div>
              <input value={soaQuery} onChange={(e) => setSoaQuery(e.target.value)} placeholder="Tìm control (VD: A.8.5, backup, privacy)..." className="w-64 rounded-xl bg-slate-950 border border-slate-700 px-3 py-1.5 text-white" />
            </div>
          )}
          {tab === 'SOA' && data?.controls
            .filter((c) => (soaTheme === 'ALL' || c.theme.startsWith(soaTheme)) && (!soaQuery.trim() || `${c.controlId} ${c.title} ${c.evidenceSource}`.toLowerCase().includes(soaQuery.toLowerCase())))
            .map((c) => (
              <div key={c.controlId} className="flex flex-wrap items-center justify-between gap-2 rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2.5">
                <div>
                  <div className="font-black text-white">{c.controlId} — {c.title}</div>
                  <div className="text-[11px] text-slate-400">{c.theme} • Bằng chứng: <span className="text-sky-300">{c.evidenceSource}</span></div>
                </div>
                <div className="flex items-center gap-2">
                  {c.autoEvidence && <span className="rounded-lg bg-emerald-500/20 px-2 py-0.5 text-[10px] font-bold text-emerald-300">Auto-Evidence</span>}
                  <select
                    value={c.status}
                    onChange={async (e) => { await ismsApi.toggleSoa({ controlId: c.controlId, status: e.target.value, applicable: c.applicable, evidenceSource: c.evidenceSource }); await load(); }}
                    className="rounded-lg bg-slate-900 border border-slate-700 px-2 py-1 font-bold text-slate-200"
                  >
                    <option value="VERIFIED_AUTO">VERIFIED_AUTO</option>
                    <option value="IMPLEMENTED">IMPLEMENTED</option>
                    <option value="IN_PROGRESS">IN_PROGRESS</option>
                    <option value="PLANNED">PLANNED</option>
                  </select>
                </div>
              </div>
            ))}

          {tab === 'ASSETS' && (
            <>
              <div className="flex flex-wrap items-center justify-between gap-2 pb-2 border-b border-slate-800">
                <div className="flex flex-wrap gap-1.5">
                  {[
                    ['ALL', `Tất cả (${data?.assets.length ?? 0})`],
                    ['SYSTEM', '1. Hệ thống (Mẫu 01)'],
                    ['SOFTWARE', '2. Phần mềm & App (Mẫu 02)'],
                    ['PHYSICAL', '3. Vật lý & PC (Mẫu 03)'],
                    ['PMC_ONLY', '🛡️ Thiết bị trong PMC (PMC-02/AD-06)'],
                    ['DATA', '4. Dữ liệu (Mẫu 04)'],
                    ['LEGAL', `5. Văn bản Pháp lý (${data?.legalDocs?.length ?? 0})`],
                  ].map(([k, lbl]) => (
                    <button key={k} onClick={() => setAssetCat(k)} className={`px-2.5 py-1 rounded-lg font-bold ${assetCat === k ? 'bg-sky-600 text-white' : 'bg-slate-950 text-slate-400'}`}>{lbl}</button>
                  ))}
                </div>
                <div className="flex flex-wrap gap-2">
                  <label className="cursor-pointer rounded-xl bg-amber-600 hover:bg-amber-500 px-3 py-1.5 font-black text-white">
                    Import DanhMucTaiSanCNTT.xlsx
                    <input type="file" accept=".xlsx" className="hidden" onChange={async (e) => {
                      const f = e.target.files?.[0];
                      if (!f) return;
                      const res = await ismsApi.importAssetsExcel(f);
                      e.target.value = '';
                      setNotice(`Đã nạp ${res.importedCount} TSCNTT (HTTT: ${res.systemsCount}, PM: ${res.softwareCount}, Vật lý: ${res.physicalCount} [PC/Laptop: ${res.pcCount ?? 0}], Dữ liệu: ${res.dataCount}) • Cảnh báo hết BH: ${res.outOfWarrantyCount}`);
                      await load();
                    }} />
                  </label>
                  <button
                    onClick={() => void ismsApi.exportAssetsExcel()}
                    className="rounded-xl bg-emerald-600 hover:bg-emerald-500 px-3 py-1.5 font-black text-white"
                  >
                    Xuất DanhMucTaiSanCNTT.xlsx
                  </button>
                  <button
                    onClick={async () => {
                      const r = await ismsApi.syncUnifiedGraph();
                      setNotice(`Đã đồng bộ ${r.syncedAssets} tài sản hợp nhất & ${r.builtRelations} cạnh đồ thị (/dispatches & /app-vault).`);
                    }}
                    className="rounded-xl bg-sky-600 hover:bg-sky-500 px-3 py-1.5 font-black text-white"
                  >
                    Đồng bộ Đồ thị
                  </button>
                  <button
                    onClick={() => setSchemaModalOpen(true)}
                    className="rounded-xl bg-indigo-600 hover:bg-indigo-500 px-3 py-1.5 font-black text-white"
                  >
                    Trường JSONB
                  </button>
                </div>
              </div>
              {assetCat === 'LEGAL' ? (
                <IsmsLegalHierarchyPanel
                  docs={data?.legalDocs || []}
                  scopeTier={scopeTier}
                  totpCode={totpCode}
                  crudap={data?.callerCrudap}
                  onChangeTier={setScopeTier}
                  onNotice={setNotice}
                  onReload={() => load(scopeTier)}
                />
              ) : (
                <>
                  <div className="flex flex-wrap gap-2">
                    <input value={assetName} onChange={(e) => setAssetName(e.target.value)} placeholder="Tên tài sản (VD: Máy chủ Dell T620, CSDL Khách hàng...)" className="flex-1 min-w-[220px] rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
                    <select value={assetClass} onChange={(e) => setAssetClass(e.target.value)} className="rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-amber-300 font-bold">
                      <option value="PUBLIC">PUBLIC (Công khai)</option>
                      <option value="INTERNAL">INTERNAL (Nội bộ)</option>
                      <option value="CONFIDENTIAL">CONFIDENTIAL (Mật)</option>
                      <option value="RESTRICTED">RESTRICTED (Tuyệt mật)</option>
                    </select>
                    <button onClick={() => void addAsset()} className="inline-flex items-center gap-1 rounded-xl bg-sky-600 px-4 py-2 font-black text-white"><Plus className="w-4 h-4" /> Thêm Tài sản</button>
                  </div>
                  {data?.assets.filter((a) => assetCat === 'ALL' || (assetCat === 'PMC_ONLY' ? a.inServerRoom : a.category === assetCat)).map((a) => (
                    <div key={a.id} className="rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2 flex flex-wrap items-center justify-between gap-2">
                      <div>
                        <div className="font-bold text-white flex flex-wrap items-center gap-1.5">
                          <span>{a.assetCode ? `[${a.assetCode}] ` : ''}{a.name}</span>
                          {a.monitoringProfile === 'PMC_02_AND_AD_06' && (
                            <span className="px-1.5 py-0.5 rounded bg-violet-500/20 border border-violet-500/40 text-violet-300 text-[10px] font-black">PMC-02 + AD-06</span>
                          )}
                          {a.monitoringProfile === 'PMC_02' && (
                            <span className="px-1.5 py-0.5 rounded bg-sky-500/20 border border-sky-500/40 text-sky-300 text-[10px] font-black">PMC-02</span>
                          )}
                        </div>
                        <div className="text-[11px] text-slate-400">{a.category} {a.location ? `• ${a.location}` : ''} {a.warrantyStatus ? `• BH: ${a.warrantyStatus}` : ''} {a.owner ? `• ${a.owner}` : ''}</div>
                        {a.lifecycleHistory && a.lifecycleHistory.length > 0 && (
                          <div className="text-[10px] text-emerald-300 mt-0.5">Lịch sử gần nhất: {a.lifecycleHistory[0]}</div>
                        )}
                      </div>
                      <div className="flex items-center gap-2">
                        <span className="text-amber-300 font-black">{a.classification}</span>
                        <button
                          onClick={() => setSelectedAssetCode(a.assetCode || a.id)}
                          className="rounded-lg bg-sky-600/80 hover:bg-sky-500 px-2.5 py-1 text-[11px] font-black text-white"
                        >
                          Xem &amp; Đồ thị
                        </button>
                      </div>
                    </div>
                  ))}
                </>
              )}
            </>
          )}

          {tab === 'RISKS' && (
            <>
              <div className="flex flex-wrap gap-2">
                <input value={riskTitle} onChange={(e) => setRiskTitle(e.target.value)} placeholder="Mô tả rủi ro ATTT (VD: Rò rỉ token truy cập)..." className="flex-1 min-w-[220px] rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
                <select value={likelihood} onChange={(e) => setLikelihood(Number(e.target.value))} className="rounded-xl bg-slate-950 border border-slate-700 px-2.5 py-2 text-white">
                  {[1, 2, 3, 4, 5].map((n) => <option key={n} value={n}>Khả năng: {n}</option>)}
                </select>
                <select value={impact} onChange={(e) => setImpact(Number(e.target.value))} className="rounded-xl bg-slate-950 border border-slate-700 px-2.5 py-2 text-white">
                  {[1, 2, 3, 4, 5].map((n) => <option key={n} value={n}>Tác động: {n}</option>)}
                </select>
                <button onClick={() => void addRisk()} className="rounded-xl bg-amber-600 px-4 py-2 font-black text-white">Đánh giá & Auto-RTP</button>
              </div>
              {data?.risks.map((r) => (
                <div key={r.id} className="rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2.5 flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <div className="font-black text-white">{r.title}</div>
                    <div className="text-[11px] text-slate-400">Raw: {r.rawScore}/25 ({r.riskLevel}) • Residual: {r.residualScore} • Hạn RTP: {r.dueDate}</div>
                  </div>
                  {r.status === 'APPROVED_LOCKED'
                    ? <span className="inline-flex items-center gap-1 text-emerald-300 font-black"><Lock className="w-3.5 h-3.5" /> Đã duyệt (SHA-256)</span>
                    : <button onClick={() => void approveRisk(r.id)} className="rounded-lg bg-emerald-600 px-3 py-1.5 font-black text-white">Duyệt 2FA</button>}
                </div>
              ))}
            </>
          )}

          {tab === 'INCIDENTS' && (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-5 gap-2">
                <input value={incTitle} onChange={(e) => setIncTitle(e.target.value)} placeholder="Tiêu đề sự cố..." className="sm:col-span-2 rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
                <select value={incSeverity} onChange={(e) => setIncSeverity(e.target.value)} className="rounded-xl bg-slate-950 border border-slate-700 px-2.5 py-2 text-rose-300 font-black">
                  <option value="P1">P1 (Rất cao - Auto Leo thang)</option>
                  <option value="P2">P2 (Cao - Auto Leo thang)</option>
                  <option value="P3">P3 (Trung bình)</option>
                  <option value="P4">P4 (Thấp)</option>
                </select>
                <input value={incAppCode} onChange={(e) => setIncAppCode(e.target.value)} placeholder="Mã App (VD: IPCAS, AD)..." className="rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-sky-300 font-bold" />
                <button onClick={() => void addIncident()} className="inline-flex items-center justify-center gap-1 rounded-xl bg-rose-600 px-4 py-2 font-black text-white"><Sparkles className="w-4 h-4" /> Ghi nhận & Leo thang</button>
                <input value={incDesc} onChange={(e) => setIncDesc(e.target.value)} placeholder="Chi tiết để AI ánh xạ ISO 27001..." className="sm:col-span-5 rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
              </div>
              {data?.incidents.map((inc) => (
                <div key={inc.id} className="rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2.5 flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <div className="font-black text-white">{inc.title} <span className="text-rose-300">[{inc.severity}]</span> {inc.escalationLevel && inc.escalationLevel !== 'NONE' && <span className="text-amber-300 text-[11px]">• Leo thang: {inc.escalationLevel}</span>}</div>
                    <div className="text-[11px] text-sky-300">ISO: {inc.mappedControls.join(' • ')} {inc.affectedAppCode && `• App: ${inc.affectedAppCode} (TK: ${inc.impactedAccountsCount ?? 0})`}</div>
                    {inc.impactedSystems && inc.impactedSystems.length > 0 && <div className="text-[11px] text-violet-300">Hệ thống liên đới: {inc.impactedSystems.join(' ↔ ')}</div>}
                    <div className="text-[11px] text-slate-400">{inc.containmentAction}</div>
                  </div>
                  {inc.status === 'CLOSED_VERIFIED'
                    ? <span className="inline-flex items-center gap-1 text-emerald-300 font-black"><CheckCircle2 className="w-3.5 h-3.5" /> Đã đóng CAPA</span>
                    : <button onClick={() => void closeIncident(inc.id)} className="rounded-lg bg-emerald-600 px-3 py-1.5 font-black text-white">Đóng CAPA (2FA)</button>}
                </div>
              ))}
            </>
          )}
        </div>
      </div>

      <UnifiedAssetDetailModal
        assetCodeOrId={selectedAssetCode}
        onClose={() => setSelectedAssetCode(null)}
        onSaved={(msg) => { setNotice(msg); void load(scopeTier); }}
      />
      <AssetSchemaManagerModal
        open={schemaModalOpen}
        onClose={() => setSchemaModalOpen(false)}
        onSaved={(msg) => setNotice(msg)}
      />
    </div>
  );
};

export default IsmsGovernancePage;
