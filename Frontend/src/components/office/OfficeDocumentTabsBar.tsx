import React, { useState } from 'react';
import {
  Download,
  MoreVertical,
  SlidersHorizontal,
  X,
} from 'lucide-react';

export interface OfficeTabItem {
  id: string;
  title: string;
  docKind: 'DOCX' | 'PDF' | 'XLSX' | 'MARKDOWN';
}

export interface OfficeFileIntrinsicProps {
  activeTitle: string;
  onChangeActiveTitle: (next: string) => void;
  lastSavedAt: string | null;
  onOpenSaveModal: () => void;
  onToggleInspector: () => void;
  onCloseCurrentDoc: () => void;
}

export const OfficeFileIntrinsicActions: React.FC<OfficeFileIntrinsicProps> = ({
  activeTitle,
  onChangeActiveTitle,
  lastSavedAt,
  onOpenSaveModal,
  onToggleInspector,
  onCloseCurrentDoc,
}) => {
  const [fileMenuOpen, setFileMenuOpen] = useState(false);

  return (
    <div className="flex items-center gap-1 shrink-0">
      <input
        value={activeTitle}
        onChange={(e) => onChangeActiveTitle(e.target.value)}
        placeholder="Tên tài liệu..."
        className="hidden xl:block w-40 bg-slate-950/70 border border-slate-800 focus:border-sky-500 rounded-lg px-2 py-1 text-xs font-semibold text-slate-100 focus:outline-none truncate"
        title={lastSavedAt ? `Đã lưu lúc ${lastSavedAt}` : 'Đổi tên tài liệu'}
      />

      <button
        type="button"
        onClick={onOpenSaveModal}
        className="inline-flex items-center gap-1 rounded-lg bg-gradient-to-r from-indigo-600 to-sky-600 hover:opacity-95 px-2 sm:px-2.5 py-1 text-xs font-bold text-white shadow-sm shrink-0"
        title="Lưu & Xuất file (DOCX, PDF, MD, XLSX)"
      >
        <Download size={13} />
        <span className="hidden sm:inline">Lưu</span>
      </button>

      <div className="relative shrink-0">
        <button
          type="button"
          onClick={() => setFileMenuOpen((v) => !v)}
          className="p-1 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 hover:text-white border border-slate-700"
          title="Tùy chọn nội hàm file (Stamp, Watermark, Mật khẩu)"
        >
          <MoreVertical size={13} />
        </button>
        {fileMenuOpen && (
          <div className="absolute right-0 mt-1.5 w-60 rounded-xl bg-slate-900 border border-slate-700 shadow-2xl py-1.5 z-50 text-xs">
            <div className="px-3 py-1.5 border-b border-slate-800">
              <div className="text-[10px] font-bold uppercase tracking-wider text-slate-400">Tài liệu hiện tại</div>
              <div className="text-slate-100 font-semibold truncate">{activeTitle || 'Không tiêu đề'}</div>
              {lastSavedAt && <div className="text-[10px] text-emerald-400">Đã lưu lúc {lastSavedAt}</div>}
            </div>
            <button
              type="button"
              onClick={() => {
                onToggleInspector();
                setFileMenuOpen(false);
              }}
              className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2"
            >
              <SlidersHorizontal size={13} className="text-cyan-400" /> Stamp, Watermark & Bảo mật
            </button>
            <button
              type="button"
              onClick={() => {
                onOpenSaveModal();
                setFileMenuOpen(false);
              }}
              className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2"
            >
              <Download size={13} className="text-sky-400" /> Xuất định dạng khác (PDF / DOCX / MD)
            </button>
          </div>
        )}
      </div>

      <button
        type="button"
        onClick={onCloseCurrentDoc}
        className="p-1 rounded-lg bg-rose-500/10 hover:bg-rose-600 border border-rose-500/30 text-rose-300 hover:text-white transition shrink-0"
        title="Đóng tài liệu hiện thời"
      >
        <X size={13} />
      </button>
    </div>
  );
};

export const OfficeDocumentTabsBar: React.FC<OfficeFileIntrinsicProps> = (props) => {
  return (
    <div className="flex items-center justify-between gap-2 rounded-xl bg-slate-900/90 border border-slate-800 px-2.5 py-1 print:hidden">
      <input
        value={props.activeTitle}
        onChange={(e) => props.onChangeActiveTitle(e.target.value)}
        placeholder="Tên bảng tính..."
        className="flex-1 min-w-0 max-w-xs bg-slate-950/70 border border-slate-800 focus:border-sky-500 rounded-lg px-2 py-1 text-xs font-semibold text-slate-100 focus:outline-none truncate"
      />
      <OfficeFileIntrinsicActions {...props} />
    </div>
  );
};
