import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { CheckCircle2, Lock, RotateCcw, ShieldCheck, Users, Vote } from 'lucide-react';
import { omniworkApi, type GovernanceApprovalCaseDto } from './omniworkApi';
import { OmniWorkPermissionRegistryPanel } from './OmniWorkPermissionRegistryPanel';

interface Props {
  cases: GovernanceApprovalCaseDto[];
  onRefresh: () => Promise<void>;
}

export const OmniWorkGovernanceSection: React.FC<Props> = ({ cases, onRefresh }) => {
  const { t } = useTranslation('omniwork');
  const [title, setTitle] = useState('');
  const [mode, setMode] = useState('MAKER_CHECKER_PUBLISHER');
  const [makerId, setMakerId] = useState('GDV-01');
  const [actorId, setActorId] = useState('GDV-01');
  const [voteWeight, setVoteWeight] = useState(35);
  const [errMsg, setErrMsg] = useState('');

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim()) return;
    setErrMsg('');
    await omniworkApi.createGovernanceCase({
      title: title.trim(),
      approvalMode: mode,
      makerUserId: makerId.trim() || 'GDV-01',
      totalEligibleWeight: 100,
      thresholdPercent: mode === 'COUNCIL_UNANIMOUS' ? 100 : 50,
      strictGreaterThan: mode !== 'COUNCIL_UNANIMOUS',
    });
    setTitle('');
    await onRefresh();
  };

  const handleStage = async (id: string, action: string) => {
    setErrMsg('');
    try {
      await omniworkApi.transitionGovernanceStage(id, actorId.trim(), action);
      await onRefresh();
    } catch (err: unknown) {
      setErrMsg((err as { response?: { data?: { message?: string } } })?.response?.data?.message || 'Thao tác bị từ chối bởi quy tắc SoD.');
    }
  };

  const handleVote = async (id: string, decision: 'APPROVE' | 'REJECT') => {
    setErrMsg('');
    try {
      await omniworkApi.voteGovernance(id, {
        voterId: actorId.trim(),
        voterName: actorId.trim(),
        weight: voteWeight,
        decision,
      });
      await onRefresh();
    } catch (err: unknown) {
      setErrMsg((err as { response?: { data?: { message?: string } } })?.response?.data?.message || 'Lỗi biểu quyết.');
    }
  };

  return (
    <div className="space-y-4">
      <div className="rounded-xl border border-slate-800 bg-slate-900/70 p-4 space-y-2">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="flex items-center gap-2 text-sm font-semibold text-white">
            <ShieldCheck className="h-4 w-4 text-emerald-400" />
            {t('governance.title')}
          </h3>
          <div className="flex items-center gap-2 text-xs">
            <span className="text-slate-400">{t('governance.currentActor')}</span>
            <select value={actorId} onChange={(e) => setActorId(e.target.value)} className="rounded-lg border border-sky-500/40 bg-slate-950 px-2.5 py-1 font-mono text-sky-300">
              <option value="GDV-01">GDV-01 (Maker / Admin 1)</option>
              <option value="KSV-01">KSV-01 (Checker / Admin 2)</option>
              <option value="LD-01">LD-01 (Publisher)</option>
              <option value="HD-01">HD-01 (Council / Voter 1)</option>
              <option value="HD-02">HD-02 (Council / Voter 2)</option>
            </select>
          </div>
        </div>
        {errMsg && <div className="rounded-lg border border-rose-500/40 bg-rose-950/40 px-3 py-2 text-xs font-semibold text-rose-300">{errMsg}</div>}
      </div>

      <form onSubmit={handleCreate} className="grid grid-cols-1 gap-2 rounded-xl border border-slate-800 bg-slate-900/60 p-4 md:grid-cols-5">
        <input value={title} onChange={(e) => setTitle(e.target.value)} placeholder={t('governance.caseTitlePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-1.5 text-xs text-white md:col-span-2" />
        <select value={mode} onChange={(e) => setMode(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
          <option value="MAKER_CHECKER_PUBLISHER">MAKER_CHECKER_PUBLISHER (3-Tier)</option>
          <option value="DUAL_ADMIN">DUAL_ADMIN (Admin 1 → Admin 2)</option>
          <option value="WEIGHTED_QUORUM">WEIGHTED_QUORUM (&gt; 50%)</option>
          <option value="COUNCIL_UNANIMOUS">COUNCIL_UNANIMOUS (100%)</option>
        </select>
        <input value={makerId} onChange={(e) => setMakerId(e.target.value)} placeholder="Maker ID (GDV-01)" className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-xs text-white" />
        <button type="submit" className="rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-bold text-white hover:bg-emerald-500">{t('governance.createBtn')}</button>
      </form>

      <div className="space-y-2">
        {cases.map((c) => {
          const votes = JSON.parse(c.votesJson || '[]') as { voterId: string; weight: number; decision: string }[];
          const approveSum = votes.filter((v) => v.decision === 'APPROVE').reduce((acc, v) => acc + v.weight, 0);
          return (
            <div key={c.id} className="rounded-xl border border-slate-800 bg-slate-900/80 p-3 text-xs space-y-2">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div>
                  <span className="font-mono font-bold text-sky-300">{c.caseCode}</span>{' '}
                  <span className="font-bold text-white">{c.title}</span>{' '}
                  <span className="rounded bg-slate-800 px-2 py-0.5 text-[10px] text-slate-300">{c.approvalMode}</span>
                </div>
                <span className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-[10px] font-bold ${c.currentStage === 'EXECUTED_LOCKED' ? 'bg-emerald-500/20 text-emerald-300' : 'bg-amber-500/20 text-amber-300'}`}>
                  {c.currentStage === 'EXECUTED_LOCKED' && <Lock className="h-3 w-3" />} {c.currentStage}
                </span>
              </div>

              <div className="text-[11px] text-slate-400">
                Maker: <span className="text-slate-200">{c.makerUserId}</span> · Checker: <span className="text-slate-200">{c.checkerUserId || '—'}</span> · Publisher: <span className="text-slate-200">{c.publisherUserId || '—'}</span>
              </div>

              <div className="flex flex-wrap items-center gap-1.5">
                {c.currentStage === 'MAKER_DRAFT' && (
                  <button onClick={() => void handleStage(c.id, 'SUBMIT')} className="rounded bg-sky-600 px-2.5 py-1 font-bold text-white hover:bg-sky-500">{t('governance.submitBtn')}</button>
                )}
                {c.currentStage === 'CHECKER_REVIEW' && (
                  <>
                    <button onClick={() => void handleStage(c.id, 'CHECKER_APPROVE')} className="inline-flex items-center gap-1 rounded bg-emerald-600 px-2.5 py-1 font-bold text-white hover:bg-emerald-500"><CheckCircle2 className="h-3 w-3" /> {t('governance.checkerApprove')}</button>
                    <button onClick={() => void handleStage(c.id, 'CHECKER_REJECT')} className="inline-flex items-center gap-1 rounded bg-rose-600 px-2.5 py-1 font-bold text-white hover:bg-rose-500"><RotateCcw className="h-3 w-3" /> {t('governance.checkerReject')}</button>
                  </>
                )}
                {c.currentStage === 'PUBLISHER_REVIEW' && (
                  <>
                    <button onClick={() => void handleStage(c.id, 'LEADER_PUBLISH')} className="inline-flex items-center gap-1 rounded bg-emerald-600 px-2.5 py-1 font-bold text-white hover:bg-emerald-500"><CheckCircle2 className="h-3 w-3" /> {t('governance.leaderPublish')}</button>
                    <button onClick={() => void handleStage(c.id, 'LEADER_REJECT')} className="inline-flex items-center gap-1 rounded bg-rose-600 px-2.5 py-1 font-bold text-white hover:bg-rose-500"><RotateCcw className="h-3 w-3" /> {t('governance.leaderReject')}</button>
                  </>
                )}
                {c.currentStage === 'VOTING_OPEN' && (
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="inline-flex items-center gap-1 text-sky-300"><Users className="h-3.5 w-3.5" /> {approveSum}/{c.totalEligibleWeight} (&gt;{c.thresholdPercent}%)</span>
                    <input type="number" min={1} max={100} value={voteWeight} onChange={(e) => setVoteWeight(Number(e.target.value) || 10)} className="w-16 rounded border border-slate-700 bg-slate-950 px-2 py-1 text-white" />
                    <button onClick={() => void handleVote(c.id, 'APPROVE')} className="inline-flex items-center gap-1 rounded bg-emerald-600 px-2.5 py-1 font-bold text-white"><Vote className="h-3 w-3" /> {t('governance.voteYes')}</button>
                    <button onClick={() => void handleVote(c.id, 'REJECT')} className="rounded bg-rose-600 px-2.5 py-1 font-bold text-white">{t('governance.voteNo')}</button>
                  </div>
                )}
              </div>
            </div>
          );
        })}
      </div>

      <OmniWorkPermissionRegistryPanel />
    </div>
  );
};
