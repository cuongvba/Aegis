import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { CalendarClock, FolderPlus, Play, Plus, Sparkles } from 'lucide-react';
import { omniworkApi, type WorkDomainDto, type WorkflowTemplateDto } from './omniworkApi';

interface Props {
  templates: WorkflowTemplateDto[];
  domains: WorkDomainDto[];
  onRefresh: () => Promise<void>;
}

const CADENCES = ['DAILY', 'WEEKLY', 'BIWEEKLY', 'MONTHLY', 'QUARTERLY', 'SEMI_ANNUAL', 'ANNUAL', 'AD_HOC'];

export const OmniWorkTemplatesSection: React.FC<Props> = ({ templates, domains, onRefresh }) => {
  const { t } = useTranslation('omniwork');
  const [name, setName] = useState('');
  const [department, setDepartment] = useState(domains[0]?.code || 'HR_PERSONNEL');
  const [cadence, setCadence] = useState('MONTHLY');
  const [slaHours, setSlaHours] = useState(24);
  const [scope, setScope] = useState('TENANT_SHARED');
  const [newDomCode, setNewDomCode] = useState('');
  const [newDomName, setNewDomName] = useState('');
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState('');

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) return;
    setBusy(true);
    try {
      await omniworkApi.createTemplate({
        name: name.trim(),
        department,
        cadence,
        defaultSlaHours: slaHours,
        visibilityScope: department === 'IT_ISMS' || department === 'IT' ? scope : 'TENANT_SHARED',
      });
      setName('');
      await onRefresh();
    } finally {
      setBusy(false);
    }
  };

  const handleAddDomain = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newDomCode.trim() || !newDomName.trim()) return;
    setBusy(true);
    try {
      await omniworkApi.saveDomain({
        code: newDomCode.trim().toUpperCase(),
        name: newDomName.trim(),
        defaultScope: 'TENANT_SHARED',
        description: 'Mảng công việc cấu hình động bởi Quản trị Tenant',
      });
      setNewDomCode('');
      setNewDomName('');
      setMsg(t('templates.domainAddedMsg'));
      await onRefresh();
    } finally {
      setBusy(false);
    }
  };

  const handleCadenceChange = async (tplId: string, newCadence: string) => {
    setBusy(true);
    try {
      await omniworkApi.updateTemplate(tplId, { cadence: newCadence });
      setMsg(t('templates.cadenceUpdatedMsg', { cadence: newCadence }));
      await onRefresh();
    } finally {
      setBusy(false);
    }
  };

  const handleSeed = async () => {
    setBusy(true);
    try {
      const res = await omniworkApi.seedEnterpriseTemplates();
      setMsg(t('templates.seededMsg', { count: res.addedCount }));
      await onRefresh();
    } finally {
      setBusy(false);
    }
  };

  const handleSweep = async () => {
    setBusy(true);
    try {
      const res = await omniworkApi.triggerSweep();
      setMsg(t('templates.sweepMsg', { generated: res.generatedFromTemplates, warned: res.warned75Count, escalated: res.escalated100Count }));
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
            <CalendarClock className="h-4 w-4 text-sky-400" />
            {t('templates.title')}
          </h3>
          {msg && <p className="mt-1 text-xs text-emerald-300">{msg}</p>}
        </div>
        <div className="flex flex-wrap gap-2">
          <button onClick={handleSeed} disabled={busy} className="inline-flex items-center gap-1.5 rounded-lg bg-indigo-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-indigo-500 disabled:opacity-50">
            <Sparkles className="h-3.5 w-3.5" /> {t('templates.seedBtn')}
          </button>
          <button onClick={handleSweep} disabled={busy} className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-500 disabled:opacity-50">
            <Play className="h-3.5 w-3.5" /> {t('templates.sweepBtn')}
          </button>
        </div>
      </div>

      <form onSubmit={handleAddDomain} className="flex flex-wrap items-center gap-2 rounded-xl border border-indigo-500/20 bg-indigo-950/15 p-3">
        <FolderPlus className="h-4 w-4 text-indigo-400" />
        <span className="text-xs font-semibold text-indigo-200">{t('templates.addDomainLabel')}</span>
        <input value={newDomCode} onChange={(e) => setNewDomCode(e.target.value)} placeholder={t('templates.domainCodePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1 text-xs text-white" />
        <input value={newDomName} onChange={(e) => setNewDomName(e.target.value)} placeholder={t('templates.domainNamePh')} className="flex-1 rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1 text-xs text-white" />
        <button type="submit" disabled={busy} className="rounded-lg bg-indigo-600 px-3 py-1 text-xs font-semibold text-white hover:bg-indigo-500">{t('templates.saveDomainBtn')}</button>
      </form>

      <form onSubmit={handleCreate} className="grid grid-cols-1 gap-2 rounded-xl border border-slate-800 bg-slate-900/60 p-4 md:grid-cols-6">
        <input value={name} onChange={(e) => setName(e.target.value)} placeholder={t('templates.tplNamePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-1.5 text-xs text-white md:col-span-2" />
        <select value={department} onChange={(e) => setDepartment(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
          {domains.map((d) => <option key={d.code} value={d.code}>{d.name}</option>)}
        </select>
        <select value={cadence} onChange={(e) => setCadence(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
          {CADENCES.map((c) => <option key={c} value={c}>{c}</option>)}
        </select>
        <select value={scope} onChange={(e) => setScope(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
          <option value="TENANT_SHARED">TENANT_SHARED</option>
          <option value="IT_ISMS_ONLY">IT_ISMS_ONLY</option>
        </select>
        <div className="flex gap-2">
          <input type="number" min={1} value={slaHours} onChange={(e) => setSlaHours(Number(e.target.value) || 24)} className="w-16 rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" title="SLA (h)" />
          <button type="submit" disabled={busy} className="inline-flex flex-1 items-center justify-center gap-1 rounded-lg bg-sky-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-sky-500">
            <Plus className="h-3.5 w-3.5" /> {t('templates.addBtn')}
          </button>
        </div>
      </form>

      <div className="grid grid-cols-1 gap-2 md:grid-cols-2">
        {templates.map((tpl) => (
          <div key={tpl.id} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-800 bg-slate-900/60 p-3">
            <div>
              <div className="text-xs font-semibold text-white">{tpl.name}</div>
              <div className="mt-1 text-[11px] text-slate-400">
                {t('templates.domainPrefix')} <span className="text-sky-300">{tpl.department}</span> · SLA: {tpl.defaultSlaHours}h · {tpl.visibilityScope}
              </div>
            </div>
            <div className="flex items-center gap-2">
              <select
                value={tpl.cadence}
                onChange={(e) => void handleCadenceChange(tpl.id, e.target.value)}
                className="rounded-lg border border-sky-500/30 bg-slate-950 px-2 py-1 font-mono text-[11px] text-sky-300"
              >
                {CADENCES.map((c) => <option key={c} value={c}>{c}</option>)}
              </select>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
};
