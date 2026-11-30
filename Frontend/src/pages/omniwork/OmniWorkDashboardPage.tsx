import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { CheckCircle2, Clock, FileText, Home, Lock, PauseCircle, Plus, QrCode, RefreshCw, ShieldAlert, ShieldCheck } from 'lucide-react';
import { LanguageSwitcher } from '@/widgets/app-header/LanguageSwitcher';
import { useSystemCapabilities } from '@/shared/hooks/useSystemCapabilities';
import {
  omniworkApi,
  type CausalWorkFlowDto,
  type ChainVerificationDto,
  type ChecklistStepDto,
  type GovernanceApprovalCaseDto,
  type IndustryDomainPackDto,
  type IoTSensorDto,
  type LegacyConnectorDto,
  type OmniResourceDto,
  type OmniWorkKpiDto,
  type OrgWorkItemDto,
  type PartnerAgreementDto,
  type ProactiveRecommendationDto,
  type WorkDomainDto,
  type WorkforceActorDto,
  type WorkItemLogDto,
  type WorkflowTemplateDto,
} from '@/components/omniwork/omniworkApi';
import { OmniWorkKpiSection } from '@/components/omniwork/OmniWorkKpiSection';
import { OmniWorkTemplatesSection } from '@/components/omniwork/OmniWorkTemplatesSection';
import { OmniWorkEcosystemSection } from '@/components/omniwork/OmniWorkEcosystemSection';
import { OmniWorkDagSection } from '@/components/omniwork/OmniWorkDagSection';
import { OmniWorkLegacyBridgeSection } from '@/components/omniwork/OmniWorkLegacyBridgeSection';
import { OmniWorkIotGeoSection } from '@/components/omniwork/OmniWorkIotGeoSection';
import { OmniWorkDomainPacksSection } from '@/components/omniwork/OmniWorkDomainPacksSection';
import { OmniWorkGovernanceSection } from '@/components/omniwork/OmniWorkGovernanceSection';

const SLA_BADGE: Record<string, string> = {
  ON_TRACK: 'bg-emerald-500/20 text-emerald-300',
  WARNING_75: 'bg-amber-500/20 text-amber-300',
  BREACHED_100: 'bg-rose-500/20 text-rose-300',
  PAUSED: 'bg-slate-600/30 text-slate-300',
  MET: 'bg-sky-500/20 text-sky-300',
};

export const OmniWorkDashboardPage: React.FC = () => {
  const { t } = useTranslation('omniwork');
  const caps = useSystemCapabilities();
  const navigate = useNavigate();
  const [section, setSection] = useState<'ITEMS' | 'TEMPLATES' | 'KPI' | 'ECOSYSTEM' | 'DAG' | 'LEGACY' | 'IOT' | 'PACKS' | 'GOVERNANCE'>('ITEMS');
  const [roleView, setRoleView] = useState<'ADMIN' | 'MANAGER' | 'EXECUTOR'>('ADMIN');
  const [items, setItems] = useState<OrgWorkItemDto[]>([]);
  const [templates, setTemplates] = useState<WorkflowTemplateDto[]>([]);
  const [domains, setDomains] = useState<WorkDomainDto[]>([]);
  const [recommendations, setRecommendations] = useState<ProactiveRecommendationDto[]>([]);
  const [actors, setActors] = useState<WorkforceActorDto[]>([]);
  const [partners, setPartners] = useState<PartnerAgreementDto[]>([]);
  const [dags, setDags] = useState<CausalWorkFlowDto[]>([]);
  const [legacyConnectors, setLegacyConnectors] = useState<LegacyConnectorDto[]>([]);
  const [iotSensors, setIotSensors] = useState<IoTSensorDto[]>([]);
  const [packs, setPacks] = useState<IndustryDomainPackDto[]>([]);
  const [resources, setResources] = useState<OmniResourceDto[]>([]);
  const [governanceCases, setGovernanceCases] = useState<GovernanceApprovalCaseDto[]>([]);
  const [kpi, setKpi] = useState<OmniWorkKpiDto | null>(null);
  const [originFilter, setOriginFilter] = useState('');
  const [includeItIsms, setIncludeItIsms] = useState(true);
  const [selectedItem, setSelectedItem] = useState<OrgWorkItemDto | null>(null);
  const [selectedLogs, setSelectedLogs] = useState<WorkItemLogDto[]>([]);
  const [chainStatus, setChainStatus] = useState<ChainVerificationDto | null>(null);
  const [resolutionText, setResolutionText] = useState('');
  const [newTitle, setNewTitle] = useState('');
  const [newDept, setNewDept] = useState('GENERAL');
  const [newSla, setNewSla] = useState(24);
  const [busy, setBusy] = useState(false);

  const loadAll = async () => {
    setBusy(true);
    try {
      const [itemList, tplList, domList, advList, kpiData, actorList, partnerList, dagList, legacyList, sensorList, packList, resList, govList] = await Promise.all([
        omniworkApi.listItems({ origin: originFilter || undefined, includeItIsms }),
        omniworkApi.listTemplates(),
        omniworkApi.listDomains(),
        omniworkApi.getAdvisor(includeItIsms),
        omniworkApi.getKpi(includeItIsms),
        omniworkApi.listActors(),
        omniworkApi.listPartners(),
        omniworkApi.listDags(),
        omniworkApi.listLegacyConnectors(),
        omniworkApi.listIoTSensors(),
        omniworkApi.listPacks(),
        omniworkApi.listResources(),
        omniworkApi.listGovernanceCases(),
      ]);
      setItems(itemList);
      setTemplates(tplList);
      setDomains(domList);
      setRecommendations(advList);
      setKpi(kpiData);
      setActors(actorList);
      setPartners(partnerList);
      setDags(dagList);
      setLegacyConnectors(legacyList);
      setIotSensors(sensorList);
      setPacks(packList);
      setResources(resList);
      setGovernanceCases(govList);
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => { void loadAll(); }, [originFilter, includeItIsms]);

  const handleQuickCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newTitle.trim()) return;
    await omniworkApi.createItem({
      title: newTitle.trim(),
      sourceOrigin: 'AD_HOC',
      department: newDept,
      visibilityScope: newDept === 'IT' ? 'IT_ISMS_ONLY' : 'TENANT_SHARED',
      slaTargetHours: newSla,
    });
    setNewTitle('');
    await loadAll();
  };

  const handleTransition = async (id: string, status: string, summary?: string) => {
    await omniworkApi.transitionItem(id, { status, note: `${t('items.transitionNote')} ${status}`, resolutionSummary: summary });
    await loadAll();
    if (selectedItem?.id === id) {
      const logs = await omniworkApi.getLogs(id);
      setSelectedLogs(logs);
      setChainStatus(await omniworkApi.verifyChain(id));
    }
  };

  const handleInspectItem = async (item: OrgWorkItemDto) => {
    setSelectedItem(item);
    setResolutionText(item.resolutionSummary || '');
    const [logs, chain] = await Promise.all([omniworkApi.getLogs(item.id), omniworkApi.verifyChain(item.id)]);
    setSelectedLogs(logs);
    setChainStatus(chain);
  };

  const handleToggleStep = async (item: OrgWorkItemDto, idx: number) => {
    const steps: ChecklistStepDto[] = JSON.parse(item.checklistStateJson || '[]');
    if (!steps[idx]) return;
    steps[idx] = { ...steps[idx], done: !steps[idx].done };
    const updated = await omniworkApi.updateChecklist(item.id, steps);
    setSelectedItem(updated);
    await loadAll();
    setSelectedLogs(await omniworkApi.getLogs(item.id));
    setChainStatus(await omniworkApi.verifyChain(item.id));
  };

  const parsedSteps: ChecklistStepDto[] = selectedItem ? JSON.parse(selectedItem.checklistStateJson || '[]') : [];

  return (
    <div className="min-h-screen bg-slate-950 p-4 text-slate-100 md:p-6">
      <div className="mx-auto max-w-7xl space-y-5">
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-slate-800 bg-slate-900/90 p-4">
          <div>
            <h1 className="text-lg font-bold text-white md:text-xl">{t('title')}</h1>
            <p className="text-xs text-slate-400">{t('subtitle')}</p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <span className={`rounded-lg border px-2 py-1 font-mono text-[10px] font-bold ${caps.isNanoLite ? 'border-emerald-500/40 bg-emerald-950/40 text-emerald-300' : 'border-sky-500/40 bg-sky-950/40 text-sky-300'}`}>
              {caps.worldProfile} ({caps.recommendedMemoryBudgetMb}MB)
            </span>
            <LanguageSwitcher />
            <button onClick={() => navigate('/dispatches')} className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-1.5 text-xs hover:bg-slate-700">{t('nav.dispatches')}</button>
            <button onClick={() => navigate('/isms')} className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-1.5 text-xs hover:bg-slate-700">{t('nav.isms')}</button>
            <button onClick={() => navigate('/cskh')} className="inline-flex items-center gap-1 rounded-lg bg-indigo-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-indigo-500">
              <QrCode className="h-3.5 w-3.5" /> {t('nav.cskhPortal')}
            </button>
            <button onClick={() => navigate('/')} className="inline-flex items-center gap-1 rounded-lg border border-slate-700 px-3 py-1.5 text-xs hover:bg-slate-800">
              <Home className="h-3.5 w-3.5" /> {t('nav.home')}
            </button>
          </div>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-800 bg-slate-900/70 p-3">
          <div className="flex flex-wrap items-center gap-2">
            <select value={roleView} onChange={(e) => {
              const r = e.target.value as 'ADMIN' | 'MANAGER' | 'EXECUTOR';
              setRoleView(r);
              if (r === 'EXECUTOR' && section !== 'ITEMS' && section !== 'DAG') setSection('ITEMS');
            }} className="rounded-lg border border-emerald-500/40 bg-slate-950 px-2.5 py-1.5 text-xs font-semibold text-emerald-300">
              <option value="ADMIN">{t('roles.ADMIN')}</option>
              <option value="MANAGER">{t('roles.MANAGER')}</option>
              <option value="EXECUTOR">{t('roles.EXECUTOR')}</option>
            </select>
            <select value={section} onChange={(e) => setSection(e.target.value as 'ITEMS' | 'TEMPLATES' | 'KPI' | 'ECOSYSTEM' | 'DAG' | 'LEGACY' | 'IOT' | 'PACKS' | 'GOVERNANCE')} className="rounded-lg border border-sky-500/40 bg-slate-950 px-3 py-1.5 text-xs font-semibold text-sky-300">
              <option value="ITEMS">{t('sections.ITEMS')}</option>
              {roleView !== 'EXECUTOR' && <option value="TEMPLATES">{t('sections.TEMPLATES')}</option>}
              {roleView !== 'EXECUTOR' && <option value="KPI">{t('sections.KPI')}</option>}
              {roleView === 'ADMIN' && <option value="ECOSYSTEM">{t('sections.ECOSYSTEM')}</option>}
              <option value="DAG">{t('sections.DAG')}</option>
              {roleView !== 'EXECUTOR' && <option value="LEGACY">{t('sections.LEGACY')}</option>}
              {roleView === 'ADMIN' && <option value="IOT">{t('sections.IOT')}</option>}
              {roleView === 'ADMIN' && <option value="PACKS">{t('sections.PACKS')}</option>}
              {roleView !== 'EXECUTOR' && <option value="GOVERNANCE">{t('sections.GOVERNANCE')}</option>}
            </select>
            <select value={originFilter} onChange={(e) => setOriginFilter(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-xs text-slate-200">
              <option value="">{t('filters.allOrigins')}</option>
              <option value="DISPATCH">{t('filters.dispatch')}</option>
              <option value="ITSM">{t('filters.itsm')}</option>
              <option value="SCHEDULED">{t('filters.scheduled')}</option>
              <option value="CSKH">{t('filters.cskh')}</option>
              <option value="AD_HOC">{t('filters.adhoc')}</option>
            </select>
            <label className="inline-flex cursor-pointer items-center gap-1.5 rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-xs">
              <input type="checkbox" checked={includeItIsms} onChange={(e) => setIncludeItIsms(e.target.checked)} />
              <Lock className="h-3 w-3 text-amber-400" /> {t('filters.showItIsms')}
            </label>
          </div>
          <button onClick={() => void loadAll()} disabled={busy} className="inline-flex items-center gap-1 rounded-lg border border-slate-700 px-3 py-1.5 text-xs hover:bg-slate-800">
            <RefreshCw className={`h-3.5 w-3.5 ${busy ? 'animate-spin' : ''}`} /> {t('nav.refresh')}
          </button>
        </div>

        {section === 'KPI' && <OmniWorkKpiSection kpi={kpi} recommendations={recommendations} onRefresh={loadAll} />}
        {section === 'TEMPLATES' && <OmniWorkTemplatesSection templates={templates} domains={domains} onRefresh={loadAll} />}
        {section === 'ECOSYSTEM' && <OmniWorkEcosystemSection actors={actors} partners={partners} onRefresh={loadAll} />}
        {section === 'DAG' && <OmniWorkDagSection dags={dags} domains={domains} onRefresh={loadAll} />}
        {section === 'LEGACY' && <OmniWorkLegacyBridgeSection connectors={legacyConnectors} includeItIsms={includeItIsms} onRefresh={loadAll} />}
        {section === 'IOT' && <OmniWorkIotGeoSection sensors={iotSensors} onRefresh={loadAll} />}
        {section === 'PACKS' && <OmniWorkDomainPacksSection packs={packs} resources={resources} onRefresh={loadAll} />}
        {section === 'GOVERNANCE' && <OmniWorkGovernanceSection cases={governanceCases} onRefresh={loadAll} />}

        {section === 'ITEMS' && (
          <div className="space-y-4">
            <form onSubmit={handleQuickCreate} className="grid grid-cols-1 gap-2 rounded-xl border border-slate-800 bg-slate-900/60 p-3 md:grid-cols-6">
              <input value={newTitle} onChange={(e) => setNewTitle(e.target.value)} placeholder={t('items.quickPlaceholder')} className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-1.5 text-xs text-white md:col-span-3" />
              <select value={newDept} onChange={(e) => setNewDept(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
                {domains.length > 0 ? domains.map((d) => <option key={d.code} value={d.code}>{d.name}</option>) : <option value="GENERAL">{t('items.general')}</option>}
              </select>
              <input type="number" min={1} value={newSla} onChange={(e) => setNewSla(Number(e.target.value) || 24)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" />
              <button type="submit" className="inline-flex items-center justify-center gap-1 rounded-lg bg-sky-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-sky-500">
                <Plus className="h-3.5 w-3.5" /> {t('items.createBtn')}
              </button>
            </form>

            <div className="overflow-x-auto rounded-xl border border-slate-800 bg-slate-900/60">
              <table className="w-full text-start text-xs">
                <thead className="border-b border-slate-800 bg-slate-900 text-slate-400">
                  <tr>
                    <th className="px-3 py-2.5">{t('items.colCode')}</th>
                    <th className="px-3 py-2.5">{t('items.colContent')}</th>
                    <th className="px-3 py-2.5">{t('items.colOwner')}</th>
                    <th className="px-3 py-2.5">{t('items.colSla')}</th>
                    <th className="px-3 py-2.5">{t('items.colAction')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800/70">
                  {items.map((it) => (
                    <tr key={it.id} className="hover:bg-slate-800/40">
                      <td className="px-3 py-2.5 font-mono text-[11px]">
                        <div className="font-semibold text-sky-300">{it.itemCode}</div>
                        <div className="text-slate-400">{it.sourceOrigin}</div>
                        {it.visibilityScope === 'IT_ISMS_ONLY' && (
                          <span className="mt-0.5 inline-flex items-center gap-1 rounded bg-amber-500/20 px-1.5 py-0.5 text-[10px] text-amber-300">
                            <ShieldAlert className="h-2.5 w-2.5" /> IT_ISMS_ONLY
                          </span>
                        )}
                      </td>
                      <td className="px-3 py-2.5">
                        <div className="font-semibold text-white">{it.title}</div>
                        <div className="mt-1 flex items-center gap-2">
                          <div className="h-1.5 w-24 overflow-hidden rounded-full bg-slate-800">
                            <div className="h-full bg-emerald-500" style={{ width: `${it.progressPercent}%` }} />
                          </div>
                          <span className="text-[10px] text-slate-400">{it.progressPercent}%</span>
                        </div>
                      </td>
                      <td className="px-3 py-2.5 text-[11px] text-slate-300">
                        <div>{it.department} · {it.orgTier}</div>
                        <div className="text-slate-400">{it.assigneeName || 'Auto'}</div>
                      </td>
                      <td className="px-3 py-2.5">
                        <span className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-semibold ${SLA_BADGE[it.slaState] || 'bg-slate-800 text-slate-300'}`}>
                          <Clock className="h-3 w-3" /> {it.slaState} ({it.slaTargetHours}h)
                        </span>
                        {it.pausedMinutes > 0 && <div className="mt-0.5 text-[10px] text-slate-400">Paused: {it.pausedMinutes}m</div>}
                      </td>
                      <td className="px-3 py-2.5">
                        <div className="flex flex-wrap items-center gap-1.5">
                          <span className="rounded bg-slate-800 px-2 py-0.5 text-[10px] font-semibold text-slate-200">{it.status}</span>
                          {(it.status === 'OPEN' || it.status === 'BLOCKED') && (
                            <button onClick={() => void handleTransition(it.id, 'IN_PROGRESS')} className="rounded bg-indigo-600/80 px-2 py-0.5 text-[10px] text-white hover:bg-indigo-500">{t('items.startProcess')}</button>
                          )}
                          {it.status === 'IN_PROGRESS' && (
                            <button onClick={() => void handleTransition(it.id, 'BLOCKED')} className="inline-flex items-center gap-0.5 rounded bg-slate-700 px-2 py-0.5 text-[10px] text-amber-200 hover:bg-slate-600">
                              <PauseCircle className="h-3 w-3" /> {t('items.pauseSla')}
                            </button>
                          )}
                          {it.status !== 'RESOLVED' && it.status !== 'CLOSED' && (
                            <button onClick={() => void handleTransition(it.id, 'RESOLVED', t('items.resolvedNote'))} className="inline-flex items-center gap-0.5 rounded bg-emerald-600/80 px-2 py-0.5 text-[10px] text-white hover:bg-emerald-500">
                              <CheckCircle2 className="h-3 w-3" /> {t('items.resolve')}
                            </button>
                          )}
                          {it.hitlRequired && !it.hitlApprovedBy && (
                            <button onClick={() => void omniworkApi.approveHitl(it.id).then(loadAll)} className="rounded bg-amber-600 px-2 py-0.5 text-[10px] font-bold text-white hover:bg-amber-500">
                              {t('items.hitlApprove')}
                            </button>
                          )}
                          <button onClick={() => void handleInspectItem(it)} className="inline-flex items-center gap-0.5 rounded border border-slate-700 px-2 py-0.5 text-[10px] text-slate-300 hover:bg-slate-800">
                            <FileText className="h-3 w-3" /> {t('items.inspectBtn')}
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {selectedItem && (
              <div className="grid grid-cols-1 gap-4 rounded-xl border border-slate-800 bg-slate-900/90 p-4 md:grid-cols-2">
                <div className="space-y-3">
                  <h4 className="text-xs font-bold text-sky-300">{t('items.checklistTitle')} — {selectedItem.itemCode}</h4>
                  <div className="space-y-1.5">
                    {parsedSteps.map((s, idx) => (
                      <label key={idx} className="flex cursor-pointer items-center gap-2 rounded-lg border border-slate-800 bg-slate-950 px-3 py-2 text-xs">
                        <input type="checkbox" checked={s.done} onChange={() => void handleToggleStep(selectedItem, idx)} />
                        <span className={s.done ? 'text-emerald-300 line-through' : 'text-slate-200'}>{s.title}</span>
                      </label>
                    ))}
                  </div>
                  <div className="flex gap-2">
                    <input value={resolutionText} onChange={(e) => setResolutionText(e.target.value)} placeholder={t('items.resolutionPlaceholder')} className="flex-1 rounded-lg border border-slate-700 bg-slate-950 px-3 py-1.5 text-xs text-white" />
                    <button onClick={() => void handleTransition(selectedItem.id, 'RESOLVED', resolutionText)} className="rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-500">{t('items.acceptBtn')}</button>
                  </div>
                </div>

                <div className="space-y-2">
                  <div className="flex items-center justify-between">
                    <h4 className="text-xs font-bold text-white">{t('items.hashChainTitle')}</h4>
                    {chainStatus && (
                      <span className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-bold ${chainStatus.isValid ? 'bg-emerald-500/20 text-emerald-300' : 'bg-rose-500/20 text-rose-300'}`}>
                        <ShieldCheck className="h-3 w-3" /> {chainStatus.message}
                      </span>
                    )}
                  </div>
                  <div className="max-h-48 space-y-1.5 overflow-y-auto">
                    {selectedLogs.map((l) => (
                      <div key={l.id} className="rounded-lg border border-slate-800 bg-slate-950/70 px-3 py-2 text-[11px]">
                        <div><span className="font-semibold text-emerald-300">[{l.actionType}]</span> {l.note}</div>
                        <div className="mt-0.5 font-mono text-[10px] text-slate-500">Prev: {l.prevSeal.slice(0, 10)} → Seal: {l.auditSeal.slice(0, 10)}</div>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  );
};
