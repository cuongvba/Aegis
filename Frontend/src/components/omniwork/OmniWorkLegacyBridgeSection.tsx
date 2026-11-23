import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Cable, Download, FileSpreadsheet, Upload } from 'lucide-react';
import { omniworkApi, type LegacyConnectorDto } from './omniworkApi';

interface Props {
  connectors: LegacyConnectorDto[];
  includeItIsms: boolean;
  onRefresh: () => Promise<void>;
}

export const OmniWorkLegacyBridgeSection: React.FC<Props> = ({ connectors, includeItIsms, onRefresh }) => {
  const { t } = useTranslation('omniwork');
  const [connectorCode, setConnectorCode] = useState(connectors[0]?.connectorCode || 'CRM_OLD');
  const [rawLines, setRawLines] = useState('EXT-001 | Đối soát giao dịch lỗi thanh toán | Xác minh giao dịch từ hệ thống thanh toán cũ\nEXT-002 | Cập nhật hồ sơ khách hàng VIP | Đồng bộ từ CRM cũ');
  const [msg, setMsg] = useState('');
  const [busy, setBusy] = useState(false);

  const handleIngest = async (e: React.FormEvent) => {
    e.preventDefault();
    const lines = rawLines.split('\n').map((l) => l.trim()).filter(Boolean);
    if (lines.length === 0) return;

    const records = lines.map((line, idx) => {
      const parts = line.split('|').map((p) => p.trim());
      return {
        externalId: parts[0] || `ROW-${idx + 1}`,
        title: parts[1] || parts[0],
        description: parts[2] || '',
      };
    });

    setBusy(true);
    try {
      const res = await omniworkApi.ingestLegacy(connectorCode, records);
      setMsg(`Đã đồng bộ từ ${res.connectorCode}: Tạo mới ${res.createdCount} việc, Bỏ qua trùng lặp ${res.skippedDuplicates} bản ghi.`);
      await onRefresh();
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-800 bg-slate-900/70 p-4">
        <div>
          <h3 className="flex items-center gap-2 text-sm font-semibold text-white">
            <Cable className="h-4 w-4 text-sky-400" />
            {t('legacy.title')}
          </h3>
          <p className="text-xs text-slate-400">{t('legacy.subtitle')}</p>
        </div>
        <a
          href={`/api/omniwork/items/export-csv?includeItIsms=${includeItIsms}`}
          className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-500"
        >
          <Download className="h-3.5 w-3.5" /> {t('legacy.exportCsv')}
        </a>
      </div>

      {msg && <div className="rounded-xl border border-emerald-500/30 bg-emerald-950/30 px-4 py-2 text-xs text-emerald-200">{msg}</div>}

      <div className="grid grid-cols-1 gap-2 md:grid-cols-5">
        {connectors.map((c) => (
          <button
            type="button"
            key={c.connectorCode}
            onClick={() => setConnectorCode(c.connectorCode)}
            className={`rounded-xl border p-3 text-start text-xs transition ${connectorCode === c.connectorCode ? 'border-sky-500 bg-sky-950/30' : 'border-slate-800 bg-slate-900/60'}`}
          >
            <div className="font-mono font-bold text-sky-300">{c.connectorCode}</div>
            <div className="mt-1 font-semibold text-white">{c.name}</div>
            <div className="mt-1 text-[10px] text-slate-400">→ {c.targetWorkDomain} (SLA {c.defaultSlaHours}h)</div>
          </button>
        ))}
      </div>

      <form onSubmit={handleIngest} className="space-y-2 rounded-xl border border-slate-800 bg-slate-900/70 p-4">
        <div className="flex items-center gap-2 text-xs font-semibold text-slate-300">
          <FileSpreadsheet className="h-4 w-4 text-amber-400" />
          {t('legacy.inputHint')}
        </div>
        <textarea
          rows={4}
          value={rawLines}
          onChange={(e) => setRawLines(e.target.value)}
          className="w-full rounded-xl border border-slate-700 bg-slate-950 p-3 font-mono text-xs text-white"
        />
        <button type="submit" disabled={busy} className="inline-flex items-center gap-1.5 rounded-lg bg-sky-600 px-4 py-2 text-xs font-bold text-white hover:bg-sky-500">
          <Upload className="h-3.5 w-3.5" /> {t('legacy.syncBtn')} ({connectorCode})
        </button>
      </form>
    </div>
  );
};
