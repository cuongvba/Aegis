import { useEffect, useState } from 'react';
import { BookOpen, Plus } from 'lucide-react';
import {
  IT_LEDGER_KINDS,
  LEDGER_TEMPLATES,
  createLedgerFromTemplate,
  getLocalLedgers,
  isItOrIsoLedger,
  pushLedgerToCloud,
  saveLocalLedger,
  syncLedgersFromCloud,
  type LedgerKind,
  type SmartLedgerDoc,
} from '@/components/ledger/smartLedgerRegistry';

interface ViewerProps {
  refreshKey?: number;
  onLedgersLoaded?: (docs: SmartLedgerDoc[]) => void;
}

export function IsmsItLedgerViewer({ refreshKey = 0, onLedgersLoaded }: ViewerProps) {
  const [itLedgers, setItLedgers] = useState<SmartLedgerDoc[]>(() => getLocalLedgers().filter(isItOrIsoLedger));
  const [activeId, setActiveId] = useState<string>(() => getLocalLedgers().find(isItOrIsoLedger)?.id || '');
  const [newKind, setNewKind] = useState<LedgerKind>('PMC_SERVER_ROOM');

  useEffect(() => {
    void syncLedgersFromCloud().then((merged) => {
      const onlyIt = merged.filter(isItOrIsoLedger);
      setItLedgers(onlyIt);
      onLedgersLoaded?.(onlyIt);
      if (onlyIt.length > 0 && !onlyIt.some((l) => l.id === activeId)) setActiveId(onlyIt[0].id);
    });
  }, [refreshKey]);

  const active = itLedgers.find((l) => l.id === activeId) || itLedgers[0];

  const handleCreateItLedger = () => {
    const doc = createLedgerFromTemplate(newKind);
    const updated = saveLocalLedger(doc).filter(isItOrIsoLedger);
    setItLedgers(updated);
    setActiveId(doc.id);
    void pushLedgerToCloud(doc);
  };

  return (
    <div className="rounded-2xl bg-slate-950/70 border border-slate-800 p-3.5 space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-800 pb-2.5">
        <div className="flex flex-wrap items-center gap-2 w-full sm:w-auto">
          <BookOpen className="w-4 h-4 text-sky-400 shrink-0" />
          <span className="font-black text-white">Sổ Nhật ký IT &amp; ISO 27001</span>
          <select
            value={active?.id || ''}
            onChange={(e) => setActiveId(e.target.value)}
            className="w-full sm:w-auto sm:min-w-[240px] max-w-full rounded-xl bg-slate-900 border border-sky-500/40 px-3 py-1.5 text-xs font-bold text-white"
          >
            {itLedgers.length === 0 && <option value="">-- Chưa có sổ IT --</option>}
            {itLedgers.map((l) => (
              <option key={l.id} value={l.id}>
                {LEDGER_TEMPLATES[l.kind]?.emoji || '🛡️'} {l.title} ({l.rows.length} dòng)
              </option>
            ))}
          </select>
        </div>

        <div className="flex items-center gap-1.5">
          <select
            value={newKind}
            onChange={(e) => setNewKind(e.target.value as LedgerKind)}
            className="rounded-xl bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-xs font-bold text-slate-200"
          >
            {Array.from(IT_LEDGER_KINDS).map((k) => (
              <option key={k} value={k}>
                {LEDGER_TEMPLATES[k].emoji} {LEDGER_TEMPLATES[k].label}
              </option>
            ))}
          </select>
          <button
            onClick={handleCreateItLedger}
            className="inline-flex items-center gap-1 rounded-xl bg-emerald-600 hover:bg-emerald-500 px-3 py-1.5 font-black text-white"
          >
            <Plus className="w-3.5 h-3.5" /> Mở Sổ IT
          </button>
        </div>
      </div>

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
