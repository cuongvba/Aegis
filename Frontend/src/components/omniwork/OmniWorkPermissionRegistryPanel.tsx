import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { GitFork, KeyRound, Plus, Sparkles } from 'lucide-react';
import { omniworkApi, type HierarchicalPermissionPolicyDto } from './omniworkApi';

const CRUDAPIE_BITS = ['C', 'R', 'U', 'D', 'A', 'P', 'I', 'E'];

export const OmniWorkPermissionRegistryPanel: React.FC = () => {
  const { t } = useTranslation('omniwork');
  const [policies, setPolicies] = useState<HierarchicalPermissionPolicyDto[]>([]);
  const [policyCode, setPolicyCode] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [targetScope, setTargetScope] = useState('LEDGER_KIND');
  const [parentCode, setParentCode] = useState('TENANT_ROOT');
  const [orgTierScope, setOrgTierScope] = useState('ALL');
  const [roleName, setRoleName] = useState('IT');
  const [selectedBits, setSelectedBits] = useState<string[]>(['C', 'R', 'U', 'E']);
  const [resolveTarget, setResolveTarget] = useState('AD-06');
  const [resolveRole, setResolveRole] = useState('IT');
  const [resolveTier, setResolveTier] = useState('ORG');
  const [resolved, setResolved] = useState<{ effectiveFlags: string; appliedPolicyChain: string[]; reason: string } | null>(null);

  const load = async () => setPolicies(await omniworkApi.listPermissionPolicies());
  useEffect(() => { void load(); }, []);

  const handleSeed = async () => {
    await omniworkApi.seedPermissionPolicies();
    await load();
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!policyCode.trim() || !displayName.trim()) return;
    await omniworkApi.savePermissionPolicy({
      policyCode: policyCode.trim().toUpperCase(),
      displayName: displayName.trim(),
      targetScope,
      targetCode: policyCode.trim().toUpperCase(),
      parentPolicyCode: parentCode.trim().toUpperCase(),
      orgTierScope,
      roleCrudapieMap: { [`role:${roleName.trim().toUpperCase()}`]: selectedBits.join('') },
      inheritFromParent: true,
    });
    setPolicyCode('');
    setDisplayName('');
    await load();
  };

  const handleResolve = async () => {
    setResolved(await omniworkApi.resolvePermissionPolicy({ targetCode: resolveTarget, callerRole: resolveRole, callerOrgTier: resolveTier }));
  };

  return (
    <div className="rounded-xl border border-indigo-500/30 bg-slate-900/80 p-4 space-y-3 text-xs">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h4 className="flex items-center gap-2 font-bold text-indigo-300">
          <KeyRound className="h-4 w-4" /> {t('governance.registryTitle')}
        </h4>
        <button type="button" onClick={handleSeed} className="inline-flex items-center gap-1 rounded-lg bg-indigo-600 px-3 py-1 font-semibold text-white hover:bg-indigo-500">
          <Sparkles className="h-3.5 w-3.5" /> {t('governance.seedTree')}
        </button>
      </div>

      <form onSubmit={handleSave} className="grid grid-cols-1 gap-2 rounded-lg border border-slate-800 bg-slate-950/70 p-3 md:grid-cols-6">
        <input value={policyCode} onChange={(e) => setPolicyCode(e.target.value)} placeholder="Code (PMC-02)" className="rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white" />
        <input value={displayName} onChange={(e) => setDisplayName(e.target.value)} placeholder="Display Name..." className="rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white md:col-span-2" />
        <select value={targetScope} onChange={(e) => setTargetScope(e.target.value)} className="rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white">
          <option value="DOMAIN">DOMAIN</option>
          <option value="WORK_TYPE">WORK_TYPE</option>
          <option value="LEDGER_KIND">LEDGER_KIND</option>
        </select>
        <input value={parentCode} onChange={(e) => setParentCode(e.target.value)} placeholder="Parent Policy" className="rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white" />
        <select value={orgTierScope} onChange={(e) => setOrgTierScope(e.target.value)} className="rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white">
          <option value="ALL">ALL</option>
          <option value="ORG">ORG</option>
          <option value="BR_L1">BR_L1</option>
        </select>
        <input value={roleName} onChange={(e) => setRoleName(e.target.value)} placeholder="Role (IT/GDV/KSV)" className="rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white" />
        <div className="flex flex-wrap items-center gap-1.5 md:col-span-4">
          {CRUDAPIE_BITS.map((b) => (
            <label key={b} className="inline-flex cursor-pointer items-center gap-1 rounded bg-slate-900 px-2 py-0.5 border border-slate-700">
              <input type="checkbox" checked={selectedBits.includes(b)} onChange={(e) => setSelectedBits((prev) => e.target.checked ? [...prev, b] : prev.filter((x) => x !== b))} />
              <span className="font-mono font-bold text-sky-300">{b}</span>
            </label>
          ))}
        </div>
        <button type="submit" className="inline-flex items-center justify-center gap-1 rounded bg-sky-600 px-3 py-1 font-bold text-white hover:bg-sky-500">
          <Plus className="h-3.5 w-3.5" /> {t('governance.savePolicy')}
        </button>
      </form>

      <div className="grid grid-cols-1 gap-1.5 md:grid-cols-2">
        {policies.map((p) => (
          <div key={p.id} className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-950 px-3 py-2">
            <div>
              <span className="font-mono font-bold text-sky-300">{p.policyCode}</span>{' '}
              <span className="text-white">{p.displayName}</span>
              <div className="text-[10px] text-slate-400">
                <GitFork className="inline h-3 w-3 me-1" />{p.targetScope} · Parent: {p.parentPolicyCode || 'ROOT'} · Tier: {p.orgTierScope}
              </div>
            </div>
            <span className="font-mono text-[10px] text-emerald-300">{p.roleCrudapieMapJson}</span>
          </div>
        ))}
      </div>

      <div className="flex flex-wrap items-center gap-2 rounded-lg border border-slate-800 bg-slate-950/70 p-2.5">
        <span className="font-semibold text-slate-300">{t('governance.testInherit')}</span>
        <input value={resolveTarget} onChange={(e) => setResolveTarget(e.target.value)} className="w-28 rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white" placeholder="TargetCode" />
        <input value={resolveRole} onChange={(e) => setResolveRole(e.target.value)} className="w-24 rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white" placeholder="Role" />
        <select value={resolveTier} onChange={(e) => setResolveTier(e.target.value)} className="rounded border border-slate-700 bg-slate-900 px-2 py-1 text-white">
          <option value="ORG">ORG</option>
          <option value="BR_L1">BR_L1</option>
          <option value="TRAN_OFFICE">TRAN_OFFICE</option>
        </select>
        <button type="button" onClick={handleResolve} className="rounded bg-emerald-600 px-3 py-1 font-bold text-white">{t('governance.resolveBtn')}</button>
        {resolved && (
          <span className="text-emerald-300">
            <strong className="font-mono text-white">{resolved.effectiveFlags || 'NONE'}</strong> · {resolved.appliedPolicyChain.join(' → ')} ({resolved.reason})
          </span>
        )}
      </div>
    </div>
  );
};
