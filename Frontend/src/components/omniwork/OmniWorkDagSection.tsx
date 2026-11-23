import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { CheckCircle2, Cpu, GitBranch, Play, ShieldCheck, Sparkles, UserCheck } from 'lucide-react';
import { omniworkApi, type CausalDagNodeDto, type CausalWorkFlowDto, type WorkDomainDto } from './omniworkApi';

interface Props {
  dags: CausalWorkFlowDto[];
  domains: WorkDomainDto[];
  onRefresh: () => Promise<void>;
}

const EXEC_BADGE: Record<string, string> = {
  HUMAN: 'bg-sky-500/20 text-sky-300',
  AI_AGENT: 'bg-violet-500/20 text-violet-300',
  ROBOT_EMBODIED: 'bg-amber-500/20 text-amber-300',
  AI_QA_AUDITOR: 'bg-emerald-500/20 text-emerald-300',
};

export const OmniWorkDagSection: React.FC<Props> = ({ dags, domains, onRefresh }) => {
  const { t } = useTranslation('omniwork');
  const [title, setTitle] = useState('');
  const [workDomain, setWorkDomain] = useState(domains[0]?.code || 'SERVICE_OPS');
  const [minQuality, setMinQuality] = useState(95);
  const [maxSla, setMaxSla] = useState(8);
  const [busy, setBusy] = useState(false);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim()) return;
    setBusy(true);
    try {
      await omniworkApi.createDag({
        title: title.trim(),
        workDomain,
        minQualityScore: minQuality,
        maxSlaHours: maxSla,
        budgetCost: 300,
      });
      setTitle('');
      await onRefresh();
    } finally {
      setBusy(false);
    }
  };

  const handleAdvance = async (flowId: string, nodeId: string) => {
    setBusy(true);
    try {
      await omniworkApi.advanceDagNode(flowId, { nodeId, qaScore: 98, evidenceNote: 'Xác thực hoàn tất đạt chuẩn' });
      await onRefresh();
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="space-y-4">
      <form onSubmit={handleCreate} className="grid grid-cols-1 gap-2 rounded-xl border border-slate-800 bg-slate-900/70 p-4 md:grid-cols-6">
        <input
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          placeholder={t('dag.titlePh')}
          className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-1.5 text-xs text-white md:col-span-2"
        />
        <select value={workDomain} onChange={(e) => setWorkDomain(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
          {domains.map((d) => <option key={d.code} value={d.code}>{d.name}</option>)}
        </select>
        <input type="number" min={50} max={100} value={minQuality} onChange={(e) => setMinQuality(Number(e.target.value) || 95)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" title="Min Quality %" />
        <input type="number" min={1} value={maxSla} onChange={(e) => setMaxSla(Number(e.target.value) || 8)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" title="Max SLA (h)" />
        <button type="submit" disabled={busy} className="inline-flex items-center justify-center gap-1 rounded-lg bg-sky-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-sky-500">
          <Sparkles className="h-3.5 w-3.5" /> {t('dag.createBtn')}
        </button>
      </form>

      <div className="space-y-4">
        {dags.map((flow) => {
          const nodes: CausalDagNodeDto[] = JSON.parse(flow.nodesJson || '[]');
          const speedup = flow.sequentialSumHours > 0
            ? Math.round(((flow.sequentialSumHours - flow.criticalPathHours) / flow.sequentialSumHours) * 100)
            : 0;
          return (
            <div key={flow.id} className="rounded-xl border border-slate-800 bg-slate-900/80 p-4 space-y-3">
              <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-800 pb-3">
                <div>
                  <div className="flex items-center gap-2 text-xs">
                    <span className="font-mono font-bold text-sky-300">{flow.flowCode}</span>
                    <span className="rounded bg-slate-800 px-2 py-0.5 text-[10px] text-slate-300">{flow.workDomain}</span>
                    <span className={`rounded-full px-2 py-0.5 text-[10px] font-bold ${flow.status === 'COMPLETED' ? 'bg-emerald-500/20 text-emerald-300' : 'bg-amber-500/20 text-amber-300'}`}>
                      {flow.status}
                    </span>
                  </div>
                  <h4 className="mt-1 text-sm font-bold text-white">{flow.title}</h4>
                </div>
                <div className="flex flex-wrap items-center gap-3 text-xs">
                  <div className="rounded-lg border border-slate-800 bg-slate-950 px-3 py-1.5">
                    <span className="text-slate-400">Critical Path:</span>{' '}
                    <strong className="text-emerald-300">{flow.criticalPathHours}h</strong>{' '}
                    <span className="text-slate-500">({t('dag.sequential')} {flow.sequentialSumHours}h · {t('dag.savedPct')} {speedup}%)</span>
                  </div>
                  {flow.status === 'COMPLETED' && (
                    <div className="rounded-lg border border-emerald-500/40 bg-emerald-950/30 px-3 py-1.5 font-bold text-emerald-300">
                      Outcome Score: {flow.outcomeScore}/100
                    </div>
                  )}
                </div>
              </div>

              <div className="grid grid-cols-1 gap-2 md:grid-cols-3">
                {nodes.map((n) => (
                  <div key={n.nodeId} className={`rounded-xl border p-3 text-xs space-y-1.5 ${n.status === 'COMPLETED' ? 'border-emerald-500/30 bg-emerald-950/15' : n.status === 'READY' ? 'border-sky-500/40 bg-sky-950/20' : 'border-slate-800 bg-slate-950/60'}`}>
                    <div className="flex items-center justify-between gap-1">
                      <span className={`inline-flex items-center gap-1 rounded px-1.5 py-0.5 text-[10px] font-bold ${EXEC_BADGE[n.executorType] || 'bg-slate-800 text-slate-300'}`}>
                        {n.executorType === 'AI_QA_AUDITOR' ? <ShieldCheck className="h-3 w-3" /> : n.executorType === 'HUMAN' ? <UserCheck className="h-3 w-3" /> : <Cpu className="h-3 w-3" />}
                        {n.executorType}
                      </span>
                      <span className="font-mono text-[10px] text-slate-400">{n.durationHours}h · {n.status}</span>
                    </div>
                    <div className="font-semibold text-white">{n.title}</div>
                    {n.dependsOn.length > 0 && (
                      <div className="flex items-center gap-1 text-[10px] text-slate-400">
                        <GitBranch className="h-3 w-3" /> {t('dag.waitingOn')} {n.dependsOn.join(', ')}
                      </div>
                    )}
                    {n.evidenceNote && <div className="text-[10px] text-emerald-300">{n.evidenceNote}</div>}
                    {n.status === 'READY' && (
                      <button
                        onClick={() => void handleAdvance(flow.id, n.nodeId)}
                        disabled={busy}
                        className="mt-1 inline-flex items-center gap-1 rounded-lg bg-sky-600 px-2.5 py-1 text-[11px] font-bold text-white hover:bg-sky-500"
                      >
                        {n.executorType === 'AI_QA_AUDITOR' ? <CheckCircle2 className="h-3 w-3" /> : <Play className="h-3 w-3" />}
                        {n.executorType === 'AI_QA_AUDITOR' ? t('dag.runAiQa') : t('dag.completeNode')}
                      </button>
                    )}
                  </div>
                ))}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
};
