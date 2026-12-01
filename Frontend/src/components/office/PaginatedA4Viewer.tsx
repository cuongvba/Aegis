import React, { useMemo, useRef, useState } from 'react';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import { MathRenderer } from '@/components/common/MathRenderer';
import {
  getAdaptivePaginationBudget,
  getPageDimensions,
  type MarginPreset,
  type PageOrientation,
  type PaperSizeCode,
} from './pageLayoutConfig';

export type { MarginPreset };

interface PaginatedA4ViewerProps {
  content: string;
  pageHeader?: string;
  zoomPct: number;
  fontFamily: string;
  fontSizePx: number;
  lineHeight: number;
  marginPreset: MarginPreset;
  twoColumnExam: boolean;
  paperSize?: PaperSizeCode;
  orientation?: PageOrientation;
}

const MARGIN_PADDING_MAP: Record<MarginPreset, string> = {
  narrow: 'px-6 py-7 sm:px-9 sm:py-9',
  normal: 'px-8 py-10 sm:px-14 sm:py-12',
  wide: 'px-10 py-12 sm:px-20 sm:py-16',
};

function paginateMarkdown(raw: string, maxCharsPerPage: number, maxBlocksPerPage: number): string[] {
  const source = (raw || '').trim();
  if (!source) return ['*Chưa có nội dung.*'];

  const explicitSections = source
    .split(/\n*(?:---page---|<!--\s*Trang\s+\d+\s*-->)\n*/gi)
    .map((s) => s.trim())
    .filter(Boolean);

  const pages: string[] = [];

  for (const section of explicitSections) {
    // Tách theo đoạn trống VÀ tách riêng các mục danh sách (1., 2., -, *)
    const rawBlocks = section
      .split(/\n{2,}|\n(?=(?:\d+\\?\.\s+|[-*]\s+|#{1,6}\s+))/)
      .filter((b) => b.trim().length > 0);

    // Nếu 1 đoạn văn quá dài (> maxCharsPerPage * 0.75, VD: Tóm tắt Abstract > 3000 ký tự), tách mềm theo câu (. ) để không đẩy cả đoạn sang trang sau gây trống trang
    const blocks: string[] = [];
    for (const rb of rawBlocks) {
      if (rb.length > maxCharsPerPage * 0.85 && !rb.includes('$$')) {
        const sentences = rb.split(/(?<=[.!?])\s+(?=[A-ZÀ-Ỹ])/);
        let chunk = '';
        for (const s of sentences) {
          if (chunk && (chunk.length + s.length > Math.round(maxCharsPerPage * 0.45))) {
            blocks.push(chunk);
            chunk = s;
          } else {
            chunk = chunk ? `${chunk} ${s}` : s;
          }
        }
        if (chunk) blocks.push(chunk);
      } else {
        blocks.push(rb);
      }
    }

    let currentBlocks: string[] = [];
    let currentChars = 0;

    for (let bIdx = 0; bIdx < blocks.length; bIdx++) {
      const block = blocks[bIdx];
      // Ước lượng độ dài hiển thị thực tế (bỏ markup LaTeX/Markdown để không ngắt trang non)
      const cleanLen = block
        .replace(/data:image\/[^)\s]+/g, '[IMG]')
        .replace(/\\[a-zA-Z]+/g, 'x')
        .replace(/[\${}*_\\]/g, '')
        .length;
      const isHeading = /^#{1,6}\s+/.test(block.trim());
      const prevWasHeading = currentBlocks.length > 0 && /^#{1,6}\s+/.test(currentBlocks[currentBlocks.length - 1].trim());
      const isQuestionStart = /^(?:\*\*)?(?:Câu|Bài)\s+\d+[\.:]/i.test(block.trim());

      const wouldOverflow =
        currentBlocks.length > 0 &&
        (currentChars + cleanLen > maxCharsPerPage || currentBlocks.length >= maxBlocksPerPage);

      // Không ngắt trang ngay sau Tiêu đề (Keep-with-next)
      if (wouldOverflow && !isHeading && !prevWasHeading && (!isQuestionStart || currentBlocks.length >= 4)) {
        pages.push(currentBlocks.join('\n\n'));
        currentBlocks = [];
        currentChars = 0;
      }

      currentBlocks.push(block);
      currentChars += cleanLen;
    }

    if (currentBlocks.length > 0) {
      pages.push(currentBlocks.join('\n\n'));
    }
  }

  return pages.length > 0 ? pages : ['*Chưa có nội dung.*'];
}

export const PaginatedA4Viewer: React.FC<PaginatedA4ViewerProps> = ({
  content,
  pageHeader,
  zoomPct,
  fontFamily,
  fontSizePx,
  lineHeight,
  marginPreset,
  twoColumnExam,
  paperSize = 'A4',
  orientation = 'portrait',
}) => {
  const dims = useMemo(() => getPageDimensions(paperSize, orientation), [paperSize, orientation]);
  const budget = useMemo(
    () => getAdaptivePaginationBudget(paperSize, orientation, fontSizePx, lineHeight, twoColumnExam),
    [paperSize, orientation, fontSizePx, lineHeight, twoColumnExam]
  );
  const pages = useMemo(
    () => paginateMarkdown(content, budget.maxCharsPerPage, budget.maxBlocksPerPage),
    [content, budget]
  );
  const [activePage, setActivePage] = useState(1);
  const [pageInput, setPageInput] = useState('1');
  const [continuousScroll, setContinuousScroll] = useState(false);
  const [fitWidth, setFitWidth] = useState(false);
  const pageRefs = useRef<(HTMLElement | null)[]>([]);
  const padClass = MARGIN_PADDING_MAP[marginPreset];

  const effectivePages = useMemo(() => (continuousScroll ? [content || '*Chưa có nội dung.*'] : pages), [continuousScroll, content, pages]);

  const jumpToPage = (pageNum: number) => {
    const clamped = Math.max(1, Math.min(effectivePages.length, pageNum));
    setActivePage(clamped);
    setPageInput(String(clamped));
    pageRefs.current[clamped - 1]?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  };

  const commitPageInput = () => {
    const parsed = parseInt(pageInput, 10);
    if (!Number.isNaN(parsed)) {
      jumpToPage(parsed);
    } else {
      setPageInput(String(activePage));
    }
  };

  return (
    <div className="h-full flex-1 min-h-0 flex flex-col gap-2">
      <style>{`@media print { @page { size: ${dims.cssPageSize}; margin: 0; } }`}</style>

      {/* Smart Page Navigator Bar */}
      <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl bg-slate-900/90 border border-slate-800 px-3 py-1.5 text-xs shrink-0 print:hidden">
        <div className="flex items-center gap-2 text-slate-300 font-semibold">
          <span className="px-2 py-0.5 rounded bg-emerald-500/20 text-emerald-300 border border-emerald-500/30 font-bold">
            {paperSize} • {orientation === 'landscape' ? 'Khổ Ngang' : 'Khổ Dọc'} ({dims.widthMm}×{dims.heightMm}mm)
          </span>
          <span className="text-slate-400">{pages.length} trang</span>
        </div>
        <div className="flex items-center gap-1.5">
          <button
            type="button"
            onClick={() => setFitWidth((v) => !v)}
            className={`px-2 py-0.5 rounded font-bold border transition ${
              fitWidth
                ? 'bg-emerald-600/25 border-emerald-400 text-emerald-200'
                : 'bg-slate-800 border-slate-700 text-slate-300 hover:text-white'
            }`}
            title="Mở rộng trang giấy tràn hết chiều ngang khung nhìn"
          >
            {fitWidth ? 'Tràn khung' : 'Khổ chuẩn'}
          </button>
          <button
            type="button"
            onClick={() => setContinuousScroll((v) => !v)}
            className={`px-2 py-0.5 rounded font-bold border transition ${
              continuousScroll
                ? 'bg-sky-600/25 border-sky-400 text-sky-200'
                : 'bg-slate-800 border-slate-700 text-slate-300 hover:text-white'
            }`}
            title="Chuyển giữa Cuộn liên tục (như NotebookLM) và Chia trang A4"
          >
            {continuousScroll ? 'Cuộn liên tục' : 'Chia trang'}
          </button>
          <button
            type="button"
            onClick={() => jumpToPage(activePage - 1)}
            disabled={activePage <= 1 || continuousScroll}
            className="p-1 rounded bg-slate-800 hover:bg-slate-700 disabled:opacity-40 text-slate-200"
          >
            <ChevronLeft size={14} />
          </button>
          <div className="inline-flex items-center gap-1 font-mono text-slate-200 px-1">
            <input
              type="number"
              min={1}
              max={effectivePages.length}
              value={continuousScroll ? '1' : pageInput}
              disabled={continuousScroll}
              onChange={(e) => setPageInput(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Enter') commitPageInput();
              }}
              onBlur={commitPageInput}
              className="w-12 rounded bg-slate-950 border border-slate-700 px-1.5 py-0.5 text-center text-xs text-cyan-300 focus:border-cyan-400 focus:outline-none disabled:opacity-50"
              title="Nhập số trang và nhấn Enter để nhảy tới"
            />
            <span className="text-slate-400">/ {effectivePages.length}</span>
          </div>
          <button
            type="button"
            onClick={() => jumpToPage(activePage + 1)}
            disabled={activePage >= effectivePages.length || continuousScroll}
            className="p-1 rounded bg-slate-800 hover:bg-slate-700 disabled:opacity-40 text-slate-200"
          >
            <ChevronRight size={14} />
          </button>
        </div>
      </div>

      <div className="flex-1 min-h-0 rounded-2xl border border-slate-700 bg-slate-300/90 p-2 sm:p-4 overflow-auto space-y-5 print:max-h-none print:overflow-visible print:bg-white print:border-0 print:p-0 print:space-y-0">
        {effectivePages.map((pageContent, idx) => (
          <article
            key={idx}
            ref={(el) => {
              pageRefs.current[idx] = el;
            }}
            style={{
              width: fitWidth ? '100%' : `${dims.widthPx}px`,
              maxWidth: '100%',
              minHeight: `${dims.heightPx}px`,
              transform: `scale(${zoomPct / 100})`,
              transformOrigin: 'top center',
              fontFamily,
              fontSize: `${fontSizePx}px`,
              lineHeight,
            }}
            className={`mx-auto flex flex-col justify-between rounded-lg bg-white ${padClass} text-slate-900 shadow-2xl border border-slate-200 print:shadow-none print:border-0 print:min-h-0 print:break-after-page`}
          >
            <div>
              {pageHeader && (
                <div className="flex items-center justify-between text-[11px] font-semibold text-slate-400 pb-2 mb-4 border-b border-slate-200">
                  <span className="truncate max-w-[70%]">{pageHeader}</span>
                  <span>Aegis Office Studio • {paperSize}</span>
                </div>
              )}

              <div className={twoColumnExam ? 'columns-1 md:columns-2 gap-6 [column-rule:1px_solid_#e2e8f0]' : ''}>
                <MathRenderer
                  content={pageContent}
                  className="space-y-2.5 [&_table]:w-full [&_table]:border-collapse [&_th]:border [&_th]:border-slate-300 [&_th]:bg-slate-100 [&_th]:px-2.5 [&_th]:py-1.5 [&_td]:border [&_td]:border-slate-300 [&_td]:px-2.5 [&_td]:py-1.5 [&_img]:max-w-full [&_img]:rounded-lg [&_img]:my-2 [&_mark]:bg-amber-200 [&_mark]:px-1 [&_mark]:rounded"
                />
              </div>
            </div>

            <footer className="flex items-center justify-between text-[11px] font-semibold text-slate-400 pt-3 mt-6 border-t border-slate-200">
              <span>
                Chuẩn {paperSize} ({orientation === 'landscape' ? 'Ngang' : 'Dọc'}) • KaTeX Vector Math
              </span>
              <span className="font-bold text-slate-500">
                Trang {idx + 1} / {effectivePages.length}
              </span>
            </footer>
          </article>
        ))}
      </div>
    </div>
  );
};
