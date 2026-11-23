import React, { useState } from 'react';
import { Eye, FileText, Lock, Plus } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { ismsApi, type CallerCrudapRights, type LegalDocItem } from './ismsApi';
import { IsmsLegalDetailModal } from './IsmsLegalDetailModal';

const TIERS: [string, string][] = [
  ['GLOBAL', '1. Thế giới (ISO)'],
  ['NATIONAL', '2. Quốc gia (Luật -QH, Nghị định -CP)'],
  ['SECTOR', '3. Bộ / Ngành (Thông tư /TT-)'],
  ['ORG', '4. Trụ sở (ORG)'],
  ['AREA', '5. Khu vực (Area)'],
  ['BR_L1', '6. CN L1 (BR L1)'],
  ['BR_L2', '7. CN L2 (BR L2)'],
  ['TRAN_OFFICE', '8. PGD (TranOffice)'],
];

interface Props {
  docs: LegalDocItem[];
  scopeTier: string;
  totpCode: string;
  crudap?: CallerCrudapRights;
  onChangeTier: (t: string) => void;
  onNotice: (msg: string) => void;
  onReload: () => Promise<void>;
}

export const IsmsLegalHierarchyPanel: React.FC<Props> = ({
  docs,
  scopeTier,
  totpCode,
  crudap = { role: 'IT_ADMIN', canCreate: true, canRead: true, canUpdate: true, canDelete: true, canApprove: true },
  onChangeTier,
  onNotice,
  onReload,
}) => {
  const navigate = useNavigate();
  const [selectedDoc, setSelectedDoc] = useState<LegalDocItem | null>(null);
  const [docNumber, setDocNumber] = useState('');
  const [title, setTitle] = useState('');
  const [tier, setTier] = useState('ORG');
  const [systemScope, setSystemScope] = useState('Hoạt động chung');

  const createDoc = async () => {
    if (!docNumber.trim() || !title.trim()) return;
    await ismsApi.saveLegalDoc({
      docNumber: docNumber.trim(),
      title: title.trim(),
      hierarchyTier: tier,
      systemScope: systemScope.trim(),
      category: tier === 'GLOBAL' ? 'GLOBAL_STANDARD' : tier === 'NATIONAL' || tier === 'SECTOR' ? 'EXTERNAL_LAW' : 'INTERNAL_PROCESS',
    });
    setDocNumber('');
    setTitle('');
    onNotice('Đã thêm văn bản mới vào cây phân cấp pháp lý.');
    await onReload();
  };

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 pb-2 border-b border-slate-800">
        <div>
          <div className="font-black text-sky-300">Phân cấp Kế thừa Pháp lý (ORG → Area → BR L1 → BR L2 → TranOffice) • Quyền: {crudap.role}</div>
          <div className="flex flex-wrap gap-1 mt-1.5">
            {TIERS.map(([t, lbl]) => (
              <button key={t} onClick={() => onChangeTier(t)} className={`px-2 py-1 rounded-lg text-[11px] font-bold ${scopeTier === t ? 'bg-emerald-600 text-white' : 'bg-slate-950 text-slate-400'}`}>{lbl}</button>
            ))}
          </div>
        </div>
        {crudap.canCreate && (
          <div className="flex flex-wrap gap-2">
            <label className="cursor-pointer rounded-xl bg-emerald-600 hover:bg-emerald-500 px-3 py-1.5 font-black text-white">
              Import Pháp lý- App.xlsx
              <input type="file" accept=".xlsx" className="hidden" onChange={async (e) => {
                const f = e.target.files?.[0];
                if (!f) return;
                const res = await ismsApi.importPhapLyAppExcel(f);
                e.target.value = '';
                onNotice(`Đã xóa ${res.deletedLegalDocsCount ?? 0} VB cũ, nạp mới ${res.legalDocsCount} VB (Quốc gia: ${res.nationalCount}, Ngành: ${res.sectorCount}, ORG: ${res.orgCount}), thêm ${res.systemsAddedCount ?? 0} hệ thống CNTT vào Tài sản & ${res.appsCount} Ứng dụng.`);
                await onReload();
              }} />
            </label>
            <label className="cursor-pointer rounded-xl bg-amber-600 hover:bg-amber-500 px-3 py-1.5 font-black text-white">
              Import .docx Quy trình
              <input type="file" accept=".docx" className="hidden" onChange={async (e) => {
                const f = e.target.files?.[0];
                if (!f) return;
                const res = await ismsApi.importLegalDocsDocx(f);
                onNotice(`Đã nạp ${res.importedCount} văn bản (Pháp luật/NHNN: ${res.externalLawsCount}, Quy trình nội bộ: ${res.internalProcessCount}).`);
                await onReload();
              }} />
            </label>
          </div>
        )}
      </div>

      {crudap.canCreate && (
        <div className="grid grid-cols-1 sm:grid-cols-6 gap-2 rounded-xl bg-slate-950/60 border border-slate-800 p-2.5">
          <input value={docNumber} onChange={(e) => setDocNumber(e.target.value)} placeholder="Số hiệu VB..." className="rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
          <input value={title} onChange={(e) => setTitle(e.target.value)} placeholder="Tên / Trích yếu văn bản..." className="sm:col-span-2 rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
          <select value={tier} onChange={(e) => setTier(e.target.value)} className="rounded-lg bg-slate-900 border border-slate-700 px-2 py-1.5 text-indigo-300 font-bold">
            {TIERS.map(([t, lbl]) => <option key={t} value={t}>{lbl}</option>)}
          </select>
          <input value={systemScope} onChange={(e) => setSystemScope(e.target.value)} placeholder="Hệ thống áp dụng..." className="rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
          <button onClick={() => void createDoc()} className="inline-flex items-center justify-center gap-1 rounded-lg bg-sky-600 hover:bg-sky-500 px-3 py-1.5 font-black text-white"><Plus className="w-3.5 h-3.5" /> Thêm (C)</button>
        </div>
      )}

      {TIERS.map(([tKey, tLabel]) => {
        const group = docs.filter((d) => (d.hierarchyTier || 'ORG') === tKey);
        if (group.length === 0) return null;
        return (
          <div key={tKey} className="space-y-1.5">
            <div className="px-2 py-1 rounded-lg bg-slate-950 text-[11px] font-black text-indigo-300 flex items-center justify-between">
              <span>{tLabel}</span>
              <span>{group.length} văn bản</span>
            </div>
            {group.map((d) => (
              <div key={d.id} className="rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2 flex flex-wrap items-center justify-between gap-2">
                <div className="min-w-0 flex-1">
                  <div className="font-bold text-white truncate">{d.docNumber} — {d.title}</div>
                  <div className="text-[11px] text-slate-400">Hệ thống: <span className="text-sky-300">{d.systemScope}</span> {d.issuedDate ? `• ${d.issuedDate}` : ''}</div>
                </div>
                <div className="flex items-center gap-1.5 shrink-0">
                  {d.isApprovedLocked && <Lock className="w-3.5 h-3.5 text-emerald-400" />}
                  {d.linkedDispatchId && (
                    <button onClick={() => navigate('/dispatches')} className="inline-flex items-center gap-1 rounded-lg bg-emerald-600/20 border border-emerald-500/40 px-2 py-1 text-[10px] font-bold text-emerald-300">
                      <FileText className="w-3 h-3" /> VB Điện tử
                    </button>
                  )}
                  <button onClick={() => setSelectedDoc(d)} className="inline-flex items-center gap-1 rounded-lg bg-indigo-600 hover:bg-indigo-500 px-2.5 py-1 text-[11px] font-black text-white">
                    <Eye className="w-3 h-3" /> Xem
                  </button>
                </div>
              </div>
            ))}
          </div>
        );
      })}

      <IsmsLegalDetailModal
        doc={selectedDoc}
        tiers={TIERS}
        crudap={crudap}
        totpCode={totpCode}
        onClose={() => setSelectedDoc(null)}
        onNotice={onNotice}
        onReload={onReload}
      />
    </div>
  );
};
