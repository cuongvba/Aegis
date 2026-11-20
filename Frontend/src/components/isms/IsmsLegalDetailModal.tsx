import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { X, Lock, FileText, Trash2, Save, ShieldCheck, ExternalLink } from 'lucide-react';
import { ismsApi, type CallerCrudapRights, type LegalDocItem } from './ismsApi';

interface Props {
  doc: LegalDocItem | null;
  tiers: [string, string][];
  crudap: CallerCrudapRights;
  totpCode: string;
  onClose: () => void;
  onNotice: (msg: string) => void;
  onReload: () => Promise<void>;
}

export const IsmsLegalDetailModal: React.FC<Props> = ({
  doc,
  tiers,
  crudap,
  totpCode,
  onClose,
  onNotice,
  onReload,
}) => {
  const navigate = useNavigate();
  const [title, setTitle] = useState('');
  const [tier, setTier] = useState('ORG');
  const [systemScope, setSystemScope] = useState('');
  const [docUrl, setDocUrl] = useState('');
  const [summary, setSummary] = useState('');

  useEffect(() => {
    if (!doc) return;
    setTitle(doc.title || '');
    setTier(doc.hierarchyTier || 'ORG');
    setSystemScope(doc.systemScope || '');
    setDocUrl(doc.electronicDocUrl || '');
    setSummary(doc.summary || '');
  }, [doc]);

  if (!doc) return null;
  const locked = Boolean(doc.isApprovedLocked);

  const handleUpdate = async () => {
    try {
      await ismsApi.saveLegalDoc({ ...doc, title, hierarchyTier: tier, systemScope, electronicDocUrl: docUrl, summary });
      onNotice('Đã cập nhật chi tiết văn bản.');
      await onReload();
      onClose();
    } catch (e: any) {
      onNotice(e?.response?.data?.error ?? 'Không thể cập nhật văn bản.');
    }
  };

  const handleApprove = async () => {
    try {
      await ismsApi.approveLegalDoc(doc.id, totpCode.trim() || undefined);
      onNotice('Đã phê duyệt & khóa văn bản (SHA-256 Sealed).');
      await onReload();
      onClose();
    } catch (e: any) {
      onNotice(e?.response?.data?.error ?? 'Cần mã 2FA 6 số hợp lệ.');
    }
  };

  const handleDelete = async () => {
    try {
      await ismsApi.deleteLegalDoc(doc.id);
      onNotice('Đã xóa văn bản.');
      await onReload();
      onClose();
    } catch (e: any) {
      onNotice(e?.response?.data?.error ?? 'Không thể xóa văn bản.');
    }
  };

  const handleSyncDispatch = async () => {
    await ismsApi.linkLegalDocDispatch(doc.id);
    onNotice('Đã liên kết văn bản vào phân hệ Quản lý Văn bản/Tài liệu (/dispatches).');
    await onReload();
    onClose();
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/75 p-4 backdrop-blur-xs">
      <div className="w-full max-w-xl rounded-2xl border border-slate-700 bg-slate-900 p-5 text-xs text-slate-200 shadow-2xl space-y-3">
        <div className="flex items-center justify-between border-b border-slate-800 pb-2.5">
          <div>
            <div className="text-[11px] font-black text-sky-400">{doc.docNumber} • Quyền CRUDAP: {crudap.role}</div>
            <h3 className="text-sm font-black text-white">Chi tiết Văn bản Pháp lý & Quy trình</h3>
          </div>
          <button onClick={onClose} className="rounded-lg p-1 text-slate-400 hover:bg-slate-800 hover:text-white"><X className="w-4 h-4" /></button>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
          <div className="sm:col-span-2">
            <label className="block text-[11px] text-slate-400 mb-1">Tên / Trích yếu văn bản</label>
            <input value={title} onChange={(e) => setTitle(e.target.value)} disabled={!crudap.canUpdate || locked} className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white disabled:opacity-60" />
          </div>
          <div>
            <label className="block text-[11px] text-slate-400 mb-1">Cấp thẩm quyền</label>
            <select value={tier} onChange={(e) => setTier(e.target.value)} disabled={!crudap.canUpdate || locked} className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-indigo-300 font-bold disabled:opacity-60">
              {tiers.map(([t, lbl]) => <option key={t} value={t}>{lbl}</option>)}
            </select>
          </div>
          <div>
            <label className="block text-[11px] text-slate-400 mb-1">Hệ thống áp dụng</label>
            <input value={systemScope} onChange={(e) => setSystemScope(e.target.value)} disabled={!crudap.canUpdate || locked} className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white disabled:opacity-60" />
          </div>
          <div className="sm:col-span-2">
            <label className="block text-[11px] text-slate-400 mb-1">Đường dẫn Văn bản Điện tử (URL / Kho tài liệu)</label>
            <input value={docUrl} onChange={(e) => setDocUrl(e.target.value)} disabled={!crudap.canUpdate || locked} placeholder="https://..." className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-sky-300 disabled:opacity-60" />
          </div>
          <div className="sm:col-span-2">
            <label className="block text-[11px] text-slate-400 mb-1">Ghi chú / Tóm tắt nội dung</label>
            <textarea rows={2} value={summary} onChange={(e) => setSummary(e.target.value)} disabled={!crudap.canUpdate || locked} className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white disabled:opacity-60" />
          </div>
        </div>

        {doc.auditSeal && <div className="rounded-lg bg-emerald-950/40 border border-emerald-500/30 px-3 py-1.5 font-mono text-[10px] text-emerald-300 truncate">SHA-256 Seal: {doc.auditSeal}</div>}

        <div className="flex flex-wrap items-center justify-between gap-2 pt-2 border-t border-slate-800">
          <div className="flex flex-wrap gap-2">
            {doc.linkedDispatchId ? (
              <button onClick={() => { onClose(); navigate('/dispatches'); }} className="inline-flex items-center gap-1 rounded-xl bg-emerald-600/20 border border-emerald-500/40 px-3 py-1.5 font-bold text-emerald-300"><FileText className="w-3.5 h-3.5" /> Mở VB Điện tử (/dispatches)</button>
            ) : (
              crudap.canUpdate && <button onClick={() => void handleSyncDispatch()} className="rounded-xl bg-slate-800 hover:bg-slate-700 px-3 py-1.5 font-bold text-sky-300">+ Đưa vào /dispatches</button>
            )}
            {doc.electronicDocUrl && (
              <a href={doc.electronicDocUrl} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1 rounded-xl bg-sky-600/20 border border-sky-500/40 px-3 py-1.5 font-bold text-sky-300"><ExternalLink className="w-3.5 h-3.5" /> Mở Link</a>
            )}
          </div>

          <div className="flex flex-wrap gap-2">
            {locked ? (
              <span className="inline-flex items-center gap-1 rounded-xl bg-emerald-500/20 px-3 py-1.5 font-black text-emerald-300"><Lock className="w-3.5 h-3.5" /> Đã khóa (Approve Locked)</span>
            ) : (
              <>
                {crudap.canUpdate && <button onClick={() => void handleUpdate()} className="inline-flex items-center gap-1 rounded-xl bg-sky-600 hover:bg-sky-500 px-3 py-1.5 font-black text-white"><Save className="w-3.5 h-3.5" /> Lưu (U)</button>}
                {crudap.canApprove && <button onClick={() => void handleApprove()} className="inline-flex items-center gap-1 rounded-xl bg-emerald-600 hover:bg-emerald-500 px-3 py-1.5 font-black text-white"><ShieldCheck className="w-3.5 h-3.5" /> Duyệt & Khóa (AP)</button>}
                {crudap.canDelete && <button onClick={() => void handleDelete()} className="inline-flex items-center gap-1 rounded-xl bg-rose-600 hover:bg-rose-500 px-3 py-1.5 font-black text-white"><Trash2 className="w-3.5 h-3.5" /> Xóa (D)</button>}
              </>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
