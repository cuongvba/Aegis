import React from 'react';
import { useTranslation } from 'react-i18next';
import { ShieldCheck, AlertTriangle, Activity, Download, ArrowUpRight } from 'lucide-react';
import type { IsmsOverviewResponse } from './ismsApi';

interface Props {
  data: IsmsOverviewResponse;
  onExport: () => void;
  onNavigateTab?: (tab: 'SOA' | 'RISKS' | 'INCIDENTS') => void;
}

export const IsmsOverviewCards: React.FC<Props> = ({ data, onExport, onNavigateTab }) => {
  const { t } = useTranslation('isms');
  const highRisks = (data.risks || []).filter((r) => (r.riskLevel === 'HIGH' || r.riskLevel === 'CRITICAL') && r.status !== 'APPROVED_LOCKED');
  const openIncs = (data.incidents || []).filter((i) => i.status !== 'CLOSED_VERIFIED');
  const evidencedCount = (data.controls || []).filter((c) => c.status === 'IMPLEMENTED').length;

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
      <button
        type="button"
        onClick={() => onNavigateTab?.('SOA')}
        className="text-left rounded-2xl bg-slate-900 hover:bg-slate-900/80 border border-slate-800 hover:border-emerald-500/50 p-4 transition cursor-pointer group"
      >
        <div className="flex items-center justify-between text-xs text-slate-400">
          <span>{t('kpi.compliance')}</span>
          <ShieldCheck className="w-4 h-4 text-emerald-400" />
        </div>
        <div className="mt-2 flex items-baseline justify-between">
          <span className="text-2xl font-black text-emerald-400">{data.compliancePercent}%</span>
          <span className="text-[11px] font-bold text-emerald-300 inline-flex items-center gap-0.5 group-hover:underline">
            {evidencedCount}/{data.controls?.length || 93} Controls <ArrowUpRight className="w-3 h-3" />
          </span>
        </div>
        <div className="mt-1 text-[11px] text-slate-400">Tự động thu thập bằng chứng từ {data.totpEnabledCount} khóa 2FA</div>
      </button>

      <button
        type="button"
        onClick={() => onNavigateTab?.('RISKS')}
        className="text-left rounded-2xl bg-slate-900 hover:bg-slate-900/80 border border-slate-800 hover:border-amber-500/50 p-4 transition cursor-pointer group"
      >
        <div className="flex items-center justify-between text-xs text-slate-400">
          <span>{t('kpi.highRisks')}</span>
          <AlertTriangle className="w-4 h-4 text-amber-400" />
        </div>
        <div className="mt-2 flex items-baseline justify-between">
          <span className="text-2xl font-black text-amber-300">{data.highRiskCount}</span>
          <span className="text-[11px] font-bold text-amber-300 inline-flex items-center gap-0.5 group-hover:underline">
            Xem rủi ro &amp; RTP <ArrowUpRight className="w-3 h-3" />
          </span>
        </div>
        <div className="mt-1 text-[11px] text-slate-400 truncate">
          {highRisks[0]?.title || 'Tự động kích hoạt RTP & theo dõi tại /isms'}
        </div>
      </button>

      <button
        type="button"
        onClick={() => onNavigateTab?.('INCIDENTS')}
        className="text-left rounded-2xl bg-slate-900 hover:bg-slate-900/80 border border-slate-800 hover:border-rose-500/50 p-4 transition cursor-pointer group"
      >
        <div className="flex items-center justify-between text-xs text-slate-400">
          <span>{t('kpi.openCapa')}</span>
          <Activity className="w-4 h-4 text-rose-400" />
        </div>
        <div className="mt-2 flex items-baseline justify-between">
          <span className="text-2xl font-black text-rose-300">{data.openIncidentCount}</span>
          <span className="text-[11px] font-bold text-rose-300 inline-flex items-center gap-0.5 group-hover:underline">
            Xem bằng chứng &amp; xử lý <ArrowUpRight className="w-3 h-3" />
          </span>
        </div>
        <div className="mt-1 text-[11px] text-slate-400 truncate">
          {openIncs[0]?.title || 'Ánh xạ tự động AI sang điều khoản A.5–A.8'}
        </div>
      </button>

      <div className="rounded-2xl bg-slate-900 border border-slate-800 p-4 flex flex-col justify-between">
        <div className="text-xs text-slate-400">{t('kpi.auditSeal')}</div>
        <button
          onClick={onExport}
          className="mt-2 inline-flex items-center justify-center gap-1.5 rounded-xl bg-indigo-600 hover:bg-indigo-500 px-3 py-2 text-xs font-black text-white"
        >
          <Download className="w-4 h-4" /> {t('header.exportAudit')}
        </button>
      </div>
    </div>
  );
};
