import React, { useState } from 'react';
import {
  ChevronDown,
  FileArchive,
  FileSpreadsheet,
  FileText,
  Home,
  Images,
  PanelLeft,
  PanelTopClose,
  Plus,
  Scissors,
  Sparkles,
  Upload,
  Wrench,
  X,
} from 'lucide-react';
import type { OfficeTabItem } from './OfficeDocumentTabsBar';

interface Props {
  isLoading: boolean;
  showAiBar: boolean;
  onToggleAiBar: () => void;
  onPickFile: () => void;
  onNewDoc: () => void;
  onNewSheet: () => void;
  onOpenMerger: () => void;
  onOpenPdfPro: () => void;
  onOpenArchive: () => void;
  onGoHome: () => void;
  onGoKids: () => void;
  onToggleZenMode: () => void;
  // Integrated Tabs & Outline (Unified Bar 1)
  tabs: OfficeTabItem[];
  activeTabId: string;
  isDocClosed: boolean;
  showOutline: boolean;
  onToggleOutline: () => void;
  onSelectTab: (id: string) => void;
  onCloseTab: (id: string) => void;
}

export const OfficeTopCommandBar: React.FC<Props> = ({
  isLoading,
  showAiBar,
  onToggleAiBar,
  onPickFile,
  onNewDoc,
  onNewSheet,
  onOpenMerger,
  onOpenPdfPro,
  onOpenArchive,
  onGoHome,
  onGoKids,
  onToggleZenMode,
  tabs,
  activeTabId,
  isDocClosed,
  showOutline,
  onToggleOutline,
  onSelectTab,
  onCloseTab,
}) => {
  const [newOpen, setNewOpen] = useState(false);
  const [toolsOpen, setToolsOpen] = useState(false);

  return (
    <header className="relative z-40 rounded-xl bg-slate-900/95 border border-slate-800/90 px-2 py-1 flex items-center justify-between gap-1.5 shadow-lg backdrop-blur-md print:hidden">
      {/* Left: Home + Mở + Mới + Dàn ý + Tabs (single non-wrapping row) */}
      <div className="flex items-center gap-1 flex-1 min-w-0">
        <button
          type="button"
          onClick={onGoHome}
          className="inline-flex items-center gap-1 rounded-lg bg-slate-800/80 hover:bg-slate-700 px-2 py-1 text-xs font-bold text-slate-200 transition shrink-0"
          title="Quay về Trang chính"
        >
          <Home className="w-3.5 h-3.5 text-sky-400" />
          <span className="hidden xl:inline">Free Office</span>
        </button>

        <button
          type="button"
          onClick={onPickFile}
          disabled={isLoading}
          className="inline-flex items-center gap-1 rounded-lg bg-sky-600/20 hover:bg-sky-600/35 border border-sky-500/35 px-2 py-1 text-xs font-bold text-sky-200 transition shrink-0"
          title="Mở file từ máy"
        >
          <Upload className="w-3.5 h-3.5" />
          <span className="hidden sm:inline">{isLoading ? 'Đang mở...' : 'Mở'}</span>
        </button>

        <div className="relative shrink-0">
          <button
            type="button"
            onClick={() => { setNewOpen((v) => !v); setToolsOpen(false); }}
            className="inline-flex items-center gap-0.5 rounded-lg bg-slate-800 hover:bg-slate-700 border border-slate-700 px-2 py-1 text-xs font-bold text-slate-200 transition"
            title="Tạo tài liệu mới"
          >
            <Plus className="w-3.5 h-3.5 text-emerald-400" />
            <span className="hidden md:inline">Mới</span>
            <ChevronDown className="w-3 h-3 opacity-70" />
          </button>
          {newOpen && (
            <div className="absolute left-0 mt-1.5 w-48 rounded-xl bg-slate-900 border border-slate-700 shadow-2xl py-1 z-50 text-xs">
              <button type="button" onClick={() => { onNewDoc(); setNewOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2">
                <FileText className="w-3.5 h-3.5 text-sky-400" /> Văn bản mới (DOCX/MD)
              </button>
              <button type="button" onClick={() => { onNewSheet(); setNewOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2">
                <FileSpreadsheet className="w-3.5 h-3.5 text-emerald-400" /> Bảng tính mới (Excel)
              </button>
            </div>
          )}
        </div>

        {!isDocClosed && (
          <>
            <span className="h-4 w-px bg-slate-800 mx-0.5 shrink-0" />
            <button
              type="button"
              onClick={onToggleOutline}
              className={`inline-flex items-center gap-1 px-2 py-1 rounded-lg text-xs font-bold shrink-0 border transition ${
                showOutline
                  ? 'bg-cyan-500/15 border-cyan-400/40 text-cyan-200'
                  : 'bg-slate-950 border-slate-800 text-slate-400 hover:text-white'
              }`}
              title={showOutline ? 'Ẩn Dàn ý' : 'Hiện Dàn ý'}
            >
              <PanelLeft className="w-3.5 h-3.5" />
              <span className="hidden lg:inline">Dàn ý</span>
            </button>

            <div className="flex items-center gap-1 flex-1 min-w-0 overflow-x-auto scrollbar-none">
              {tabs.map((tab) => {
                const isActive = tab.id === activeTabId;
                return (
                  <div
                    key={tab.id}
                    onClick={() => onSelectTab(tab.id)}
                    className={`group flex items-center gap-1 px-2 py-1 rounded-lg text-xs font-semibold cursor-pointer max-w-[140px] sm:max-w-[175px] shrink-0 border transition ${
                      isActive
                        ? 'bg-slate-800 border-sky-500/50 text-white shadow-sm'
                        : 'bg-slate-950/70 border-transparent text-slate-400 hover:bg-slate-800/60 hover:text-slate-200'
                    }`}
                  >
                    {tab.docKind === 'XLSX' ? (
                      <FileSpreadsheet className="w-3 h-3 text-emerald-400 shrink-0" />
                    ) : (
                      <FileText className="w-3 h-3 text-sky-400 shrink-0" />
                    )}
                    <span className="truncate">{tab.title || 'Không tiêu đề'}</span>
                    <button
                      type="button"
                      onClick={(e) => {
                        e.stopPropagation();
                        onCloseTab(tab.id);
                      }}
                      className="p-0.5 rounded hover:bg-rose-500/30 text-slate-500 hover:text-rose-200 opacity-75 group-hover:opacity-100 shrink-0"
                      title="Đóng tab"
                    >
                      <X className="w-2.5 h-2.5" />
                    </button>
                  </div>
                );
              })}
            </div>
          </>
        )}
      </div>

      {/* Right: System Tools Dropdown + AI + Zen Mode */}
      <div className="flex items-center gap-1 shrink-0">
        <div className="relative">
          <button
            type="button"
            onClick={() => { setToolsOpen((v) => !v); setNewOpen(false); }}
            className="inline-flex items-center gap-1 rounded-lg bg-slate-800 hover:bg-slate-700 border border-slate-700 px-2 py-1 text-xs font-bold text-slate-200 transition"
            title="Công cụ hệ thống Office"
          >
            <Wrench className="w-3.5 h-3.5 text-amber-400" />
            <span className="hidden lg:inline">Công cụ</span>
            <ChevronDown className="w-3 h-3 opacity-70" />
          </button>
          {toolsOpen && (
            <div className="absolute right-0 mt-1.5 w-56 rounded-xl bg-slate-900 border border-slate-700 shadow-2xl py-1 z-50 text-xs">
              <button type="button" onClick={() => { onOpenMerger(); setToolsOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2">
                <Images className="w-3.5 h-3.5 text-violet-400" /> Ghép Ảnh & OCR
              </button>
              <button type="button" onClick={() => { onOpenPdfPro(); setToolsOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2">
                <Scissors className="w-3.5 h-3.5 text-emerald-400" /> PDF Pro (Nén/Cắt/Ghép)
              </button>
              <button type="button" onClick={() => { onOpenArchive(); setToolsOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2">
                <FileArchive className="w-3.5 h-3.5 text-amber-400" /> 7z Vault (Mã hóa AES-256)
              </button>
              <div className="my-1 border-t border-slate-800" />
              <button type="button" onClick={() => { onGoKids(); setToolsOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-pink-200 flex items-center gap-2">
                <Sparkles className="w-3.5 h-3.5 text-pink-400" /> Kids World Studio
              </button>
            </div>
          )}
        </div>

        <button
          type="button"
          onClick={onToggleAiBar}
          className={`inline-flex items-center gap-1 rounded-lg px-2 py-1 text-xs font-bold border transition ${
            showAiBar
              ? 'bg-violet-600/30 border-violet-400/50 text-violet-100'
              : 'bg-slate-800 hover:bg-slate-700 border-slate-700 text-slate-200'
          }`}
          title="Trợ lý AI Soạn thảo"
        >
          <Sparkles className="w-3.5 h-3.5 text-violet-400" />
          <span className="hidden md:inline">AI</span>
        </button>

        <button
          type="button"
          onClick={onToggleZenMode}
          className="inline-flex items-center gap-1 rounded-lg bg-slate-800 hover:bg-slate-700 border border-slate-700 px-2 py-1 text-xs font-bold text-slate-300 hover:text-white transition"
          title="Thu gọn toàn bộ thanh điều khiển (Zen Mode)"
        >
          <PanelTopClose className="w-3.5 h-3.5" />
          <span className="hidden xl:inline">Thu gọn</span>
        </button>
      </div>
    </header>
  );
};
