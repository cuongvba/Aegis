export type PaperSizeCode = 'A4' | 'A3' | 'A5' | 'LETTER' | 'LEGAL' | 'B5';
export type PageOrientation = 'portrait' | 'landscape';
export type MarginPreset = 'narrow' | 'normal' | 'wide';

export interface PaperSpec {
  code: PaperSizeCode;
  label: string;
  widthMm: number;
  heightMm: number;
  widthPx: number;
  heightPx: number;
}

export const PAPER_SPECS: Record<PaperSizeCode, PaperSpec> = {
  A4: { code: 'A4', label: 'A4 (210×297mm)', widthMm: 210, heightMm: 297, widthPx: 794, heightPx: 1123 },
  A3: { code: 'A3', label: 'A3 (297×420mm)', widthMm: 297, heightMm: 420, widthPx: 1123, heightPx: 1587 },
  A5: { code: 'A5', label: 'A5 (148×210mm)', widthMm: 148, heightMm: 210, widthPx: 559, heightPx: 794 },
  LETTER: { code: 'LETTER', label: 'Letter (8.5×11")', widthMm: 216, heightMm: 279, widthPx: 816, heightPx: 1056 },
  LEGAL: { code: 'LEGAL', label: 'Legal (8.5×14")', widthMm: 216, heightMm: 356, widthPx: 816, heightPx: 1344 },
  B5: { code: 'B5', label: 'B5 (176×250mm)', widthMm: 176, heightMm: 250, widthPx: 665, heightPx: 945 },
};

export function getPageDimensions(paperSize: PaperSizeCode, orientation: PageOrientation) {
  const spec = PAPER_SPECS[paperSize] || PAPER_SPECS.A4;
  const isLandscape = orientation === 'landscape';
  return {
    widthPx: isLandscape ? spec.heightPx : spec.widthPx,
    heightPx: isLandscape ? spec.widthPx : spec.heightPx,
    widthMm: isLandscape ? spec.heightMm : spec.widthMm,
    heightMm: isLandscape ? spec.widthMm : spec.heightMm,
    cssPageSize: `${spec.code === 'LETTER' || spec.code === 'LEGAL' ? spec.code.toLowerCase() : spec.code} ${orientation}`,
  };
}

export function getAdaptivePaginationBudget(
  paperSize: PaperSizeCode,
  orientation: PageOrientation,
  fontSizePx: number,
  lineHeight: number,
  twoColumnExam: boolean
) {
  const dims = getPageDimensions(paperSize, orientation);
  const a4Area = 794 * 1123;
  const areaRatio = (dims.widthPx * dims.heightPx) / a4Area;
  const fontRatio = (15 / Math.max(11, fontSizePx)) * (1.55 / Math.max(1.1, lineHeight));
  const colBoost = twoColumnExam ? 1.15 : 1.0;

  const maxCharsPerPage = Math.max(1100, Math.round(2650 * areaRatio * fontRatio * colBoost));
  const maxBlocksPerPage = Math.max(10, Math.round(26 * areaRatio * (orientation === 'landscape' ? 0.85 : 1.0)));
  return { maxCharsPerPage, maxBlocksPerPage };
}
