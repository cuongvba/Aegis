import React, { useEffect, useMemo, useRef, useState } from 'react';
import {
  Sigma,
  Eye,
  PenLine,
  Columns2,
  Sparkles,
  Search,
  FileSpreadsheet,
  Scissors,
  Columns3,
  BookOpen,
  RectangleVertical,
  RectangleHorizontal,
  Sliders,
  ChevronDown,
} from 'lucide-react';
import { MathFormulaStudioModal } from '@/components/common/math-studio/MathFormulaStudioModal';
import { DocumentOutlineSidebar } from './DocumentOutlineSidebar';
import { FindReplaceBar } from './FindReplaceBar';
import { VisualDocsCanvas } from './VisualDocsCanvas';
import { PaginatedA4Viewer, type MarginPreset } from './PaginatedA4Viewer';
import { DocumentOverviewAndReaderModal } from './DocumentOverviewAndReaderModal';
import { PAPER_SPECS, type PageOrientation, type PaperSizeCode } from './pageLayoutConfig';
import { OfficeFileIntrinsicActions, type OfficeFileIntrinsicProps } from './OfficeDocumentTabsBar';

interface RichDocEditorPaneProps {
  value: string;
  onChange: (next: string) => void;
  documentTitle?: string;
  zenMode?: boolean;
  showOutline?: boolean;
  fileActions?: OfficeFileIntrinsicProps;
}

export const RichDocEditorPane: React.FC<RichDocEditorPaneProps> = ({
  value,
  onChange,
  documentTitle,
  zenMode = false,
  showOutline = true,
  fileActions,
}) => {
  const [mode, setMode] = useState<'visual' | 'split' | 'preview'>('visual');
  const [isMathModalOpen, setIsMathModalOpen] = useState(false);
  const [isReaderOpen, setIsReaderOpen] = useState(false);
  const [showFindReplace, setShowFindReplace] = useState(false);
  const [zoomPct, setZoomPct] = useState(100);
  const [fontFamily, setFontFamily] = useState("'Inter', system-ui, sans-serif");
  const [fontSizePx, setFontSizePx] = useState(15);
  const [lineHeight, setLineHeight] = useState(1.55);
  const [marginPreset, setMarginPreset] = useState<MarginPreset>('normal');
  const [twoColumnExam, setTwoColumnExam] = useState(false);
  const [paperSize, setPaperSize] = useState<PaperSizeCode>('A4');
  const [orientation, setOrientation] = useState<PageOrientation>('portrait');
  const [splitPct, setSplitPct] = useState(46);
  const [mobileSplitPct, setMobileSplitPct] = useState(44);
  const [isDesktop, setIsDesktop] = useState(() => (typeof window !== 'undefined' ? window.innerWidth >= 1024 : true));
  const [pagePopoverOpen, setPagePopoverOpen] = useState(false);
  const [insertMenuOpen, setInsertMenuOpen] = useState(false);
  const splitContainerRef = useRef<HTMLDivElement | null>(null);
  const textareaRef = useRef<HTMLTextAreaElement | null>(null);

  useEffect(() => {
    const mq = window.matchMedia('(min-width: 1024px)');
    const sync = () => setIsDesktop(mq.matches);
    sync();
    mq.addEventListener('change', sync);
    return () => mq.removeEventListener('change', sync);
  }, []);

  const startResizeSplit = (e: React.PointerEvent) => {
    e.preventDefault();
    const container = splitContainerRef.current;
    if (!container) return;
    const onMove = (ev: PointerEvent) => {
      const rect = container.getBoundingClientRect();
      if (isDesktop) {
        if (rect.width <= 0) return;
        const pct = ((ev.clientX - rect.left) / rect.width) * 100;
        setSplitPct(Math.max(22, Math.min(78, Math.round(pct))));
      } else {
        if (rect.height <= 0) return;
        const pct = ((ev.clientY - rect.top) / rect.height) * 100;
        setMobileSplitPct(Math.max(20, Math.min(80, Math.round(pct))));
      }
    };
    const onUp = () => {
      window.removeEventListener('pointermove', onMove);
      window.removeEventListener('pointerup', onUp);
    };
    window.addEventListener('pointermove', onMove);
    window.addEventListener('pointerup', onUp);
  };
  const prevLenRef = useRef(0);

  useEffect(() => {
    const jumped = Math.abs((value?.length || 0) - prevLenRef.current) > 120;
    prevLenRef.current = value?.length || 0;
    if (jumped && /(\$[^$\n]+\$|data:image\/)/i.test(value)) {
      setMode('split');
    }
  }, [value]);

  const stats = useMemo(() => {
    const words = value.trim() ? value.trim().split(/\s+/).length : 0;
    const formulas = (value.match(/\$\$[\s\S]*?\$\$|\$[^$\n]+\$/g) || []).length;
    const lines = value ? value.split('\n').length : 0;
    return { words, formulas, lines };
  }, [value]);

  const insertAtCursor = (snippet: string) => {
    if (mode !== 'split') {
      onChange((value ? value + '\n' : '') + snippet);
      return;
    }
    const el = textareaRef.current;
    if (!el) {
      onChange((value ? value + '\n' : '') + snippet);
      return;
    }
    const start = el.selectionStart ?? value.length;
    const end = el.selectionEnd ?? value.length;
    const next = value.slice(0, start) + snippet + value.slice(end);
    onChange(next);
    window.setTimeout(() => {
      el.focus();
      const caret = start + snippet.length;
      el.setSelectionRange(caret, caret);
    }, 0);
  };

  const applyTemplate = (kind: 'math' | 'lesson5e') => {
    if (kind === 'math') {
      onChange(
        '# Đề Kiểm Tra Toán Học (Chuẩn LaTeX + KaTeX)\n\n' +
          '## Phần I. Trắc nghiệm\n\n' +
          '**Câu 1:** Giải phương trình bậc hai $ax^2 + bx + c = 0$ ($a \\neq 0$) bằng công thức nghiệm:\n' +
          '$$x = \\frac{-b \\pm \\sqrt{b^2 - 4ac}}{2a}$$\n\n' +
          '---page---\n\n' +
          '## Phần II. Tự luận\n\n' +
          '**Câu 2:** Tính tích phân xác định:\n' +
          '$$I = \\int_0^1 (3x^2 + 2x)\\,dx$$\n\n' +
          '| Tiêu chí | Điểm tối đa |\n| --- | --- |\n| Trình bày công thức | 5.0 |\n| Đáp số chính xác | 5.0 |'
      );
      setMode('split');
    } else {
      onChange(
        '# Giáo Án Theo Mô Hình 5E\n\n' +
          '## 1. Gắn kết (Engage)\n- Đặt câu hỏi gợi mở liên hệ thực tế trong 5 phút.\n\n' +
          '## 2. Khám phá (Explore)\n- Học sinh thảo luận nhóm và ghi nhận kết quả vào phiếu.\n\n' +
          '## 3. Giải thích (Explain) & Áp dụng (Elaborate)\n- Giáo viên chuẩn hóa khái niệm trọng tâm.\n\n' +
          '| Hoạt động | Thời lượng | Hình thức |\n| --- | --- | --- |\n| Khởi động | 5 phút | Cả lớp |\n| Thực hành | 20 phút | Nhóm 4 |'
      );
    }
  };

  const handleJumpToHeading = (_heading: string, lineIndex: number) => {
    if (mode !== 'split') setMode('split');
    window.setTimeout(() => {
      const el = textareaRef.current;
      if (!el) return;
      const lines = value.split('\n').slice(0, lineIndex);
      const pos = lines.join('\n').length;
      el.focus();
      el.setSelectionRange(pos, pos);
    }, 40);
  };

  return (
    <div className="h-full flex-1 min-h-0 flex flex-col gap-2">
      {/* Bar 2: Unified File Intrinsic & View Mode Micro-Bar (always 1 single line) */}
      {!zenMode && (
      <div className="relative z-30 flex flex-nowrap items-center justify-between gap-1.5 rounded-xl bg-slate-900/90 border border-slate-800 px-2 py-1 print:hidden">
        {/* Left: Segmented View Tab Switcher (Đọc | Soạn | Song song) */}
        <div className="inline-flex rounded-lg bg-slate-950 p-0.5 text-xs font-bold shrink-0">
          <button type="button" onClick={() => setMode('preview')} className={`px-2 sm:px-2.5 py-1 rounded-md transition ${mode === 'preview' ? 'bg-emerald-600 text-white' : 'text-slate-400 hover:text-white'}`} title="Chế độ Đọc">
            <Eye size={13} className="inline sm:mr-1" /> <span className="hidden xs:inline sm:inline">Đọc</span>
          </button>
          <button type="button" onClick={() => setMode('visual')} className={`px-2 sm:px-2.5 py-1 rounded-md transition ${mode === 'visual' ? 'bg-sky-600 text-white' : 'text-slate-400 hover:text-white'}`} title="Chế độ Soạn">
            <PenLine size={13} className="inline sm:mr-1" /> <span className="hidden xs:inline sm:inline">Soạn</span>
          </button>
          <button type="button" onClick={() => setMode('split')} className={`px-2 sm:px-2.5 py-1 rounded-md transition ${mode === 'split' ? 'bg-indigo-600 text-white' : 'text-slate-400 hover:text-white'}`} title="Chế độ Song song (Trái/Phải trên PC, Trên/Dưới trên Mobile)">
            <Columns2 size={13} className="inline sm:mr-1" /> <span className="hidden sm:inline">Song song</span>
          </button>
        </div>

        {/* Right: Formula + Page Popover + Insert Menu + File Actions (Save / ⋮ / X) */}
        <div className="flex items-center gap-1 shrink-0">
          <button type="button" onClick={() => setIsMathModalOpen(true)} className="inline-flex items-center gap-1 rounded-lg bg-amber-500/15 border border-amber-400/40 hover:bg-amber-500/25 px-2 py-1 text-xs font-bold text-amber-300" title="Chèn Công thức Toán / KaTeX">
            <Sigma size={13} />
            <span className="hidden md:inline">Công thức</span>
          </button>

          <div className="relative">
            <button
              type="button"
              onClick={() => { setPagePopoverOpen((v) => !v); setInsertMenuOpen(false); }}
              className="inline-flex items-center gap-1 rounded-lg bg-slate-800 hover:bg-slate-700 border border-slate-700 px-2 py-1 text-xs font-bold text-slate-200"
              title="Khổ giấy, hướng trang, zoom & cỡ chữ"
            >
              <Sliders size={12} className="text-cyan-400" />
              <span className="hidden sm:inline">{paperSize} • {orientation === 'portrait' ? 'Dọc' : 'Ngang'} • {zoomPct}%</span>
              <span className="sm:hidden">{paperSize}</span>
              <ChevronDown size={11} />
            </button>
            {pagePopoverOpen && (
              <div className="absolute right-0 mt-1.5 w-72 rounded-xl bg-slate-900 border border-slate-700 shadow-2xl p-3 z-50 space-y-2.5 text-xs">
                <div className="grid grid-cols-2 gap-2">
                  <select value={paperSize} onChange={(e) => setPaperSize(e.target.value as PaperSizeCode)} className="rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-cyan-200">
                    {Object.values(PAPER_SPECS).map((spec) => (
                      <option key={spec.code} value={spec.code}>{spec.label}</option>
                    ))}
                  </select>
                  <button type="button" onClick={() => setOrientation((o) => (o === 'portrait' ? 'landscape' : 'portrait'))} className="inline-flex items-center justify-center gap-1 rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-cyan-200">
                    {orientation === 'portrait' ? <RectangleVertical size={13} /> : <RectangleHorizontal size={13} />}
                    <span>{orientation === 'portrait' ? 'Khổ Dọc' : 'Khổ Ngang'}</span>
                  </button>
                </div>
                <div className="grid grid-cols-3 gap-2">
                  <select value={zoomPct} onChange={(e) => setZoomPct(Number(e.target.value))} className="rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-slate-200">
                    <option value={80}>80%</option><option value={90}>90%</option><option value={100}>100%</option><option value={115}>115%</option><option value={125}>125%</option>
                  </select>
                  <select value={fontSizePx} onChange={(e) => setFontSizePx(Number(e.target.value))} className="rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-slate-200">
                    <option value={13}>13px</option><option value={15}>15px</option><option value={16}>16px</option><option value={18}>18px</option>
                  </select>
                  <select value={lineHeight} onChange={(e) => setLineHeight(Number(e.target.value))} className="rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-slate-200">
                    <option value={1.35}>1.35</option><option value={1.55}>1.55</option><option value={1.8}>1.80</option>
                  </select>
                </div>
                <div className="grid grid-cols-2 gap-2">
                  <select value={fontFamily} onChange={(e) => setFontFamily(e.target.value)} className="rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-slate-200">
                    <option value="'Inter', system-ui, sans-serif">Sans</option>
                    <option value="'Georgia', 'Times New Roman', serif">Serif</option>
                    <option value="'JetBrains Mono', monospace">Mono</option>
                  </select>
                  <select value={marginPreset} onChange={(e) => setMarginPreset(e.target.value as MarginPreset)} className="rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-slate-200">
                    <option value="narrow">Lề hẹp</option><option value="normal">Lề chuẩn</option><option value="wide">Lề rộng</option>
                  </select>
                </div>
                <button type="button" onClick={() => setTwoColumnExam((v) => !v)} className={`w-full inline-flex items-center justify-center gap-1 rounded-lg py-1.5 font-bold border ${twoColumnExam ? 'bg-sky-500/20 border-sky-400 text-sky-200' : 'bg-slate-950 border-slate-700 text-slate-300'}`}>
                  <Columns3 size={13} /> Chia 2 Cột Đề Thi
                </button>
              </div>
            )}
          </div>

          <div className="relative">
            <button
              type="button"
              onClick={() => { setInsertMenuOpen((v) => !v); setPagePopoverOpen(false); }}
              className="inline-flex items-center gap-1 rounded-lg bg-slate-800 hover:bg-slate-700 border border-slate-700 px-2 py-1 text-xs font-bold text-slate-200"
              title="Chèn mẫu đề, ngắt trang, tìm/thay thế"
            >
              <span className="hidden md:inline">Chèn</span>
              <span className="md:hidden">+</span>
              <ChevronDown size={11} />
            </button>
            {insertMenuOpen && (
              <div className="absolute right-0 mt-1.5 w-48 rounded-xl bg-slate-900 border border-slate-700 shadow-2xl py-1 z-50 text-xs">
                <button type="button" onClick={() => { setIsReaderOpen(true); setInsertMenuOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-violet-200 flex items-center gap-2"><BookOpen size={13} /> Đọc Toàn Màn Hình</button>
                <button type="button" onClick={() => { setShowFindReplace((v) => !v); setInsertMenuOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2"><Search size={13} /> Tìm / Thay thế</button>
                <button type="button" onClick={() => { insertAtCursor('\n\n---page---\n\n'); setInsertMenuOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-slate-200 flex items-center gap-2"><Scissors size={13} /> Chèn Ngắt trang</button>
                <button type="button" onClick={() => { applyTemplate('math'); setInsertMenuOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-indigo-200 flex items-center gap-2"><Sparkles size={13} /> Mẫu Đề Toán</button>
                <button type="button" onClick={() => { applyTemplate('lesson5e'); setInsertMenuOpen(false); }} className="w-full px-3 py-2 text-left hover:bg-slate-800 text-emerald-200 flex items-center gap-2"><FileSpreadsheet size={13} /> Mẫu Giáo Án 5E</button>
              </div>
            )}
          </div>

          {fileActions && (
            <>
              <span className="h-4 w-px bg-slate-800 mx-0.5 shrink-0" />
              <OfficeFileIntrinsicActions {...fileActions} />
            </>
          )}
        </div>
      </div>
      )}

      {!zenMode && showFindReplace && (
        <FindReplaceBar markdown={value} onChange={onChange} onClose={() => setShowFindReplace(false)} />
      )}

      {/* Main Workspace: Outline Sidebar + Active Mode (auto-fills remaining viewport height & width) */}
      <div className="flex-1 min-h-0 flex gap-2.5 items-stretch">
        {!zenMode && showOutline && <DocumentOutlineSidebar markdown={value} onJumpToHeading={handleJumpToHeading} />}

        {mode === 'visual' ? (
          <VisualDocsCanvas
            markdown={value}
            onSyncMarkdown={onChange}
            onOpenMathModal={() => setIsMathModalOpen(true)}
            zoomPct={zoomPct}
            fontFamily={fontFamily}
            fontSizePx={fontSizePx}
            paperSize={paperSize}
            orientation={orientation}
            zenMode={zenMode}
          />
        ) : mode === 'split' ? (
          <div
            ref={splitContainerRef}
            className={
              isDesktop
                ? 'flex-1 min-w-0 min-h-0 flex flex-row items-stretch'
                : 'flex-1 min-w-0 min-h-0 flex flex-col'
            }
          >
            <div
              style={isDesktop ? { width: `${splitPct}%` } : { height: `${mobileSplitPct}%` }}
              className={isDesktop ? 'shrink-0 min-h-0 flex flex-col pr-1' : 'w-full shrink-0 min-h-0 flex flex-col pb-1'}
            >
              <textarea
                ref={textareaRef}
                value={value}
                onChange={(e) => onChange(e.target.value)}
                placeholder="Nhập nội dung giáo án, đề thi hoặc công thức LaTeX ($x^2$, $$\frac{a}{b}$$)..."
                className={
                  isDesktop
                    ? 'w-full h-full flex-1 min-h-0 rounded-2xl border border-slate-700 bg-slate-950 p-4 font-mono text-sm text-slate-100 leading-relaxed focus:border-cyan-400 focus:outline-none resize-none print:hidden'
                    : 'w-full h-full flex-1 min-h-0 rounded-xl border border-slate-700 bg-slate-950 p-3 font-mono text-xs text-slate-100 leading-relaxed focus:border-cyan-400 focus:outline-none resize-none print:hidden'
                }
              />
            </div>

            {isDesktop ? (
              <div
                onPointerDown={startResizeSplit}
                className="w-2.5 cursor-col-resize touch-none flex items-center justify-center group shrink-0 select-none print:hidden"
                title="Kéo trái/phải để điều chỉnh độ rộng khung soạn thảo & xem trước"
              >
                <div className="w-1 h-16 rounded-full bg-slate-700 group-hover:bg-cyan-400 transition-colors" />
              </div>
            ) : (
              <div
                onPointerDown={startResizeSplit}
                className="h-4 w-full cursor-row-resize touch-none flex items-center justify-center gap-2 group shrink-0 select-none print:hidden"
                title="Kéo lên/xuống để điều chỉnh tỷ lệ khung Soạn (trên) & Đọc (dưới)"
              >
                <div className="w-12 h-1.5 rounded-full bg-slate-600 group-hover:bg-cyan-400 transition-colors" />
                <span className="text-[10px] font-bold text-slate-500 group-hover:text-cyan-300">
                  {mobileSplitPct}% / {100 - mobileSplitPct}%
                </span>
              </div>
            )}

            <div
              style={isDesktop ? undefined : { height: `calc(${100 - mobileSplitPct}% - 16px)` }}
              className={isDesktop ? 'flex-1 min-w-0 min-h-0 flex flex-col pl-1' : 'w-full min-h-0 flex flex-col pt-1'}
            >
              <PaginatedA4Viewer
                content={value}
                pageHeader={documentTitle}
                zoomPct={zoomPct}
                fontFamily={fontFamily}
                fontSizePx={fontSizePx}
                lineHeight={lineHeight}
                marginPreset={marginPreset}
                twoColumnExam={twoColumnExam}
                paperSize={paperSize}
                orientation={orientation}
              />
            </div>
          </div>
        ) : (
          <div className="flex-1 min-w-0 min-h-0 flex flex-col">
            <PaginatedA4Viewer
              content={value}
              pageHeader={documentTitle}
              zoomPct={zoomPct}
              fontFamily={fontFamily}
              fontSizePx={fontSizePx}
              lineHeight={lineHeight}
              marginPreset={marginPreset}
              twoColumnExam={twoColumnExam}
              paperSize={paperSize}
              orientation={orientation}
            />
          </div>
        )}
      </div>

      {/* Status Bar */}
      <div className="flex flex-wrap items-center justify-between gap-2 px-2 text-[11px] font-semibold text-slate-400 print:hidden">
        <div className="flex items-center gap-4">
          <span>📝 {stats.words} từ</span>
          <span>📄 {stats.lines} dòng</span>
          <span className="text-amber-300">∑ {stats.formulas} công thức LaTeX/KaTeX</span>
        </div>
        <span>Dùng `---page---` hoặc nút Ngắt trang để chia trang A4 chuẩn xác khi xuất Word & In PDF</span>
      </div>

      <MathFormulaStudioModal
        isOpen={isMathModalOpen}
        onClose={() => setIsMathModalOpen(false)}
        onInsert={(formatted) => insertAtCursor(` ${formatted} `)}
      />
      <DocumentOverviewAndReaderModal
        open={isReaderOpen}
        onClose={() => setIsReaderOpen(false)}
        title={documentTitle || 'Tài liệu Aegis Office'}
        markdown={value}
      />
    </div>
  );
};
