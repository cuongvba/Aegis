import React, { Suspense, lazy, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { AlertCircle, FileText, PanelTopOpen, Plus, Upload, X } from 'lucide-react';
import {
  officeWorkspaceService,
  type OfficeParsedDocument,
  type OfficeSheet,
} from '@/services/officeWorkspace.service';
import { RichDocEditorPane } from '@/components/office/RichDocEditorPane';
import { SpreadsheetGridEditor } from '@/components/office/SpreadsheetGridEditor';
import { OfficeAiCopilotBar } from '@/components/office/OfficeAiCopilotBar';
import { ImageBatchMergerModal } from '@/components/office/ImageBatchMergerModal';
import { OfficeTopCommandBar } from '@/components/office/OfficeTopCommandBar';
import {
  DocumentInspectorDrawer,
  type DocumentSecurityState,
} from '@/components/office/DocumentInspectorDrawer';
import { SaveExportModal } from '@/components/office/SaveExportModal';
import { OfficeDocumentTabsBar } from '@/components/office/OfficeDocumentTabsBar';

interface OpenDocTab {
  id: string;
  title: string;
  docKind: 'DOCX' | 'PDF' | 'XLSX' | 'MARKDOWN';
  markdown: string;
  sheets: OfficeSheet[];
  pdfPreviewUrl: string | null;
  warnings: string[];
}

const makeTabId = () => `tab-${Date.now()}-${Math.random().toString(36).slice(2, 6)}`;

const PdfToolboxModal = lazy(() =>
  import('@/components/office/PdfToolboxModal').then((m) => ({ default: m.PdfToolboxModal })),
);
const Archive7zModal = lazy(() =>
  import('@/components/office/Archive7zModal').then((m) => ({ default: m.Archive7zModal })),
);

const DRAFT_STORAGE_KEY = 'aegis-office-studio-draft-v1';

export const OfficeWorkspacePage: React.FC = () => {
  const navigate = useNavigate();
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const [isMergerOpen, setIsMergerOpen] = useState(false);
  const [isPdfToolboxOpen, setIsPdfToolboxOpen] = useState(false);
  const [isArchiveOpen, setIsArchiveOpen] = useState(false);
  const [isSaveModalOpen, setIsSaveModalOpen] = useState(false);
  const [showAiBar, setShowAiBar] = useState(false);
  const [showInspector, setShowInspector] = useState(false);
  const [showOutline, setShowOutline] = useState(true);
  const [zenMode, setZenMode] = useState(false);
  const [isDocClosed, setIsDocClosed] = useState(false);
  const [isCloseConfirmOpen, setIsCloseConfirmOpen] = useState(false);
  const [pendingCloseAfterSave, setPendingCloseAfterSave] = useState(false);
  const [pendingArchiveFile, setPendingArchiveFile] = useState<File | null>(null);
  const [openTabs, setOpenTabs] = useState<OpenDocTab[]>([]);
  const [activeTabId, setActiveTabId] = useState<string>('');
  const [closingTabId, setClosingTabId] = useState<string | null>(null);

  const [docKind, setDocKind] = useState<'DOCX' | 'PDF' | 'XLSX' | 'MARKDOWN'>(() => {
    try {
      const saved = JSON.parse(localStorage.getItem(DRAFT_STORAGE_KEY) || '{}');
      return saved.docKind === 'XLSX' ? 'XLSX' : 'DOCX';
    } catch { return 'DOCX'; }
  });
  const [title, setTitle] = useState(() => {
    try {
      const saved = JSON.parse(localStorage.getItem(DRAFT_STORAGE_KEY) || '{}');
      return saved.title || 'Văn Bản Giáo Án Mới';
    } catch { return 'Văn Bản Giáo Án Mới'; }
  });
  const [markdown, setMarkdown] = useState(() => {
    try {
      const saved = JSON.parse(localStorage.getItem(DRAFT_STORAGE_KEY) || '{}');
      if (saved.markdown) return saved.markdown as string;
    } catch { /* ignore */ }
    return '# Tiêu đề bài giảng\n\nNhập nội dung tại đây...';
  });
  const [sheets, setSheets] = useState<OfficeSheet[]>(() => {
    try {
      const saved = JSON.parse(localStorage.getItem(DRAFT_STORAGE_KEY) || '{}');
      if (Array.isArray(saved.sheets) && saved.sheets.length > 0) return saved.sheets;
    } catch { /* ignore */ }
    return [{ name: 'BangDiem', rows: [['STT', 'Họ và tên', 'Điểm'], ['1', 'Nguyễn Minh Anh', '9.5']] }];
  });
  const [security, setSecurity] = useState<DocumentSecurityState>({
    watermarkEnabled: false,
    watermarkText: 'BẢN QUYỀN AEGIS — LƯU HÀNH NỘI BỘ',
    watermarkStyle: 'DIAGONAL',
    password: '',
    properties: {},
  });

  const [pdfPreviewUrl, setPdfPreviewUrl] = useState<string | null>(null);
  const [warnings, setWarnings] = useState<string[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [lastSavedAt, setLastSavedAt] = useState<string | null>(null);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      try {
        localStorage.setItem(DRAFT_STORAGE_KEY, JSON.stringify({ docKind, title, markdown, sheets }));
        setLastSavedAt(new Date().toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', second: '2-digit' }));
      } catch { /* ignore quota */ }
    }, 450);
    return () => window.clearTimeout(timer);
  }, [docKind, title, markdown, sheets]);

  useEffect(() => {
    setOpenTabs((prev) => {
      if (prev.length === 0) {
        const initId = makeTabId();
        setActiveTabId(initId);
        return [{ id: initId, title, docKind, markdown, sheets, pdfPreviewUrl, warnings }];
      }
      return prev.map((t) =>
        t.id === activeTabId ? { ...t, title, docKind, markdown, sheets, pdfPreviewUrl, warnings } : t
      );
    });
  }, [title, docKind, markdown, sheets, pdfPreviewUrl, warnings]);

  const switchToTab = (tab: OpenDocTab) => {
    setActiveTabId(tab.id);
    setIsDocClosed(false);
    setDocKind(tab.docKind);
    setTitle(tab.title);
    setMarkdown(tab.markdown);
    setSheets(tab.sheets);
    setPdfPreviewUrl(tab.pdfPreviewUrl);
    setWarnings(tab.warnings);
  };

  const openNewTabWithState = (next: Omit<OpenDocTab, 'id'>) => {
    const newTab: OpenDocTab = { id: makeTabId(), ...next };
    setOpenTabs((prev) => (isDocClosed ? [newTab] : [...prev, newTab]));
    switchToTab(newTab);
  };

  const applyParsedDocument = (parsed: OfficeParsedDocument, rawFile?: File) => {
    const nextPdfUrl = parsed.documentKind === 'PDF' && rawFile ? URL.createObjectURL(rawFile) : null;
    const nextSheets = parsed.documentKind === 'XLSX'
      ? (parsed.sheets.length > 0 ? parsed.sheets : [{ name: 'Sheet1', rows: [['Cột 1', 'Cột 2']] }])
      : [{ name: 'Sheet1', rows: [['STT', 'Họ và tên', 'Điểm'], ['1', '', '']] }];
    openNewTabWithState({
      title: parsed.title || parsed.fileName,
      docKind: parsed.documentKind,
      markdown: parsed.documentKind === 'XLSX' ? '' : (parsed.markdownContent || ''),
      sheets: nextSheets,
      pdfPreviewUrl: nextPdfUrl,
      warnings: parsed.warnings || [],
    });
  };

  const handleFilePick = async (file?: File) => {
    if (!file) return;
    if (/\.(7z|zip|tar|gz)$/i.test(file.name)) {
      setPendingArchiveFile(file);
      setIsArchiveOpen(true);
      return;
    }
    setIsLoading(true);
    setError(null);
    setWarnings([]);
    try {
      const parsed = await officeWorkspaceService.parseFile(file);
      applyParsedDocument(parsed, file);
    } catch {
      setError('Không thể đọc tệp này. Vui lòng kiểm tra định dạng .docx, .pdf, .xlsx, .xls, .md hoặc .7z/.zip.');
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="h-[100dvh] overflow-hidden flex flex-col bg-slate-950 text-slate-100 p-2 sm:p-3 print:h-auto print:overflow-visible">
      <input
        ref={fileInputRef}
        type="file"
        accept=".docx,.pdf,.png,.jpg,.jpeg,.webp,.xlsx,.xls,.csv,.md,.txt,.7z,.zip"
        className="hidden"
        onChange={(e) => handleFilePick(e.target.files?.[0])}
      />

      <div className="w-full flex-1 min-h-0 flex flex-col gap-2">
        {zenMode && !isDocClosed ? (
          <div className="fixed top-3 right-4 z-50 flex items-center gap-1.5 rounded-full bg-slate-900/90 backdrop-blur-md border border-slate-700 px-3 py-1.5 shadow-2xl print:hidden">
            <button
              type="button"
              onClick={() => setZenMode(false)}
              className="inline-flex items-center gap-1.5 text-xs font-bold text-cyan-300 hover:text-white px-2 py-0.5 rounded-full hover:bg-slate-800 transition"
              title="Hiện lại thanh menu & công cụ"
            >
              <PanelTopOpen className="w-3.5 h-3.5" /> Hiện Menu
            </button>
            <span className="h-3.5 w-px bg-slate-700" />
            <button
              type="button"
              onClick={() => setIsCloseConfirmOpen(true)}
              className="inline-flex items-center gap-1 text-xs font-bold text-rose-300 hover:text-white px-2 py-0.5 rounded-full hover:bg-rose-600/80 transition"
              title="Đóng tài liệu hiện thời"
            >
              <X className="w-3.5 h-3.5" /> Đóng
            </button>
          </div>
        ) : (
          <OfficeTopCommandBar
            isLoading={isLoading}
            showAiBar={showAiBar}
            onToggleAiBar={() => setShowAiBar((v) => !v)}
            onPickFile={() => fileInputRef.current?.click()}
            onNewDoc={() =>
              openNewTabWithState({
                title: `Văn Bản Mới ${openTabs.length + 1}`,
                docKind: 'DOCX',
                markdown: '# Tiêu đề bài giảng\n\nNhập nội dung tại đây...',
                sheets: [{ name: 'Sheet1', rows: [['STT', 'Họ và tên', 'Điểm'], ['1', '', '']] }],
                pdfPreviewUrl: null,
                warnings: [],
              })
            }
            onNewSheet={() =>
              openNewTabWithState({
                title: `Bảng Tính Mới ${openTabs.length + 1}`,
                docKind: 'XLSX',
                markdown: '',
                sheets: [{ name: 'Sheet1', rows: [['STT', 'Họ và tên', 'Điểm'], ['1', '', '']] }],
                pdfPreviewUrl: null,
                warnings: [],
              })
            }
            onOpenMerger={() => setIsMergerOpen(true)}
            onOpenPdfPro={() => setIsPdfToolboxOpen(true)}
            onOpenArchive={() => { setPendingArchiveFile(null); setIsArchiveOpen(true); }}
            onGoHome={() => navigate('/')}
            onGoKids={() => navigate('/kids')}
            onToggleZenMode={() => setZenMode(true)}
            tabs={openTabs}
            activeTabId={activeTabId}
            isDocClosed={isDocClosed}
            showOutline={showOutline}
            onToggleOutline={() => setShowOutline((v) => !v)}
            onSelectTab={(id) => {
              const found = openTabs.find((t) => t.id === id);
              if (found) switchToTab(found);
            }}
            onCloseTab={(id) => {
              setClosingTabId(id);
              setIsCloseConfirmOpen(true);
            }}
          />
        )}

        {!zenMode && docKind === 'XLSX' && openTabs.length > 0 && !isDocClosed && (
          <OfficeDocumentTabsBar
            activeTitle={title}
            onChangeActiveTitle={setTitle}
            lastSavedAt={lastSavedAt}
            onOpenSaveModal={() => setIsSaveModalOpen(true)}
            onToggleInspector={() => setShowInspector((v) => !v)}
            onCloseCurrentDoc={() => {
              setClosingTabId(activeTabId);
              setIsCloseConfirmOpen(true);
            }}
          />
        )}

        {!zenMode && showAiBar && !isDocClosed && (
          <OfficeAiCopilotBar
            docKind={docKind}
            title={title}
            markdownContent={markdown}
            sheets={sheets}
            onReplaceMarkdown={(nextMd: string) => setMarkdown(nextMd)}
            onAppendMarkdown={(addMd: string) => setMarkdown((prev: string) => `${prev.trim()}\n\n---\n\n${addMd}`)}
            onKidsCreated={() => navigate('/kids')}
          />
        )}

        {(error || warnings.length > 0) && (
          <div className="rounded-xl bg-amber-950/50 border border-amber-500/40 px-4 py-2 text-xs text-amber-200 flex items-center gap-2 print:hidden">
            <AlertCircle size={15} className="text-amber-400 shrink-0" />
            <span>{error || warnings.join(' | ')}</span>
          </div>
        )}

        <div className="flex-1 min-h-0 flex flex-col lg:flex-row gap-2 items-stretch">
          <div className="flex-1 min-w-0 min-h-0 flex flex-col relative">
            {security.watermarkEnabled && security.watermarkText.trim() && (
              <div className="pointer-events-none select-none absolute inset-0 z-20 flex items-center justify-center overflow-hidden print:hidden">
                {security.watermarkStyle === 'DIAGONAL' ? (
                  <span className="-rotate-30 text-2xl sm:text-4xl font-black tracking-widest text-rose-500/15 uppercase text-center px-6">
                    {security.watermarkText}
                  </span>
                ) : (
                  <span className="absolute top-14 right-6 border-2 border-rose-500/45 text-rose-400/60 px-3 py-1 rounded-lg text-xs font-black uppercase">
                    {security.watermarkText}
                  </span>
                )}
              </div>
            )}

            {isDocClosed ? (
              <div className="rounded-2xl border border-slate-800 bg-slate-900/70 p-12 text-center space-y-4">
                <FileText className="w-12 h-12 text-sky-400 mx-auto opacity-80" />
                <h2 className="text-lg font-black text-white">Đã đóng tài liệu</h2>
                <p className="text-xs text-slate-400">Chọn mở tệp từ máy hoặc khởi tạo tài liệu mới để tiếp tục làm việc.</p>
                <div className="flex flex-wrap justify-center gap-2 pt-2">
                  <button type="button" onClick={() => fileInputRef.current?.click()} className="inline-flex items-center gap-1.5 rounded-xl bg-sky-600 hover:bg-sky-500 px-4 py-2 text-xs font-bold text-white">
                    <Upload size={14} /> Mở File
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setIsDocClosed(false);
                      setZenMode(false);
                      setDocKind('DOCX');
                      setTitle('Tài Liệu Mới');
                      setMarkdown('# Tiêu đề mới\n\nNhập nội dung tại đây...');
                    }}
                    className="inline-flex items-center gap-1.5 rounded-xl bg-slate-800 hover:bg-slate-700 border border-slate-700 px-4 py-2 text-xs font-bold text-slate-200"
                  >
                    <Plus size={14} /> Tạo Văn Bản Mới
                  </button>
                </div>
              </div>
            ) : docKind === 'XLSX' ? (
              <SpreadsheetGridEditor sheets={sheets} onChange={setSheets} />
            ) : pdfPreviewUrl ? (
              <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
                <div className="rounded-2xl border border-slate-700 bg-slate-900 overflow-hidden h-[74vh] print:hidden">
                  <iframe src={pdfPreviewUrl} title={title} className="w-full h-full border-0" />
                </div>
                <RichDocEditorPane
                  value={markdown}
                  onChange={setMarkdown}
                  documentTitle={title}
                  zenMode={zenMode}
                  showOutline={showOutline}
                  fileActions={{
                    activeTitle: title,
                    onChangeActiveTitle: setTitle,
                    lastSavedAt,
                    onOpenSaveModal: () => setIsSaveModalOpen(true),
                    onToggleInspector: () => setShowInspector((v) => !v),
                    onCloseCurrentDoc: () => {
                      setClosingTabId(activeTabId);
                      setIsCloseConfirmOpen(true);
                    },
                  }}
                />
              </div>
            ) : (
              <RichDocEditorPane
                value={markdown}
                onChange={setMarkdown}
                documentTitle={title}
                zenMode={zenMode}
                showOutline={showOutline}
                fileActions={{
                  activeTitle: title,
                  onChangeActiveTitle: setTitle,
                  lastSavedAt,
                  onOpenSaveModal: () => setIsSaveModalOpen(true),
                  onToggleInspector: () => setShowInspector((v) => !v),
                  onCloseCurrentDoc: () => {
                    setClosingTabId(activeTabId);
                    setIsCloseConfirmOpen(true);
                  },
                }}
              />
            )}
          </div>

          <DocumentInspectorDrawer
            open={showInspector}
            state={security}
            onChange={setSecurity}
            onClose={() => setShowInspector(false)}
          />
        </div>
      </div>

      <SaveExportModal
        open={isSaveModalOpen}
        docKind={docKind}
        title={title}
        markdown={markdown}
        sheets={sheets}
        security={security}
        onUpdateSecurity={setSecurity}
        onRenameTitle={setTitle}
        onClose={() => {
          setIsSaveModalOpen(false);
          if (pendingCloseAfterSave) {
            setPendingCloseAfterSave(false);
            setIsDocClosed(true);
            setZenMode(false);
          }
        }}
      />

      {isCloseConfirmOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 backdrop-blur-sm p-4">
          <div className="w-full max-w-md rounded-2xl bg-slate-900 border border-slate-700 p-5 space-y-4 shadow-2xl">
            <h3 className="text-base font-black text-white">Đóng tài liệu "{title}"?</h3>
            <p className="text-xs text-slate-300">
              Bạn có muốn lưu / xuất tài liệu hiện thời trước khi đóng không?
            </p>
            <div className="flex flex-wrap justify-end gap-2 pt-1">
              <button
                type="button"
                onClick={() => setIsCloseConfirmOpen(false)}
                className="px-3 py-1.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-xs font-bold text-slate-200"
              >
                Hủy
              </button>
              <button
                type="button"
                onClick={() => {
                  setIsCloseConfirmOpen(false);
                  const targetId = closingTabId || activeTabId;
                  setClosingTabId(null);
                  const remaining = openTabs.filter((t) => t.id !== targetId);
                  setOpenTabs(remaining);
                  if (remaining.length > 0) {
                    switchToTab(remaining[remaining.length - 1]);
                  } else {
                    if (pdfPreviewUrl) { URL.revokeObjectURL(pdfPreviewUrl); setPdfPreviewUrl(null); }
                    setMarkdown('');
                    setTitle('Tài Liệu Mới');
                    localStorage.removeItem(DRAFT_STORAGE_KEY);
                    setIsDocClosed(true);
                    setZenMode(false);
                  }
                }}
                className="px-3 py-1.5 rounded-xl bg-rose-600/20 border border-rose-500/40 hover:bg-rose-600 text-xs font-bold text-rose-200 hover:text-white"
              >
                Không lưu & Đóng
              </button>
              <button
                type="button"
                onClick={() => {
                  setIsCloseConfirmOpen(false);
                  setPendingCloseAfterSave(true);
                  setIsSaveModalOpen(true);
                }}
                className="px-4 py-1.5 rounded-xl bg-gradient-to-r from-indigo-600 to-sky-600 hover:opacity-95 text-xs font-black text-white"
              >
                Lưu & Đóng
              </button>
            </div>
          </div>
        </div>
      )}

      <ImageBatchMergerModal
        open={isMergerOpen}
        onClose={() => setIsMergerOpen(false)}
        onApplyToStudio={(nextTitle, nextMd) => {
          setDocKind('DOCX');
          setPdfPreviewUrl(null);
          setTitle(nextTitle);
          setMarkdown(nextMd);
          setWarnings([]);
        }}
      />
      {isPdfToolboxOpen && (
        <Suspense fallback={null}>
          <PdfToolboxModal open={isPdfToolboxOpen} onClose={() => setIsPdfToolboxOpen(false)} />
        </Suspense>
      )}
      {isArchiveOpen && (
        <Suspense fallback={null}>
          <Archive7zModal
            open={isArchiveOpen}
            initialArchiveFile={pendingArchiveFile}
            onClose={() => { setIsArchiveOpen(false); setPendingArchiveFile(null); }}
            onOpenParsedDoc={(parsed) => applyParsedDocument(parsed)}
          />
        </Suspense>
      )}
    </div>
  );
};

export default OfficeWorkspacePage;
