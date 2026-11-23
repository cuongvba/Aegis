import React from 'react';
import { useTranslation } from 'react-i18next';
import { AlertTriangle, CheckCircle2, Clock, Flame, Layers, Lightbulb, Star, Timer, Zap } from 'lucide-react';
import { omniworkApi, type OmniWorkKpiDto, type ProactiveRecommendationDto } from './omniworkApi';

interface Props {
  kpi: OmniWorkKpiDto | null;
  recommendations: ProactiveRecommendationDto[];
  onRefresh: () => Promise<void>;
}

export const OmniWorkKpiSection: React.FC<Props> = ({ kpi, recommendations, onRefresh }) => {
  const { t } = useTranslation('omniwork');
  if (!kpi) return null;

  const handleApplyCadence = async (rec: ProactiveRecommendationDto) => {
    if (!rec.targetTemplateId || !rec.suggestedCadence) return;
    await omniworkApi.updateTemplate(rec.targetTemplateId, { cadence: rec.suggestedCadence });
    await onRefresh();
  };

  const renderMap = (title: string, map: Record<string, number>) => (
    <div className="rounded-xl border border-slate-800 bg-slate-900/70 p-4">
      <h4 className="mb-2 text-xs font-semibold uppercase tracking-wider text-slate-400">{title}</h4>
      <div className="space-y-1.5">
        {Object.entries(map).length === 0 && <p className="text-xs text-slate-500">{t('kpi.noData')}</p>}
        {Object.entries(map).map(([k, v]) => (
          <div key={k} className="flex items-center justify-between text-xs">
            <span className="font-medium text-slate-300">{k}</span>
            <span className="rounded-md bg-slate-800 px-2 py-0.5 font-mono text-sky-300">{v}</span>
          </div>
        ))}
      </div>
    </div>
  );

  return (
    <div className="space-y-4">
      <div className="grid grid-cols-2 gap-3 md:grid-cols-6">
        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-4">
          <div className="flex items-center justify-between text-xs text-slate-400"><span>{t('kpi.totalTasks')}</span><Layers className="h-4 w-4 text-sky-400" /></div>
          <div className="mt-2 text-2xl font-bold text-white">{kpi.totalItems}</div>
          <div className="mt-1 text-[11px] text-slate-400">{t('kpi.openCount')}: {kpi.openItems}</div>
        </div>
        <div className="rounded-xl border border-emerald-500/30 bg-emerald-950/20 p-4">
          <div className="flex items-center justify-between text-xs text-emerald-300"><span>{t('kpi.slaCompliance')}</span><CheckCircle2 className="h-4 w-4 text-emerald-400" /></div>
          <div className="mt-2 text-2xl font-bold text-emerald-300">{kpi.slaCompliancePercent}%</div>
          <div className="mt-1 text-[11px] text-emerald-400/80">{t('kpi.onTrackCount')}: {kpi.onTrackCount}</div>
        </div>
        <div className="rounded-xl border border-amber-500/30 bg-amber-950/20 p-4">
          <div className="flex items-center justify-between text-xs text-amber-300"><span>{t('kpi.warn75')}</span><Clock className="h-4 w-4 text-amber-400" /></div>
          <div className="mt-2 text-2xl font-bold text-amber-300">{kpi.warning75Count}</div>
          <div className="mt-1 text-[11px] text-amber-400/80">{t('kpi.prioritize')}</div>
        </div>
        <div className="rounded-xl border border-rose-500/30 bg-rose-950/20 p-4">
          <div className="flex items-center justify-between text-xs text-rose-300"><span>{t('kpi.breach100')}</span><Flame className="h-4 w-4 text-rose-400" /></div>
          <div className="mt-2 text-2xl font-bold text-rose-300">{kpi.breached100Count}</div>
          <div className="mt-1 text-[11px] text-rose-400/80">{t('kpi.escalateUp')}</div>
        </div>
        <div className="rounded-xl border border-sky-500/30 bg-sky-950/20 p-4">
          <div className="flex items-center justify-between text-xs text-sky-300"><span>{t('kpi.mttr')}</span><Timer className="h-4 w-4 text-sky-400" /></div>
          <div className="mt-2 text-2xl font-bold text-sky-200">{kpi.averageResolutionHours}h</div>
          <div className="mt-1 text-[11px] text-sky-300/80">{t('kpi.doneCount')}: {kpi.resolvedOrClosedItems}</div>
        </div>
        <div className="rounded-xl border border-violet-500/30 bg-violet-950/20 p-4">
          <div className="flex items-center justify-between text-xs text-violet-300"><span>{t('kpi.csat')}</span><Star className="h-4 w-4 text-amber-400" /></div>
          <div className="mt-2 text-2xl font-bold text-violet-200">{kpi.averageCsatScore > 0 ? `${kpi.averageCsatScore}/5` : '—'}</div>
          <div className="mt-1 text-[11px] text-violet-300/80">{kpi.csatResponseCount} {t('kpi.reviews')}</div>
        </div>
      </div>

      <div className="grid grid-cols-2 gap-3 md:grid-cols-5">
        <div className="rounded-xl border border-slate-800 bg-slate-900/60 p-3 text-xs">
          <div className="text-slate-400">{t('kpi.internalAdvocacy')}</div>
          <div className="mt-1 text-lg font-bold text-emerald-300">{kpi.internalAdvocacyCount}</div>
        </div>
        <div className="rounded-xl border border-slate-800 bg-slate-900/60 p-3 text-xs">
          <div className="text-slate-400">{t('kpi.partnerCoDelivery')}</div>
          <div className="mt-1 text-lg font-bold text-sky-300">{kpi.partnerCoDeliveryCount}</div>
        </div>
        <div className="rounded-xl border border-slate-800 bg-slate-900/60 p-3 text-xs">
          <div className="text-slate-400">{t('kpi.aiRobotExec')}</div>
          <div className="mt-1 text-lg font-bold text-violet-300">{kpi.aiRobotExecutedCount}</div>
        </div>
        <div className="rounded-xl border border-slate-800 bg-slate-900/60 p-3 text-xs">
          <div className="text-slate-400">{t('kpi.m2mCustomers')}</div>
          <div className="mt-1 text-lg font-bold text-amber-300">{kpi.machineCustomerCount}</div>
        </div>
        <div className="rounded-xl border border-slate-800 bg-slate-900/60 p-3 text-xs">
          <div className="text-slate-400">{t('kpi.hitlPending')}</div>
          <div className="mt-1 text-lg font-bold text-rose-300">{kpi.hitlPendingCount}</div>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
        <div className="rounded-xl border border-emerald-500/20 bg-emerald-950/15 px-4 py-2.5 text-xs text-emerald-200">
          {t('kpi.dagHoursSaved')} <strong className="text-white">{kpi.totalHoursSavedByDag} {t('kpi.hoursUnit')}</strong>
        </div>
        <div className="rounded-xl border border-sky-500/20 bg-sky-950/15 px-4 py-2.5 text-xs text-sky-200">
          {t('kpi.autoRatio')} <strong className="text-white">{kpi.automationRatioPercent}%</strong>
        </div>
      </div>

      <div className="rounded-xl border border-sky-500/30 bg-sky-950/15 p-4 space-y-2.5">
        <div className="flex items-center justify-between">
          <h4 className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-sky-300">
            <Lightbulb className="h-4 w-4 text-amber-400" /> {t('kpi.advisorTitle')} ({recommendations.length})
          </h4>
          <span className="flex items-center gap-1 text-[11px] text-amber-300">
            <AlertTriangle className="h-3.5 w-3.5" /> {t('kpi.bottleneck')} {kpi.bottleneckDepartment}
          </span>
        </div>
        {recommendations.length === 0 ? (
          <p className="text-xs text-slate-400">{t('kpi.stableMsg')}</p>
        ) : (
          <div className="grid grid-cols-1 gap-2 md:grid-cols-2">
            {recommendations.map((rec) => (
              <div key={rec.id} className="rounded-xl border border-slate-800 bg-slate-900/90 p-3 text-xs space-y-1">
                <div className="flex items-center justify-between gap-2">
                  <span className="font-bold text-white">{rec.title}</span>
                  <span className={`rounded px-1.5 py-0.5 text-[10px] font-bold ${rec.severity === 'HIGH' ? 'bg-rose-500/20 text-rose-300' : 'bg-amber-500/20 text-amber-300'}`}>{rec.severity}</span>
                </div>
                <p className="text-[11px] text-slate-400">{rec.rationale}</p>
                <p className="text-[11px] text-emerald-300">→ {rec.suggestedAction}</p>
                {rec.targetTemplateId && rec.suggestedCadence && (
                  <button
                    onClick={() => void handleApplyCadence(rec)}
                    className="mt-1 inline-flex items-center gap-1 rounded-lg bg-emerald-600 px-2.5 py-1 text-[11px] font-bold text-white hover:bg-emerald-500"
                  >
                    <Zap className="h-3 w-3" /> {t('kpi.applyNow')} ({rec.suggestedCadence})
                  </button>
                )}
              </div>
            ))}
          </div>
        )}
      </div>

      <div className="grid grid-cols-1 gap-3 md:grid-cols-3">
        {renderMap(t('kpi.byOrigin'), kpi.byOrigin)}
        {renderMap(t('kpi.byDepartment'), kpi.byDepartment)}
        {renderMap(t('kpi.byOrgTier'), kpi.byOrgTier)}
      </div>
    </div>
  );
};
