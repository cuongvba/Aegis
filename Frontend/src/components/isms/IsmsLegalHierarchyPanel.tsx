import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { FileText, Lock, Plus, Trash2, ExternalLink } from 'lucide-react';
import { ismsApi, type LegalDocItem } from './ismsApi';

const TIERS: [string, string][] = [
  ['GLOBAL', '1. Thế giới (ISO)'],
  ['NATIONAL', '2. Quốc gia'],
  ['SECTOR', '3. Ngành'],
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
  onChangeTier: (t: string) => void;
  onNotice: (msg: string) => void;
  onReload: () => Promise<void>;
}

export const IsmsLegalHierarchyPanel: React.FC<Props> = ({
  docs,
  scopeTier,
  totpCode,
  onChangeTier,
  onNotice,
  onReload,
}) => {
  const navigate = useNavigate();
  const [docNumber, setDocNumber] = useState('');
  const [title, setTitle] = useState('');
  const [tier, setTier] = useState('ORG');
  const [systemScope, setSystemScope] = useState('Hoạt động chung');
  const [docUrl, setDocUrl] = useState('');

  const createDoc = async () => {
    if (!docNumber.trim() || !title.trim()) return;
    await ismsApi.saveLegalDoc({
      docNumber: docNumber.trim(),
      title: title.trim(),
      hierarchyTier: tier,
      systemScope: systemScope.trim(),
      electronicDocUrl: docUrl.trim(),
      category: tier === 'GLOBAL' ? 'GLOBAL_STANDARD' : tier === 'NATIONAL' || tier === 'SECTOR' ? 'EXTERNAL_LAW' : 'INTERNAL_PROCESS',
    });
    setDocNumber('');
    setTitle('');
    setDocUrl('');
    onNotice('Đã thêm văn bản mới vào cây phân cấp pháp lý.');
    await onReload();
  };

  const approveDoc = async (id: string) => {
    try {
      await ismsApi.approveLegalDoc(id, totpCode.trim() || undefined);
      onNotice('Đã phê duyệt & khóa văn bản (SHA-256 Sealed).');
      await onReload();
    } catch (e: any) {
      onNotice(e?.response?.data?.error ?? 'Cần mã 2FA 6 số hợp lệ.');
    }
  };

  const removeDoc = async (id: string) => {
    try {
      await ismsApi.deleteLegalDoc(id);
      await onReload();
    } catch (e: any) {
      onNotice(e?.response?.data?.error ?? 'Không thể xóa văn bản đã khóa.');
    }
  };

  const syncDispatch = async (id: string) => {
    await ismsApi.linkLegalDocDispatch(id);
    onNotice('Đã liên kết văn bản vào phân hệ Quản lý Công văn/Tài liệu (/dispatches).');
    await onReload();
  };

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 pb-2 border-b border-slate-800">
        <div>
          <div className="font-black text-sky-300">Phân cấp Kế thừa Pháp lý (ORG → Area → BR L1 → BR L2 → TranOffice) & CRUDAP</div>
          <div className="flex flex-wrap gap-1 mt-1.5">
            {TIERS.map(([t, lbl]) => (
              <button key={t} onClick={() => onChangeTier(t)} className={`px-2 py-1 rounded-lg text-[11px] font-bold ${scopeTier === t ? 'bg-emerald-600 text-white' : 'bg-slate-950 text-slate-400'}`}>{lbl}</button>
            ))}
          </div>
        </div>
        <label className="cursor-pointer rounded-xl bg-amber-600 hover:bg-amber-500 px-3 py-1.5 font-black text-white">
          Import TheoDoiQuytrinhquydinh_CNTT.docx
          <input type="file" accept=".docx" className="hidden" onChange={async (e) => {
            const f = e.target.files?.[0];
            if (!f) return;
            const res = await ismsApi.importLegalDocsDocx(f);
            onNotice(`Đã nạp ${res.importedCount} văn bản (Pháp luật/NHNN: ${res.externalLawsCount}, Quy trình nội bộ: ${res.internalProcessCount}).`);
            await onReload();
          }} />
        </label>
      </div>

      {/* IT CRUDAP Quick Create */}
      <div className="grid grid-cols-1 sm:grid-cols-6 gap-2 rounded-xl bg-slate-950/60 border border-slate-800 p-2.5">
        <input value={docNumber} onChange={(e) => setDocNumber(e.target.value)} placeholder="Số hiệu VB..." className="rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
        <input value={title} onChange={(e) => setTitle(e.target.value)} placeholder="Tên / Trích yếu văn bản..." className="sm:col-span-2 rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
        <select value={tier} onChange={(e) => setTier(e.target.value)} className="rounded-lg bg-slate-900 border border-slate-700 px-2 py-1.5 text-indigo-300 font-bold">
          {TIERS.map(([t, lbl]) => <option key={t} value={t}>{lbl}</option>)}
        </select>
        <input value={systemScope} onChange={(e) => setSystemScope(e.target.value)} placeholder="Hệ thống áp dụng..." className="rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
        <button onClick={() => void createDoc()} className="inline-flex items-center justify-center gap-1 rounded-lg bg-sky-600 hover:bg-sky-500 px-3 py-1.5 font-black text-white"><Plus className="w-3.5 h-3.5" /> Thêm VB</button>
      </div>

      {/* Grouped by HierarchyTier */}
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
                <div>
                  <div className="font-bold text-white">{d.docNumber} — {d.title}</div>
                  <div className="text-[11px] text-slate-400">Hệ thống: <span className="text-sky-300">{d.systemScope}</span> {d.issuedDate ? `• ${d.issuedDate}` : ''}</div>
                </div>
                <div className="flex flex-wrap items-center gap-1.5">
                  {d.linkedDispatchId ? (
                    <button onClick={() => navigate('/dispatches')} className="inline-flex items-center gap-1 rounded-lg bg-emerald-600/20 border border-emerald-500/40 px-2 py-1 text-[10px] font-bold text-emerald-300">
                      <FileText className="w-3 h-3" /> Mở VB Điện tử
                    </button>
                  ) : (
                    <button onClick={() => void syncDispatch(d.id)} className="rounded-lg bg-slate-800 hover:bg-slate-700 px-2 py-1 text-[10px] font-bold text-sky-300">
                      + Đưa vào /dispatches
                    </button>
                  )}
                  {d.electronicDocUrl && (
                    <a href={d.electronicDocUrl} target="_blank" rel="noreferrer" className="p-1 text-sky-400"><ExternalLink className="w-3.5 h-3.5" /></a>
                  )}
                  {d.isApprovedLocked ? (
                    <span className="inline-flex items-center gap-1 text-[10px] font-black text-emerald-300"><Lock className="w-3 h-3" /> Locked</span>
                  ) : (
                    <>
                      <button onClick={() => void approveDoc(d.id)} className="rounded-lg bg-emerald-600 px-2 py-1 text-[10px] font-black text-white">Duyệt 2FA</button>
                      <button onClick={() => void removeDoc(d.id)} className="p-1 text-rose-400 hover:text-rose-300" title="Xóa văn bản"><Trash2 className="w-3.5 h-3.5" /></button>
                    </>
                  )}
                </div>
              </div>
            ))}
          </div>
        );
      })}
    </div>
  );
};
