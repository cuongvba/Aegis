import katex from 'katex';
import { convertWmfDataUriToSvg, cleanSvgDataUri } from '@/shared/lib/quiz/wmfDecoder';
import { parseAndTokenizeTables } from '@/shared/lib/quiz/markdownTableParser';

/**
 * Tính toán độ cao động và căn chỉnh trục dọc cho công thức toán học SVG/WMF:
 */
export function getFormulaMetrics(src: string, customBaseUnit?: number): { heightEm: number; isComplex: boolean; vAlign: string } {
  let lineFactor = 1.0;
  let heightEm = 1.45;
  let vAlign = '-0.30em';

  try {
    if (src.startsWith('data:image/svg+xml;base64,')) {
      const base64Str = src.slice('data:image/svg+xml;base64,'.length);
      const head = atob(base64Str.slice(0, 1200));
      const lfMatch = head.match(/data-line-factor=["']([\d.]+)["']/i);
      if (lfMatch) {
        lineFactor = parseFloat(lfMatch[1]);
      } else {
        const vbMatch = head.match(/viewBox=["'][\d.-]+\s+[\d.-]+\s+([\d.-]+)\s+([\d.-]+)["']/i);
        const fsMatches = [...head.matchAll(/font-size:([\d.]+)/gi)].map((m) => parseFloat(m[1]));
        if (vbMatch && fsMatches.length > 0) {
          fsMatches.sort((a, b) => a - b);
          const medianFs = fsMatches[Math.floor(fsMatches.length / 2)];
          const h = parseFloat(vbMatch[2]);
          if (medianFs > 0) {
            lineFactor = Math.max(0.8, Math.min(10.0, h / medianFs));
          }
        }
      }
    }
  } catch {}

  const baseUnit = customBaseUnit && customBaseUnit > 0 ? customBaseUnit : 1.45;
  heightEm = Math.max(1.2, lineFactor * baseUnit);
  vAlign = `-${((heightEm - 1.0) * 0.48 + 0.12).toFixed(2)}em`;

  return { heightEm, isComplex: lineFactor > 1.8, vAlign };
}

/**
 * Chuẩn hóa SVG vector của KaTeX:
 * Mặc định KaTeX sinh ra SVG width="400em" với viewBox="0 0 400000 522".
 * Hàm này tối ưu hóa viewBox và width về 4em / 4000 units (tỷ lệ vàng 7.6:1).
 */
export function normalizeVectorSvg(html: string): string {
  if (!html.includes('xMaxYMin slice')) return html;
  return html.replace(
    /<svg[^>]*preserveAspectRatio="xMaxYMin slice"[^>]*>[\s\S]*?<\/svg>/g,
    '<svg xmlns="http://www.w3.org/2000/svg" width="4em" height="0.522em" viewBox="0 0 4000 522" preserveAspectRatio="xMaxYMin slice" class="aegis-vector-arrow" style="width: 4em !important; height: inherit !important; position: absolute !important; top: 0 !important; right: 0 !important; left: auto !important; fill: currentColor !important; stroke: currentColor !important; stroke-width: 0.5px !important; display: block !important;"><path d="M0 241v40h3891c-47.3 35.3-84 78-110 128 -16.7 32-27.7 63.7-33 95 0 1.3-.2 2.7-.5 4-.3 1.3-.5 2.3-.5 3 0 7.3 6.7 11 20 11 8 0 13.2-.8 15.5-2.5 2.3-1.7 4.2-5.5 5.5-11.5 2-13.3 5.7-27 11-41 14.7-44.7 39-84.5 73-119.5s73.7-60.2 119-75.5c6-2 9-5.7 9-11s-3-9-9-11c-45.3-15.3-85 -40.5-119-75.5s-58.3-74.8-73-119.5c-4.7-14-8.3-27.3-11-40-1.3-6.7-3.2-10.8-5.5 -12.5-2.3-1.7-7.5-2.5-15.5-2.5-14 0-21 3.7-21 11 0 2 2 10.3 6 25 20.7 83.3 67 151.7 139 205zm0 0v40h3900v-40z" style="fill: currentColor !important; stroke: none !important;"/></svg>'
  );
}

/**
 * [Aegis Global KaTeX Macro Registry — OCP Extended Physics, Quantum, Algebra & Calculus]
 * Bổ sung các macro LaTeX chuẩn học thuật mà KaTeX mặc định chưa định nghĩa sẵn:
 * - Hằng số vật lý lượng tử: \lambdabar, \planck
 * - Ký hiệu Dirac & Toán tử lượng tử: \ket, \bra, \braket, \mel, \expval, \comm, \acomm
 * - Giải tích & Đại số tuyến tính: \dd, \dv, \pdv, \grad, \curl, \laplacian, \Tr, \tr, \diag, \rank, \sgn, \R, \C, \N, \Z, \Q, \H
 */
export const AEGIS_KATEX_MACROS: Record<string, string> = {
  '\\lambdabar': '\\bar{\\lambda}',
  '\\planck': '\\hbar',
  '\\lie': '\\mathcal{L}',
  '\\LambdaCDM': '\\Lambda\\text{CDM}',
  '\\ket': '\\left|#1\\right\\rangle',
  '\\bra': '\\left\\langle#1\\right|',
  '\\braket': '\\left\\langle#1\\right\\rangle',
  '\\mel': '\\left\\langle#1\\left|#2\\right|#3\\right\\rangle',
  '\\expval': '\\left\\langle#1\\right\\rangle',
  '\\comm': '\\left[#1,#2\\right]',
  '\\acomm': '\\left\\{#1,#2\\right\\}',
  '\\dd': '\\mathrm{d}',
  '\\dv': '\\frac{\\mathrm{d}#1}{\\mathrm{d}#2}',
  '\\pdv': '\\frac{\\partial #1}{\\partial #2}',
  '\\grad': '\\boldsymbol{\\nabla}',
  '\\curl': '\\boldsymbol{\\nabla}\\times',
  '\\laplacian': '\\nabla^2',
  '\\Tr': '\\operatorname{Tr}',
  '\\tr': '\\operatorname{tr}',
  '\\diag': '\\operatorname{diag}',
  '\\rank': '\\operatorname{rank}',
  '\\sgn': '\\operatorname{sgn}',
  '\\Order': '\\mathcal{O}',
  '\\R': '\\mathbb{R}',
  '\\C': '\\mathbb{C}',
  '\\N': '\\mathbb{N}',
  '\\Z': '\\mathbb{Z}',
  '\\Q': '\\mathbb{Q}',
  '\\H': '\\mathbb{H}',
};

/**
 * Chuẩn hóa ký hiệu toán học LaTeX (vector, góc, mũ ^*, ^\dagger, Unicode -> LaTeX) trước khi đưa vào KaTeX.
 * Lưu ý: Chỉ chuyển \hat{ABC} (2-3 chữ hoa góc hình học) sang \widehat{ABC};
 * giữ nguyên \hat{U}, \hat{H}, \hat{p} (1 ký tự) cho toán tử lượng tử!
 */
export function normalizeLatexEquation(equation: string): string {
  return equation
    .trim()
    .replace(/ℏ/g, '\\hbar ')
    .replace(/ƛ/g, '\\lambdabar ')
    .replace(/†/g, '\\dagger ')
    .replace(/∂/g, '\\partial ')
    .replace(/∇/g, '\\nabla ')
    .replace(/×/g, '\\times ')
    .replace(/÷/g, '\\div ')
    .replace(/±/g, '\\pm ')
    .replace(/∓/g, '\\mp ')
    .replace(/⊗/g, '\\otimes ')
    .replace(/⊕/g, '\\oplus ')
    .replace(/∞/g, '\\infty ')
    .replace(/≈/g, '\\approx ')
    .replace(/≠/g, '\\neq ')
    .replace(/≤/g, '\\le ')
    .replace(/≥/g, '\\ge ')
    .replace(/≡/g, '\\equiv ')
    .replace(/≅/g, '\\cong ')
    .replace(/∝/g, '\\propto ')
    .replace(/∈/g, '\\in ')
    .replace(/∉/g, '\\notin ')
    .replace(/⊂/g, '\\subset ')
    .replace(/⊆/g, '\\subseteq ')
    .replace(/∪/g, '\\cup ')
    .replace(/∩/g, '\\cap ')
    .replace(/∅/g, '\\emptyset ')
    .replace(/∀/g, '\\forall ')
    .replace(/∃/g, '\\exists ')
    .replace(/→/g, '\\to ')
    .replace(/⇒/g, '\\Rightarrow ')
    .replace(/⇔/g, '\\Leftrightarrow ')
    .replace(/⟨/g, '\\langle ')
    .replace(/⟩/g, '\\rangle ')
    .replace(/°/g, '^{\\circ}')
    .replace(/\\vec\{([^{}]+)\}/g, '\\overrightarrow{$1}')
    .replace(/\\vec\s+([a-zA-Z0-9]+)/g, '\\overrightarrow{$1}')
    .replace(/\\hat\{([A-Z]{2,3})\}/g, '\\widehat{$1}')
    .replace(/\\hat\s+([A-Z]{2,3})\b/g, '\\widehat{$1}')
    .replace(/\\angle\s*\{?([A-Z]{2,3})\}?/g, '\\widehat{$1}')
    .replace(/∠\s*([A-Z]{2,3})/g, '\\widehat{$1}')
    .replace(/\^\s*\*/g, '^{*}')
    .replace(/\^\s*\\dagger\b/g, '^{\\dagger}')
    // Tự động khôi phục ngoặc khoảng [a; b] sau \in khi bị mất ngoặc (VD: \in 137{,}0082,\; 137{,}2283 -> \in [137{,}0082;\; 137{,}2283])
    .replace(/\\in\s+(?!\[|\(|\\\{|\\left)([0-9.+\-\\a-zA-Z_{},]+?),\s*(?:\\;|\\,|\s)+\s*([0-9.+\-\\a-zA-Z_{},]+(?:\s*\\text\{[^{}]*\})?)/g, '\\in [$1;\\; $2]')
    .replace(/[\u20D7⃗]/g, '');
}

/**
 * Tự động nhận diện và bọc $...$ cho các biểu thức LaTeX trần (không có $...$)
 * như trong tài liệu khoa học (VD: (\mathcal{K}^4_{\text{spiral}}), B_{\text{QCD}} = \frac{9}{64}(1+\delta_{4\text{D}})^2, Sp(5) \to SU(5)).
 * Bảo vệ tuyệt đối các công thức đã có $...$, $$...$$, \(...\), \[...\], URL và token nội bộ.
 */
/**
 * Chuẩn hóa file .md xuất từ Google Docs / Pandoc / Typora bị escape ký tự toán học:
 * VD: \$r\_{\min} \= l\_P\$ hoặc \\tilde{G}\_{\text{NL}} -> $r_{\min} = l_P$, \tilde{G}_{\text{NL}}
 * Bảo vệ giá tiền tệ (VD: \$100) và code blocks.
 */
export function unescapeMarkdownMath(input: string): string {
  if (!input || !input.includes('\\')) return input;

  const cleanMathBody = (body: string): string =>
    body
      .replace(/\\\\([a-zA-Z]+)/g, '\\$1')
      .replace(/\\_/g, '_')
      .replace(/\\=/g, '=')
      .replace(/\\\+/g, '+')
      .replace(/\\-/g, '-')
      .replace(/\\\*/g, '*')
      .replace(/\\</g, '<')
      .replace(/\\>/g, '>')
      .replace(/\\\[/g, '[')
      .replace(/\\\]/g, ']')
      .replace(/\s*\n\s*/g, ' ');

  let out = input;

  // 1. Khối \$\$...\$\$
  out = out.replace(/\\\$\\\$([\s\S]+?)\\\$\\\$/g, (_m, inner: string) => `$$${cleanMathBody(inner)}$$`);

  // 2. Inline \$...\$ (cho phép nối qua xuống dòng đơn trong cùng paragraph; bỏ qua giá tiền tệ như \$100)
  out = out.replace(/\\\$([^$]+?)\\\$/g, (full, inner: string) => {
    if (/\n\s*\n/.test(inner)) return full;
    const trimmed = inner.trim();
    if (/^\d[\d.,]*$/.test(trimmed)) return full;
    if (/[\\_=^*/<>+\-]|\\[a-zA-Z]+/.test(trimmed)) {
      return `$${cleanMathBody(trimmed)}$`;
    }
    return full;
  });

  // 3. Ký hiệu LaTeX trần & dấu câu bị escape ngoài cặp $...$ (VD: \\mathbb{C}, C\_{\mu\nu}, w\_0 \= -0, 1\. Đặt vấn đề)
  out = out
    .replace(/\\\\([a-zA-Z]+)/g, '\\$1')
    .replace(/([A-Za-z0-9}])\\_([A-Za-z0-9{])/g, '$1_$2')
    .replace(/\\=/g, '=')
    .replace(/\\\+/g, '+')
    .replace(/(\d+)\\\./g, '$1.');

  return out;
}

export function autoWrapBareLatexInText(input: string): string {
  if (!input || (!input.includes('\\') && !/[_^{}]/.test(input))) return input;

  const protectedMap: Record<string, string> = {};
  let pIdx = 0;
  const protect = (s: string) => {
    const key = `\uE000P${pIdx++}\uE001`;
    protectedMap[key] = s;
    return key;
  };

  let text = input
    .replace(/\$\$[\s\S]+?\$\$/g, protect)
    .replace(/\\\[[\s\S]+?\\\]/g, protect)
    .replace(/(?<!\\)\$[^\$\n\r]+?\$/g, protect)
    .replace(/\\\([\s\S]+?\\\)/g, protect)
    .replace(/\\begin\{(aligned|align\*?|equation\*?|gather\*?|cases|pmatrix|bmatrix|vmatrix|split)\}[\s\S]+?\\end\{\1\}/g, (m) => protect(`$$${m}$$`))
    .replace(/__AEGIS_[A-Z0-9_]+__/g, protect)
    .replace(/https?:\/\/[^\s)]+/g, protect);

  const VN_DIACRITIC = /[àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ]/i;

  const consumeBalanced = (src: string, idx: number, openCh: string, closeCh: string): number => {
    if (src[idx] !== openCh) return idx;
    let depth = 0;
    let i = idx;
    while (i < src.length) {
      if (src[i] === '\n' && src[i + 1] === '\n') return idx;
      if (src[i] === '\\' && i + 1 < src.length) {
        i += 2;
        continue;
      }
      if (src[i] === openCh) depth++;
      else if (src[i] === closeCh) {
        depth--;
        if (depth === 0) return i + 1;
      }
      i++;
    }
    return idx;
  };

  const isNextWordVietnamese = (src: string, idx: number): boolean => {
    let i = idx;
    while (i < src.length && (src[i] === ' ' || src[i] === '\t' || src[i] === '\n' || src[i] === '\r')) i++;
    const wordMatch = src.slice(i).match(/^[^\s.,;:!?()[\]{}]+/);
    if (!wordMatch) return false;
    return VN_DIACRITIC.test(wordMatch[0]);
  };

  // Xử lý theo từng Paragraph (tách bởi dòng trống \n\s*\n) để công thức nhiều dòng không bị ngắt mạch
  const paragraphs = text.split(/\n\s*\n/);
  const processedParagraphs = paragraphs.map((para) => {
    const pTrim = para.trim();
    if (!pTrim || pTrim.includes('\uE000')) {
      // Nếu paragraph có chứa placeholder nhưng vẫn có text trần, vẫn quét tiếp bên dưới
    }

    // 0. Nếu cả paragraph là một phương trình độc lập (kể cả nhiều dòng)
    const outsideAllText = pTrim.replace(/\\text\{[^{}]*\}/g, '').replace(/\uE000P\d+\uE001/g, '');
    if (
      pTrim &&
      !pTrim.includes('\uE000') &&
      !VN_DIACRITIC.test(outsideAllText) &&
      (/\\[a-zA-Z]+|[A-Za-z0-9]_(?:\{[^{}]+\}|[A-Za-z0-9])|[A-Za-z0-9]\^(?:\{[^{}]+\}|[A-Za-z0-9*\\])/.test(pTrim)) &&
      /(?:=|\\approx|\\cong|\\to|\\rightarrow|\\le|\\ge|\\in|\\neq|\\sim)/.test(pTrim) &&
      ((outsideAllText.replace(/\\[a-zA-Z]+/g, '').match(/\b[a-zA-Z]{4,}\b/g) || []).length <= 3)
    ) {
      return protect(`$$${pTrim.replace(/\n+/g, ' ')}$$`);
    }

    // 1. Scanner cân bằng ngoặc chạy TRƯỚC trên toàn paragraph (cho phép nối qua \n đơn, không cắt ngang \exp(...))
    const out: string[] = [];
    let i = 0;
    while (i < para.length) {
      if (para[i] === '\uE000') {
        const endP = para.indexOf('\uE001', i);
        if (endP !== -1) {
          out.push(para.slice(i, endP + 1));
          i = endP + 1;
          continue;
        }
      }

      const slice = para.slice(i);
      const startMatch = slice.match(
        /^(?:\\[a-zA-Z]+(?:\{[^{}]*\})*|(?:[A-Za-z0-9]+(?:\([A-Za-z0-9_,]+\))?(?:_\{(?:[^{}]|\{[^{}]*\})*\}|_[A-Za-z0-9]|\^\{(?:[^{}]|\{[^{}]*\})*\}|\^[A-Za-z0-9*\\]+)+)|(?:[A-Za-z](?=\\(?:,|;|[a-zA-Z]+))))/
      );

      if (!startMatch || /^\\[nrt]$/.test(startMatch[0])) {
        out.push(para[i]);
        i++;
        continue;
      }

      // Tránh bắt nhầm ký tự chữ cái giữa 1 từ tiếng Việt (VD: chữ cuối của 1 từ)
      if (i > 0 && /[A-Za-z0-9\u00C0-\u1EF9]/.test(para[i - 1]) && /^[A-Za-z]/.test(startMatch[0])) {
        out.push(para[i]);
        i++;
        continue;
      }

      const startPos = i;
      i += startMatch[0].length;

      while (i < para.length) {
        if (para[i] === '\uE000') break;

        if (para[i] === '{') {
          const nextI = consumeBalanced(para, i, '{', '}');
          if (nextI === i) break;
          i = nextI;
          continue;
        }
        if (para[i] === '(') {
          const nextI = consumeBalanced(para, i, '(', ')');
          if (nextI === i) break;
          const inner = para.slice(i + 1, nextI - 1);
          if (VN_DIACRITIC.test(inner.replace(/\\text\{[^{}]*\}/g, ''))) break;
          i = nextI;
          continue;
        }
        if (para[i] === '[') {
          const nextI = consumeBalanced(para, i, '[', ']');
          if (nextI === i) break;
          i = nextI;
          continue;
        }
        if (para[i] === '^' || para[i] === '_') {
          i++;
          if (para[i] === '{') {
            i = consumeBalanced(para, i, '{', '}');
          } else {
            const supSub = para.slice(i).match(/^(?:\\[a-zA-Z]+|[A-Za-z0-9*])/);
            if (supSub) i += supSub[0].length;
          }
          continue;
        }
        if (para[i] === '\\') {
          const cmd = para.slice(i).match(/^\\(?:[a-zA-Z]+|[,;!| ])/);
          if (!cmd) break;
          i += cmd[0].length;
          continue;
        }

        if (para[i] === ' ' || para[i] === '\t' || para[i] === '\n' || para[i] === '\r') {
          if (isNextWordVietnamese(para, i)) break;
          const afterSpace = para.slice(i).match(/^[ \t\r\n]+(?:[=+\-*/<>|]|\\[a-zA-Z]+|[0-9]+(?:\{,\}[0-9]+)?(?:\s*\\times|\s*\^)?|[A-Za-z0-9]+[_^]|[A-Za-z]\b(?![A-Za-z]))/);
          if (!afterSpace) break;
          i += afterSpace[0].length;
          continue;
        }

        if (/^[=+\-*/<>|0-9]/.test(para[i])) {
          i++;
          continue;
        }
        if (para[i] === ',' && /^[0-9]/.test(para[i + 1] || '')) {
          i++;
          continue;
        }

        if (/^[A-Za-z]/.test(para[i])) {
          const wordAhead = para.slice(i).match(/^[A-Za-z0-9]+[^\s.,;:!?()[\]{}]*/);
          if (wordAhead && VN_DIACRITIC.test(wordAhead[0])) break;
          const asciiWord = para.slice(i).match(/^[A-Za-z][A-Za-z0-9]*/);
          if (asciiWord && asciiWord[0].length <= 3 && !isNextWordVietnamese(para, i)) {
            i += asciiWord[0].length;
            continue;
          }
          break;
        }

        break;
      }

      const expr = para.slice(startPos, i).trim().replace(/\n+/g, ' ');
      if (expr) {
        out.push(protect(`$${expr}$`));
      }
    }

    // 2. Sau khi scanner chạy xong, mới bọc các cụm (...) đứng độc lập (trước dấu ( là khoảng trắng hoặc đầu dòng)
    let paraOut = out.join('');
    paraOut = paraOut.replace(/(^|\s)\(((?:[^()]|\([^()]*\)){2,260})\)/g, (full, prefix: string, inner: string) => {
      if (inner.includes('\uE000')) return full;
      const hasLatexCmd = /\\[a-zA-Z]+/.test(inner);
      const hasSubSup = /[A-Za-z0-9]_(?:\{[^{}]+\}|[A-Za-z0-9])|[A-Za-z0-9]\^(?:\{[^{}]+\}|[A-Za-z0-9*\\])/.test(inner);
      if (!hasLatexCmd && !hasSubSup) return full;
      const outsideText = inner.replace(/\\text\{[^{}]*\}/g, '');
      if (VN_DIACRITIC.test(outsideText)) return full;
      return `${prefix}(${protect(`$${inner.trim().replace(/\n+/g, ' ')}$`)})`;
    });

    return paraOut;
  });

  let result = processedParagraphs.join('\n\n');
  for (const [key, val] of Object.entries(protectedMap)) {
    result = result.split(key).join(val);
  }
  return result;
}

/**
 * Biên dịch nội dung câu hỏi/phương án/lời giải chứa LaTeX ($...$, $$...$$),
 * Bảng biểu Markdown, Hình ảnh, Audio/Video và Code thành HTML an toàn.
 */
export function compileMathAndMarkdownHtml(sanitizedContent: string, effectiveBaseUnit: number = 1.45): string | null {
  if (!sanitizedContent) return '';

  const trimmed = sanitizedContent.trim().replace(/[\.\s\t]+$/, '');
  if (
    ((trimmed.startsWith('data:image/') || trimmed.startsWith('data:image/x-wmf') || trimmed.startsWith('data:image/wmf')) &&
      !/\s/.test(trimmed)) ||
    (trimmed.startsWith('http') &&
      !/\s/.test(trimmed) &&
      (trimmed.endsWith('.png') || trimmed.endsWith('.jpg') || trimmed.endsWith('.webp') || trimmed.endsWith('.svg')))
  ) {
    return null;
  }

  if (
    trimmed.startsWith('data:audio/') ||
    (trimmed.startsWith('http') && (trimmed.endsWith('.mp3') || trimmed.endsWith('.wav') || trimmed.endsWith('.ogg') || trimmed.endsWith('.m4a')))
  ) {
    return `<div class="my-2 p-2 bg-slate-900/80 border border-slate-800 rounded-xl flex items-center gap-2"><audio controls class="w-full h-8"><source src="${trimmed}" /></audio></div>`;
  }

  const mediaTokens: Record<string, string> = {};
  let tokenCounter = 0;

  const buildVideoHtml = (src: string) => {
    const ytMatch = src.match(/(?:youtube\.com\/(?:watch\?v=|embed\/|shorts\/)|youtu\.be\/)([A-Za-z0-9_-]{6,})/i);
    if (ytMatch) {
      return `<div class="my-3 rounded-2xl overflow-hidden border border-slate-700/80 bg-slate-950 shadow-lg max-w-xl mx-auto aspect-video"><iframe src="https://www.youtube.com/embed/${ytMatch[1]}" title="Video bài học" class="w-full h-full" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe></div>`;
    }
    return `<div class="my-3 p-2.5 bg-slate-900/90 border border-slate-800 rounded-2xl flex flex-col gap-1.5 max-w-xl mx-auto"><span class="text-[11px] font-bold text-amber-400">🎬 Video trực quan:</span><video controls preload="metadata" class="w-full max-h-80 rounded-xl bg-black"><source src="${src}" /></video></div>`;
  };

  let processed = sanitizedContent.replace(/\[Audio(?:\s+Listening)?\]\(((?:data:audio\/|http)[^)]+)\)/gi, (_match, src) => {
    const token = `__AEGIS_AUDIO_TOKEN_${tokenCounter++}__`;
    mediaTokens[token] = `<div class="my-2 p-2.5 bg-slate-900/90 border border-slate-800 rounded-xl flex flex-col gap-1"><span class="text-[11px] font-bold text-sky-400">🎧 Bài nghe Audio:</span><audio controls class="w-full h-8"><source src="${src}" /></audio></div>`;
    return token;
  });

  processed = processed.replace(/\[Video(?:\s+[^\]]*)?\]\(((?:data:video\/|http)[^)]+)\)/gi, (_match, src) => {
    const token = `__AEGIS_VIDEO_TOKEN_${tokenCounter++}__`;
    mediaTokens[token] = buildVideoHtml(src);
    return token;
  });

  processed = processed.replace(/!\[([^\]]*)\]\((data:image\/[^;]+;base64,[^)]+|https?:\/\/[^)\s]+)\)/g, (_match, alt, src) => {
    const safeSrc = src.startsWith('data:image/x-wmf') || src.startsWith('data:image/wmf') ? convertWmfDataUriToSvg(src) : src;
    const token = `__AEGIS_IMG_TOKEN_${tokenCounter++}__`;
    mediaTokens[token] = `<div class="my-3 flex flex-col items-center"><div class="inline-block p-2 rounded-2xl bg-white border border-slate-200 shadow-sm max-w-full"><img src="${safeSrc}" alt="${alt || 'Hình minh họa'}" style="width: auto; height: auto;" class="max-h-[720px] max-w-full rounded-xl object-contain bg-white block mx-auto" /></div><span class="text-[11px] text-slate-400 mt-1.5 italic">${alt || 'Hình minh họa'}</span></div>`;
    return token;
  });

  processed = processed.replace(/(?<!(?:src=["']|\())(data:image\/[a-zA-Z0-9.+_-]+;base64,[A-Za-z0-9+/=]+)(?!\))/g, (_match, src) => {
    const safeSrc =
      src.startsWith('data:image/x-wmf') || src.startsWith('data:image/wmf')
        ? convertWmfDataUriToSvg(src)
        : src.startsWith('data:image/svg+xml')
        ? cleanSvgDataUri(src)
        : src;
    const token = `__AEGIS_IMG_TOKEN_${tokenCounter++}__`;
    if (/^data:image\/(png|jpe?g|gif|webp|bmp);/i.test(safeSrc)) {
      mediaTokens[token] = `<img src="${safeSrc}" alt="Hình minh họa" style="width: auto; height: auto; max-width: 100%; object-fit: contain;" class="inline-block my-2 rounded-lg bg-white align-middle" />`;
      return token;
    }
    const metrics = getFormulaMetrics(safeSrc, effectiveBaseUnit);
    mediaTokens[token] = `<img src="${safeSrc}" alt="Công thức" style="height: ${metrics.heightEm.toFixed(2)}em; max-height: var(--math-max-height, 14em); width: auto; max-width: 100%; vertical-align: ${metrics.vAlign}; object-fit: contain;" class="inline-block rounded px-2 py-0.5 mx-1 align-middle border border-slate-300 bg-white shadow-sm hover:scale-105 transition-transform cursor-zoom-in" />`;
    return token;
  });

  // Bảo vệ code blocks & inline code trước khi quét LaTeX để không hiểu nhầm $HOME/$PATH
  processed = processed.replace(/```(?:[a-zA-Z0-9_+-]*\n)?([\s\S]+?)```/g, (_match, code) => {
    const token = `__AEGIS_CODE_BLOCK_${tokenCounter++}__`;
    const escapedCode = code.replace(/</g, '&lt;').replace(/>/g, '&gt;');
    mediaTokens[token] = `<pre class="my-2.5 p-3 rounded-xl bg-slate-950 border border-slate-800 text-amber-300 font-mono text-xs overflow-x-auto leading-relaxed whitespace-pre-wrap select-text"><code>${escapedCode}</code></pre>`;
    return token;
  });

  processed = processed.replace(/`([^`\n]+)`/g, (_match, code) => {
    const token = `__AEGIS_CODE_TOKEN_${tokenCounter++}__`;
    const escapedCode = code.replace(/</g, '&lt;').replace(/>/g, '&gt;');
    mediaTokens[token] = `<code class="font-mono bg-slate-800 text-amber-300 px-1.5 py-0.5 rounded text-[0.9em] border border-slate-700/60">${escapedCode}</code>`;
    return token;
  });

  processed = processed.replace(/(?<!\$)\\ce\{([^\}]+)\}(?!\$)/g, '$\\ce{$1}$');

  // Bước 1: Giải escape file .md xuất từ Google Docs / Pandoc (\$...\$ , \\mathbb, \_, \=)
  processed = unescapeMarkdownMath(processed);

  // Bước 2: Auto-detect bare LaTeX expressions WITHOUT $...$ delimiters (e.g. Kinh Việt.md: \mathcal{K}^4_{\text{spiral}}, B_{\text{QCD}} = \frac{9}{64}...)
  processed = autoWrapBareLatexInText(processed);

  const renderBlockMath = (_match: string, equation: string) => {
    try {
      const normalized = normalizeLatexEquation(equation);
      const rendered = katex.renderToString(normalized, {
        displayMode: true,
        throwOnError: false,
        strict: false,
        macros: AEGIS_KATEX_MACROS,
      });
      const isLong = normalized.length > 140;
      const token = `__AEGIS_KATEX_BLOCK_${tokenCounter++}__`;
      mediaTokens[token] = `<span class="block-math aegis-math-wrap block w-full my-2.5 text-[1.04em] py-1 tracking-wide ${
        isLong ? 'aegis-math-long [&_span.katex-html]:whitespace-normal [&_span.katex-html]:inline-flex [&_span.katex-html]:flex-wrap [&_span.katex-html]:justify-center [&_span.katex-html]:items-center [&_span.katex-html]:gap-y-1.5' : 'overflow-x-auto'
      }">${normalizeVectorSvg(rendered)}</span>`;
      return token;
    } catch {
      return `<span class="text-rose-400 font-mono text-xs">[Lỗi công thức: ${equation}]</span>`;
    }
  };

  const renderInlineMath = (_match: string, equation: string) => {
    try {
      const normalized = normalizeLatexEquation(equation);
      const rendered = katex.renderToString(normalized, {
        displayMode: false,
        throwOnError: false,
        strict: false,
        macros: AEGIS_KATEX_MACROS,
      });
      const token = `__AEGIS_KATEX_INLINE_${tokenCounter++}__`;
      mediaTokens[token] = `<span class="inline-math align-baseline font-medium mx-0.5 [&_.katex]:text-[1.04em] [&_.katex]:align-baseline">${normalizeVectorSvg(rendered)}</span>`;
      return token;
    } catch {
      return `<span class="text-rose-400 font-mono text-xs">[Lỗi công thức: ${equation}]</span>`;
    }
  };

  processed = processed.replace(/\$\$([\s\S]+?)\$\$/g, renderBlockMath);
  processed = processed.replace(/\\\[([\s\S]+?)\\\]/g, renderBlockMath);
  processed = processed.replace(/(?<!\\)\$([^\$\n\r]+?)\$/g, renderInlineMath);
  processed = processed.replace(/\\\(([\s\S]+?)\\\)/g, renderInlineMath);

  processed = parseAndTokenizeTables(processed, mediaTokens);

  processed = processed.replace(/<u(?:\s+[^>]*)?>([\s\S]+?)<\/u>/gi, (_match, text) => {
    const token = `__AEGIS_U_TOKEN_${tokenCounter++}__`;
    mediaTokens[token] = `<u class="underline decoration-2 decoration-sky-400 underline-offset-4 font-bold text-sky-300">${text}</u>`;
    return token;
  });

  processed = processed.replace(/<mark(?:\s+[^>]*)?>([\s\S]+?)<\/mark>/gi, (_match, text) => {
    const token = `__AEGIS_MARK_TOKEN_${tokenCounter++}__`;
    mediaTokens[token] = `<mark class="bg-amber-400/20 text-amber-200 px-1 py-0.5 rounded font-semibold border-b border-amber-400/50">${text}</mark>`;
    return token;
  });

  processed = processed.replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/\u200B/g, '');
  // Bảo toàn cấu trúc format của file gốc: Tiêu đề Markdown (#..######), Trích dẫn (>), Danh sách (- / * / 1.), In đậm, In nghiêng
  processed = processed
    .replace(/^######\s+(.+)$/gm, '<h6 class="text-sm font-bold mt-2.5 mb-1 text-slate-700">$1</h6>')
    .replace(/^#####\s+(.+)$/gm, '<h5 class="text-base font-bold mt-3 mb-1">$1</h5>')
    .replace(/^####\s+(.+)$/gm, '<h4 class="text-base font-extrabold mt-3.5 mb-1.5">$1</h4>')
    .replace(/^###\s+(.+)$/gm, '<h3 class="text-lg font-extrabold mt-4 mb-1.5">$1</h3>')
    .replace(/^##\s+(.+)$/gm, '<h2 class="text-xl font-black mt-5 mb-2 border-b border-slate-200 pb-1">$1</h2>')
    .replace(/^#\s+(.+)$/gm, '<h1 class="text-2xl font-black mt-4 mb-2.5">$1</h1>')
    .replace(/^&gt;\s+(.+)$/gm, '<blockquote class="border-l-4 border-sky-500/60 pl-3 italic opacity-90 my-2">$1</blockquote>')
    .replace(/^[ \t]*(\d+)\.\s+(.+)$/gm, '<div class="flex items-start gap-2 pl-2 my-1"><span class="font-bold select-none min-w-[1.25rem]">$1.</span><span>$2</span></div>')
    .replace(/^[ \t]*[-*]\s+(.+)$/gm, '<div class="flex items-start gap-2 pl-2 my-1"><span class="select-none opacity-70">•</span><span>$1</span></div>');
  processed = processed.replace(/\*\*([^\*]+?)\*\*/g, '<strong>$1</strong>');
  processed = processed.replace(/(?<!\*)\*([^\*\n]+?)\*(?!\*)/g, '<em>$1</em>');
  processed = processed.replace(/\n/g, '<br/>');
  processed = processed.replace(/(?:<br\/>)+(?=(?:__AEGIS_TABLE_TOKEN_|__AEGIS_KATEX_BLOCK_))/g, '');
  processed = processed.replace(/(?<=(?:__AEGIS_TABLE_TOKEN_\d+__|__AEGIS_KATEX_BLOCK_\d+__))(?:<br\/>)+/g, '');

  let hasRemainingToken = true;
  let passCount = 0;
  while (hasRemainingToken && passCount < 4) {
    hasRemainingToken = false;
    for (const [token, html] of Object.entries(mediaTokens)) {
      if (processed.includes(token)) {
        processed = processed.split(token).join(html);
        hasRemainingToken = true;
      }
    }
    passCount++;
  }

  return processed;
}
