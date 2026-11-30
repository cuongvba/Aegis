import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Code2, FileSpreadsheet, Database } from 'lucide-react';
import { smartFormApi } from '@/components/smartform/smartFormApi';

export const SmartFormV2BridgePanel: React.FC<{ onDataIngested?: () => void }> = ({ onDataIngested }) => {
  const { t } = useTranslation('smartform');
  const [legacyInput, setLegacyInput] = useState(
    'Kính gửi: [Tên đơn vị#INHOA]\nKhách hàng: [Họ và tên#INHOA] - CCCD: «SO_CCCD»\nSố tiền: [Số tiền#Bằng chữ]'
  );
  const [html5Ir, setHtml5Ir] = useState('');
  const [renderedHtml5, setRenderedHtml5] = useState('');
  const [csvText, setCsvText] = useState(
    'ChiTieu,DauNam,CuoiNam\nTai san ngan han,1200000000,1550000000\nTai san dai han,800000000,950000000'
  );
  const [bridgeMsg, setBridgeMsg] = useState('');

  const handleTranspile = async () => {
    const res = await smartFormApi.transpileHtml5(legacyInput);
    setHtml5Ir(res.html5Ir || '');
    const r2 = await smartFormApi.renderV2({
      html5Ir: res.html5Ir || '',
      outputFormat: 'HTML5',
      variables: {
        'Org.Name': 'Chi nhánh Sài Gòn',
        'Customer.FullName': 'Nguyễn Văn An',
        'Customer.CccdNumber': '079092001234',
        'Contract.Amount': '1250000000',
      },
    });
    setRenderedHtml5(r2.html || '');
  };

  const handleIngestCsv = async () => {
    const res = await smartFormApi.ingestCsvData({
      profileCode: 'FIN_INDICATORS_CSV',
      targetSubType: 'FINANCIAL_REPORT',
      orgTier: 'BR_L1',
      csvContent: csvText,
    });
    setBridgeMsg(`CSV Mapped: ${res.tableRowCount} rows, ${res.upsertedAssets} assets (Hash: ${res.headerSignatureHash?.slice(0, 10)})`);
    onDataIngested?.();
  };

  const handleExportXlsx = async () => {
    const blob = await smartFormApi.renderV2({
      html5Ir: '',
      outputFormat: 'XLSX',
      variables: {},
      sheetTitle: 'BaoCaoChiTieu',
      headers: ['STT', 'ChiTieu', 'DauNam', 'CuoiNam'],
      sumColumns: ['DauNam', 'CuoiNam'],
      tables: {
        FinancialIndicators: [
          { ChiTieu: 'Tài sản ngắn hạn', DauNam: '1200000000', CuoiNam: '1550000000' },
          { ChiTieu: 'Tài sản dài hạn', DauNam: '800000000', CuoiNam: '950000000' },
        ],
      },
    });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'BaoCaoChiTieu.xlsx';
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <section className="rounded-xl bg-slate-900/70 border border-slate-800 p-4 space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-2 text-sm font-semibold text-sky-300">
          <Code2 className="w-4 h-4" /> {t('v2Title')}
        </div>
        <button onClick={handleExportXlsx} className="px-3 py-1.5 rounded-lg bg-emerald-700 hover:bg-emerald-600 text-xs font-semibold flex items-center gap-1.5">
          <FileSpreadsheet className="w-3.5 h-3.5" /> {t('exportXlsxBtn')}
        </button>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
        <div className="space-y-2">
          <textarea value={legacyInput} onChange={e => setLegacyInput(e.target.value)} rows={3} className="w-full rounded-lg bg-slate-950 border border-slate-700 p-2 text-xs font-mono" />
          <button onClick={handleTranspile} className="px-3 py-1.5 rounded-lg bg-sky-600 hover:bg-sky-500 text-xs font-semibold">
            {t('transpileBtn')}
          </button>
          {html5Ir && <pre className="p-2 rounded bg-slate-950 border border-slate-800 text-[11px] text-amber-300 overflow-x-auto">{html5Ir}</pre>}
          {renderedHtml5 && <div className="p-2.5 rounded bg-white text-slate-900 text-xs whitespace-pre-line" dangerouslySetInnerHTML={{ __html: renderedHtml5 }} />}
        </div>

        <div className="space-y-2">
          <textarea value={csvText} onChange={e => setCsvText(e.target.value)} rows={3} className="w-full rounded-lg bg-slate-950 border border-slate-700 p-2 text-xs font-mono" />
          <button onClick={handleIngestCsv} className="px-3 py-1.5 rounded-lg bg-purple-600 hover:bg-purple-500 text-xs font-semibold flex items-center gap-1.5">
            <Database className="w-3.5 h-3.5" /> {t('ingestCsvBtn')}
          </button>
          {bridgeMsg && <div className="text-xs text-emerald-400 font-mono">{bridgeMsg}</div>}
        </div>
      </div>
    </section>
  );
};
