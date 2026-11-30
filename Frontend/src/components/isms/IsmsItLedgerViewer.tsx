import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { BookOpen, Database, Plus, Sparkles } from 'lucide-react';
import {
  IT_LEDGER_KINDS,
  LEDGER_TEMPLATES,
  createLedgerFromTemplate,
  getLocalLedgers,
  isItOrIsoLedger,
  pushLedgerToCloud,
  saveLocalLedger,
  syncLedgersFromCloud,
  type LedgerColType,
  type LedgerColumnDef,
  type LedgerKind,
  type SmartLedgerDoc,
} from '@/components/ledger/smartLedgerRegistry';
import { ismsApi } from './ismsApi';

interface DynamicTplDto {
  id: string;
  templateCode: string;
  categoryGroup: string;
  title: string;
  emoji: string;
  isItOrIsoIsolated: boolean;
  defaultCadence: string;
  columnsJson: string;
  sampleRowsJson: string;
}

interface ViewerProps {
  refreshKey?: number;
  onLedgersLoaded?: (docs: SmartLedgerDoc[]) => void;
}

export function IsmsItLedgerViewer({ refreshKey = 0, onLedgersLoaded }: ViewerProps) {
  const { t } = useTranslation('isms');
  const [itLedgers, setItLedgers] = useState<SmartLedgerDoc[]>(() => getLocalLedgers().filter(isItOrIsoLedger));
  const [activeId, setActiveId] = useState<string>(() => getLocalLedgers().find(isItOrIsoLedger)?.id || '');
  const [newKind, setNewKind] = useState<LedgerKind>('PMC_SERVER_ROOM');
  const [dbTemplates, setDbTemplates] = useState<DynamicTplDto[]>([]);
  const [showAddTpl, setShowAddTpl] = useState(false);
  const [tplCode, setTplCode] = useState('');
  const [tplTitle, setTplTitle] = useState('');
  const [tplGroup, setTplGroup] = useState('SURVEILLANCE_SECURITY');
  const [tplColsText, setTplColsText] = useState('date:Ngày kiểm tra:date, device:Thiết bị:text, status:Trạng thái:status');
  const [msg, setMsg] = useState('');
  const [ledgerAssets, setLedgerAssets] = useState<{ assetCode: string; orgTier: string; custodian: string; controlNote: string; auditSeal: string }[]>([]);

  const loadDbTemplates = async () => {
    try {
      const [list, assetList] = await Promise.all([
        ismsApi.listDynamicLedgerTemplates(),
        ismsApi.listLedgerAssets().catch(() => []),
      ]);
      setDbTemplates(list);
      setLedgerAssets(assetList);
    } catch { /* fallback to built-ins */ }
  };

  useEffect(() => {
    void loadDbTemplates();
    void syncLedgersFromCloud().then((merged) => {
      const onlyIt = merged.filter(isItOrIsoLedger);
      setItLedgers(onlyIt);
      onLedgersLoaded?.(onlyIt);
      if (onlyIt.length > 0 && !onlyIt.some((l) => l.id === activeId)) setActiveId(onlyIt[0].id);
    });
  }, [refreshKey]);

  const active = itLedgers.find((l) => l.id === activeId) || itLedgers[0];

  const handleCreateItLedger = () => {
    const dbMatch = dbTemplates.find((d) => d.templateCode === newKind);
    let doc: SmartLedgerDoc;
    if (dbMatch) {
      let cols: LedgerColumnDef[] = [];
      let rows: Record<string, string>[] = [];
      try { cols = JSON.parse(dbMatch.columnsJson || '[]'); } catch { /* ignore */ }
      try { rows = JSON.parse(dbMatch.sampleRowsJson || '[]'); } catch { /* ignore */ }
      doc = createLedgerFromTemplate(dbMatch.templateCode, dbMatch.title, {
        templateCode: dbMatch.templateCode,
        title: dbMatch.title,
        emoji: dbMatch.emoji,
        columns: cols,
        sampleRows: rows,
      });
    } else {
      doc = createLedgerFromTemplate(newKind);
    }
    const updated = saveLocalLedger(doc).filter(isItOrIsoLedger);
    setItLedgers(updated);
    setActiveId(doc.id);
    void pushLedgerToCloud(doc);
    void ismsApi.registerLedgerAsAsset({
      ledgerCode: doc.kind,
      title: doc.title,
      orgTier: 'ORG',
      classification: 'CONFIDENTIAL',
      custodian: 'Cán bộ trực',
      supervisor: 'KSV / Trưởng phòng',
      approvalMode: 'MAKER_CHECKER_PUBLISHER',
      policyCode: doc.kind,
      columnsJson: JSON.stringify(doc.columns),
    }).then(() => loadDbTemplates()).catch(() => {});
  };

  const handleSeedOpsTemplates = async () => {
    const res = await ismsApi.seedOperationsLedgerTemplates();
    setMsg(t('ledgerRegistry.seededMsg', { added: res.addedCount, total: res.totalTemplates }));
    await loadDbTemplates();
  };

  const handleSaveCustomTemplate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!tplCode.trim() || !tplTitle.trim()) return;
    const cols: LedgerColumnDef[] = tplColsText.split(',').map((part) => {
      const [key, label, type] = part.split(':').map((s) => s.trim());
      return {
        key: key || 'item',
        label: label || key || 'Item',
        type: (type as LedgerColType) || 'text',
        options: type === 'status' ? ['Bình thường', 'Cảnh báo', 'Lỗi'] : undefined,
      };
    });
    await ismsApi.saveDynamicLedgerTemplate({
      templateCode: tplCode.trim().toUpperCase(),
      categoryGroup: tplGroup,
      title: tplTitle.trim(),
      emoji: '📋',
      isItOrIsoIsolated: true,
      defaultCadence: 'DAILY',
      columnsJson: JSON.stringify(cols),
      sampleRowsJson: JSON.stringify([Object.fromEntries(cols.map((c) => [c.key, c.type === 'date' ? new Date().toISOString().slice(0, 10) : '']))]),
    });
    setTplCode('');
    setTplTitle('');
    setShowAddTpl(false);
    setMsg(t('ledgerRegistry.savedCustomMsg'));
    await loadDbTemplates();
  };

  return (
    <div className="rounded-2xl bg-slate-950/70 border border-slate-800 p-3.5 space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-800 pb-2.5">
        <div className="flex flex-wrap items-center gap-2 w-full sm:w-auto">
          <BookOpen className="w-4 h-4 text-sky-400 shrink-0" />
          <span className="font-black text-white">{t('ledgerRegistry.viewerTitle')}</span>
          <select
            value={active?.id || ''}
            onChange={(e) => setActiveId(e.target.value)}
            className="w-full sm:w-auto sm:min-w-[240px] max-w-full rounded-xl bg-slate-900 border border-sky-500/40 px-3 py-1.5 text-xs font-bold text-white"
          >
            {itLedgers.length === 0 && <option value="">--</option>}
            {itLedgers.map((l) => (
              <option key={l.id} value={l.id}>
                {LEDGER_TEMPLATES[l.kind]?.emoji || dbTemplates.find((d) => d.templateCode === l.kind)?.emoji || '🛡️'} {l.title} ({l.rows.length})
              </option>
            ))}
          </select>
        </div>

        <div className="flex flex-wrap items-center gap-1.5">
          <select
            value={newKind}
            onChange={(e) => setNewKind(e.target.value as LedgerKind)}
            className="rounded-xl bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-xs font-bold text-slate-200 max-w-[260px]"
          >
            <optgroup label={t('ledgerRegistry.builtInItGroup')}>
              {Array.from(IT_LEDGER_KINDS).map((k) => (
                <option key={k} value={k}>
                  {LEDGER_TEMPLATES[k].emoji} {LEDGER_TEMPLATES[k].label}
                </option>
              ))}
            </optgroup>
            {dbTemplates.length > 0 && (
              <optgroup label={t('ledgerRegistry.dbOpsGroup')}>
                {dbTemplates.map((d) => (
                  <option key={d.templateCode} value={d.templateCode}>
                    {d.emoji} {d.title}
                  </option>
                ))}
              </optgroup>
            )}
          </select>
          <button
            onClick={handleCreateItLedger}
            className="inline-flex items-center gap-1 rounded-xl bg-emerald-600 hover:bg-emerald-500 px-3 py-1.5 font-black text-white text-xs"
          >
            <Plus className="w-3.5 h-3.5" /> {t('ledgerRegistry.openBtn')}
          </button>
          <button
            type="button"
            onClick={() => void handleSeedOpsTemplates()}
            className="inline-flex items-center gap-1 rounded-xl bg-indigo-600 hover:bg-indigo-500 px-2.5 py-1.5 font-bold text-white text-xs"
          >
            <Sparkles className="w-3.5 h-3.5" /> {t('ledgerRegistry.seedOpsBtn')}
          </button>
          <button
            type="button"
            onClick={() => setShowAddTpl((v) => !v)}
            className="inline-flex items-center gap-1 rounded-xl bg-slate-800 hover:bg-slate-700 border border-slate-700 px-2.5 py-1.5 font-bold text-sky-300 text-xs"
          >
            <Database className="w-3.5 h-3.5" /> {t('ledgerRegistry.addTplBtn')}
          </button>
        </div>
      </div>

      {msg && <div className="text-xs font-semibold text-emerald-300">{msg}</div>}

      {active && (() => {
        const matchedAsset = ledgerAssets.find((a) => a.assetCode === active.kind);
        return matchedAsset ? (
          <div className="flex flex-wrap items-center gap-2 rounded-xl border border-sky-500/20 bg-sky-950/20 px-3 py-1.5 text-[11px] text-sky-200">
            <span className="font-bold text-sky-300">{t('ledgerRegistry.assetGovLabel')}:</span>
            <span className="font-mono">{matchedAsset.assetCode}</span> ·
            <span>{matchedAsset.orgTier}</span> ·
            <span>{matchedAsset.custodian}</span> ·
            <span className="text-emerald-300">{matchedAsset.controlNote}</span> ·
            <span className="font-mono text-slate-400">SHA-256: {matchedAsset.auditSeal.slice(0, 12)}</span>
          </div>
        ) : null;
      })()}

      {showAddTpl && (
        <form onSubmit={handleSaveCustomTemplate} className="grid grid-cols-1 md:grid-cols-6 gap-2 rounded-xl border border-indigo-500/30 bg-slate-900/90 p-3 text-xs">
          <input value={tplCode} onChange={(e) => setTplCode(e.target.value)} placeholder="Code (e.g. SAFE_PCCC)" className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-white" />
          <input value={tplTitle} onChange={(e) => setTplTitle(e.target.value)} placeholder={t('ledgerRegistry.tplTitlePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-white md:col-span-2" />
          <select value={tplGroup} onChange={(e) => setTplGroup(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-white">
            <option value="SURVEILLANCE_SECURITY">SURVEILLANCE_SECURITY</option>
            <option value="FACILITY_SAFETY">FACILITY_SAFETY</option>
            <option value="PAYMENT_TERMINALS">PAYMENT_TERMINALS</option>
            <option value="IT_SERVER_ROOM">IT_SERVER_ROOM</option>
          </select>
          <input value={tplColsText} onChange={(e) => setTplColsText(e.target.value)} placeholder="key:Label:type, ..." className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-white" />
          <button type="submit" className="rounded-lg bg-sky-600 hover:bg-sky-500 px-3 py-1.5 font-bold text-white">{t('ledgerRegistry.saveTplBtn')}</button>
        </form>
      )}

      {active && (
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs border-collapse">
            <thead>
              <tr className="border-b border-slate-800 text-slate-400">
                <th className="py-1.5 px-2">#</th>
                {active.columns.map((c) => (
                  <th key={c.key} className="py-1.5 px-2 font-bold">{c.label}</th>
                ))}
                <th className="py-1.5 px-2 font-bold">Ảnh bằng chứng</th>
              </tr>
            </thead>
            <tbody>
              {active.rows.length === 0 ? (
                <tr>
                  <td colSpan={active.columns.length + 2} className="py-4 text-center text-slate-500">
                    Chưa có bản ghi nào trong sổ này. Sử dụng bảng Auto-Cascade phía trên để ghi nhận sự kiện IT.
                  </td>
                </tr>
              ) : (
                active.rows.map((row, idx) => (
                  <tr key={row.id} className="border-b border-slate-900 hover:bg-slate-900/60">
                    <td className="py-1.5 px-2 text-slate-500">{idx + 1}</td>
                    {active.columns.map((c) => (
                      <td key={c.key} className="py-1.5 px-2 text-slate-200">{row.cells[c.key] || '—'}</td>
                    ))}
                    <td className="py-1.5 px-2">
                      {row.cells.evidence ? (
                        <img src={row.cells.evidence} alt="Bằng chứng PMC" className="h-8 w-12 object-cover rounded border border-indigo-500/40" />
                      ) : '—'}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
