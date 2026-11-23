import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Bot, Building2, Cpu, Handshake, Plus, ShieldCheck } from 'lucide-react';
import { omniworkApi, type PartnerAgreementDto, type WorkforceActorDto } from './omniworkApi';

interface Props {
  actors: WorkforceActorDto[];
  partners: PartnerAgreementDto[];
  onRefresh: () => Promise<void>;
}

export const OmniWorkEcosystemSection: React.FC<Props> = ({ actors, partners, onRefresh }) => {
  const { t } = useTranslation('omniwork');
  const [actorName, setActorName] = useState('');
  const [actorType, setActorType] = useState('AI_AGENT');
  const [sponsor, setSponsor] = useState('Trưởng phòng IT');
  const [partnerName, setPartnerName] = useState('');
  const [partnerCode, setPartnerCode] = useState('');
  const [partnerSla, setPartnerSla] = useState(24);
  const [m2mTitle, setM2mTitle] = useState('');
  const [msg, setMsg] = useState('');

  const handleAddActor = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!actorName.trim()) return;
    try {
      await omniworkApi.saveActor({
        displayName: actorName.trim(),
        actorType,
        humanSponsorId: sponsor.trim(),
      });
      setActorName('');
      setMsg(`Đã đăng ký chủ thể ${actorType} (Giám hộ: ${sponsor}).`);
      await onRefresh();
    } catch (err: unknown) {
      setMsg((err as { response?: { data?: { message?: string } } })?.response?.data?.message || 'Lỗi đăng ký chủ thể.');
    }
  };

  const handleAddPartner = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!partnerName.trim() || !partnerCode.trim()) return;
    await omniworkApi.savePartner({
      partnerName: partnerName.trim(),
      partnerTenantCode: partnerCode.trim().toUpperCase(),
      crossOrgSlaHours: partnerSla,
      sharedCustomerScope: 'SHARED_ECOSYSTEM',
    });
    setPartnerName('');
    setPartnerCode('');
    setMsg('Đã ký kết thỏa thuận Đối tác B2B đồng cung ứng.');
    await onRefresh();
  };

  const handleM2MSimulate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!m2mTitle.trim()) return;
    const res = await omniworkApi.submitM2M({
      machineActorId: 'BOT-CUSTOMER-01',
      title: m2mTitle.trim(),
      executorActorType: 'AI_AGENT',
      priority: 'HIGH',
      confidenceScore: 0.91,
    });
    setM2mTitle('');
    setMsg(`M2M Intake [${res.item.itemCode}]: ${res.guard.reason} (HITL: ${res.item.hitlRequired ? 'BẮT BUỘC' : 'Tự động'})`);
    await onRefresh();
  };

  return (
    <div className="space-y-4">
      {msg && <div className="rounded-xl border border-sky-500/30 bg-sky-950/30 px-4 py-2 text-xs text-sky-200">{msg}</div>}

      <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
        <div className="space-y-3 rounded-xl border border-slate-800 bg-slate-900/70 p-4">
          <h3 className="flex items-center gap-2 text-sm font-semibold text-white">
            <Bot className="h-4 w-4 text-violet-400" />
            {t('ecosystem.actorsTitle')}
          </h3>
          <form onSubmit={handleAddActor} className="grid grid-cols-1 gap-2 sm:grid-cols-4">
            <input value={actorName} onChange={(e) => setActorName(e.target.value)} placeholder={t('ecosystem.actorNamePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-xs text-white sm:col-span-2" />
            <select value={actorType} onChange={(e) => setActorType(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
              <option value="AI_AGENT">AI_AGENT</option>
              <option value="ROBOT_EMBODIED">ROBOT_EMBODIED</option>
              <option value="MACHINE_CUSTOMER">MACHINE_CUSTOMER</option>
              <option value="HUMAN_STAFF">HUMAN_STAFF</option>
              <option value="PARTNER_ORG">PARTNER_ORG</option>
            </select>
            <button type="submit" className="inline-flex items-center justify-center gap-1 rounded-lg bg-violet-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-violet-500">
              <Plus className="h-3.5 w-3.5" /> {t('ecosystem.registerBtn')}
            </button>
            <input value={sponsor} onChange={(e) => setSponsor(e.target.value)} placeholder={t('ecosystem.sponsorPh')} className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-xs text-amber-200 sm:col-span-4" />
          </form>
          <div className="space-y-1.5 max-h-48 overflow-y-auto">
            {actors.map((a) => (
              <div key={a.id} className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-950 px-3 py-2 text-xs">
                <div>
                  <span className="font-semibold text-white">{a.displayName}</span>{' '}
                  <span className="rounded bg-violet-500/20 px-1.5 py-0.5 text-[10px] text-violet-300">{a.actorType}</span>
                </div>
                {a.humanSponsorId && <span className="text-[11px] text-emerald-300">{t('ecosystem.sponsorLabel')} {a.humanSponsorId}</span>}
              </div>
            ))}
          </div>
        </div>

        <div className="space-y-3 rounded-xl border border-slate-800 bg-slate-900/70 p-4">
          <h3 className="flex items-center gap-2 text-sm font-semibold text-white">
            <Handshake className="h-4 w-4 text-emerald-400" />
            {t('ecosystem.partnersTitle')}
          </h3>
          <form onSubmit={handleAddPartner} className="grid grid-cols-1 gap-2 sm:grid-cols-4">
            <input value={partnerName} onChange={(e) => setPartnerName(e.target.value)} placeholder={t('ecosystem.partnerNamePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-xs text-white sm:col-span-2" />
            <input value={partnerCode} onChange={(e) => setPartnerCode(e.target.value)} placeholder={t('ecosystem.partnerCodePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-xs text-white" />
            <div className="flex gap-1">
              <input type="number" min={1} value={partnerSla} onChange={(e) => setPartnerSla(Number(e.target.value) || 24)} className="w-14 rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" />
              <button type="submit" className="flex-1 rounded-lg bg-emerald-600 px-2 py-1.5 text-xs font-semibold text-white hover:bg-emerald-500">{t('templates.addBtn')}</button>
            </div>
          </form>
          <div className="space-y-1.5 max-h-48 overflow-y-auto">
            {partners.map((p) => (
              <div key={p.id} className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-950 px-3 py-2 text-xs">
                <div className="flex items-center gap-2">
                  <Building2 className="h-3.5 w-3.5 text-emerald-400" />
                  <span className="font-semibold text-white">{p.partnerName}</span>
                  <span className="font-mono text-[10px] text-sky-300">{p.partnerTenantCode}</span>
                </div>
                <span className="text-[11px] text-slate-400">Cross-SLA: {p.crossOrgSlaHours}h</span>
              </div>
            ))}
          </div>
        </div>
      </div>

      <form onSubmit={handleM2MSimulate} className="flex flex-wrap items-center gap-2 rounded-xl border border-amber-500/30 bg-amber-950/15 p-3">
        <Cpu className="h-4 w-4 text-amber-400" />
        <span className="text-xs font-semibold text-amber-200">{t('ecosystem.m2mLabel')}</span>
        <input value={m2mTitle} onChange={(e) => setM2mTitle(e.target.value)} placeholder={t('ecosystem.m2mPh')} className="flex-1 rounded-lg border border-slate-700 bg-slate-950 px-3 py-1.5 text-xs text-white" />
        <button type="submit" className="inline-flex items-center gap-1 rounded-lg bg-amber-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-amber-500">
          <ShieldCheck className="h-3.5 w-3.5" /> {t('ecosystem.m2mBtn')}
        </button>
      </form>
    </div>
  );
};
