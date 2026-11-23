import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { CheckCircle2, QrCode, Search, Send, Star } from 'lucide-react';
import { omniworkApi } from '@/components/omniwork/omniworkApi';
import { LanguageSwitcher } from '@/widgets/app-header/LanguageSwitcher';

export const CskhPortalPage: React.FC = () => {
  const { t } = useTranslation('omniwork');
  const [name, setName] = useState('');
  const [contact, setContact] = useState('');
  const [orgTier, setOrgTier] = useState('TRAN_OFFICE');
  const [category, setCategory] = useState('DICH_VU_KHACH_HANG');
  const [priority, setPriority] = useState('MEDIUM');
  const [requesterActorType, setRequesterActorType] = useState('EXTERNAL_CUSTOMER');
  const [referralCode, setReferralCode] = useState('');
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [submitted, setSubmitted] = useState<{ itemCode: string; slaTargetHours: number; assigneeName: string } | null>(null);

  const [trackCode, setTrackCode] = useState('');
  const [tracked, setTracked] = useState<{
    itemCode: string;
    title: string;
    status: string;
    slaState: string;
    assigneeName: string;
    progressPercent: number;
    resolutionSummary: string;
    csatScore?: number | null;
  } | null>(null);
  const [trackError, setTrackError] = useState('');
  const [csatScore, setCsatScore] = useState(5);
  const [csatComment, setCsatComment] = useState('');
  const [csatSaved, setCsatSaved] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim() || !title.trim()) return;
    const res = await omniworkApi.submitCskh({
      customerOrStaffName: name.trim(),
      contactInfo: contact.trim(),
      orgTier,
      category,
      priority,
      requesterActorType,
      referralCode: referralCode.trim(),
      title: title.trim(),
      description: description.trim(),
    });
    setSubmitted(res);
    setTrackCode(res.itemCode);
    setTitle('');
    setDescription('');
  };

  const handleTrack = async (e: React.FormEvent) => {
    e.preventDefault();
    setTrackError('');
    setTracked(null);
    setCsatSaved(false);
    if (!trackCode.trim()) return;
    try {
      setTracked(await omniworkApi.trackCskh(trackCode.trim()));
    } catch {
      setTrackError(t('cskh.notFound'));
    }
  };

  const handleRate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!tracked) return;
    await omniworkApi.rateCskh({ itemCode: tracked.itemCode, score: csatScore, comment: csatComment });
    setCsatSaved(true);
    setTracked(await omniworkApi.trackCskh(tracked.itemCode));
  };

  return (
    <div className="min-h-screen bg-slate-950 px-4 py-6 text-slate-100">
      <div className="mx-auto max-w-xl space-y-5">
        <div className="flex justify-end">
          <LanguageSwitcher />
        </div>
        <div className="rounded-2xl border border-indigo-500/30 bg-slate-900 p-5 text-center">
          <div className="mx-auto mb-2 flex h-11 w-11 items-center justify-center rounded-xl bg-indigo-600/20 text-indigo-300">
            <QrCode className="h-6 w-6" />
          </div>
          <h1 className="text-lg font-bold text-white">{t('cskh.title')}</h1>
          <p className="mt-1 text-xs text-slate-400">{t('cskh.subtitle')}</p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-3 rounded-2xl border border-slate-800 bg-slate-900/90 p-5">
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <input required value={name} onChange={(e) => setName(e.target.value)} placeholder={t('cskh.namePh')} className="rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white" />
            <input value={contact} onChange={(e) => setContact(e.target.value)} placeholder={t('cskh.contactPh')} className="rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white" />
          </div>
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <select value={requesterActorType} onChange={(e) => setRequesterActorType(e.target.value)} className="rounded-xl border border-slate-700 bg-slate-950 px-2.5 py-2 text-xs text-sky-300 font-semibold">
              <option value="EXTERNAL_CUSTOMER">{t('cskh.extCust')}</option>
              <option value="INTERNAL_CUSTOMER">{t('cskh.intCust')}</option>
            </select>
            <input value={referralCode} onChange={(e) => setReferralCode(e.target.value)} placeholder={t('cskh.refPh')} className="rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white" />
          </div>
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
            <select value={orgTier} onChange={(e) => setOrgTier(e.target.value)} className="rounded-xl border border-slate-700 bg-slate-950 px-2.5 py-2 text-xs text-white">
              <option value="TRAN_OFFICE">TRAN_OFFICE</option>
              <option value="BR_L2">BR_L2</option>
              <option value="BR_L1">BR_L1</option>
              <option value="ORG">ORG</option>
            </select>
            <select value={category} onChange={(e) => setCategory(e.target.value)} className="rounded-xl border border-slate-700 bg-slate-950 px-2.5 py-2 text-xs text-white">
              <option value="DICH_VU_KHACH_HANG">SERVICE_DESK</option>
              <option value="MO_KHOA_TAI_KHOAN">ACCESS_UNLOCK</option>
              <option value="HO_TRO_KY_THUAT">TECH_SUPPORT</option>
              <option value="GOP_Y_CHAT_LUONG">QUALITY_FEEDBACK</option>
            </select>
            <select value={priority} onChange={(e) => setPriority(e.target.value)} className="rounded-xl border border-slate-700 bg-slate-950 px-2.5 py-2 text-xs text-white">
              <option value="MEDIUM">MEDIUM (8h)</option>
              <option value="HIGH">HIGH (4h)</option>
              <option value="CRITICAL">CRITICAL (2h)</option>
            </select>
          </div>
          <input required value={title} onChange={(e) => setTitle(e.target.value)} placeholder={t('cskh.titlePh')} className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white" />
          <textarea rows={3} value={description} onChange={(e) => setDescription(e.target.value)} placeholder={t('cskh.descPh')} className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white" />
          <button type="submit" className="inline-flex w-full items-center justify-center gap-2 rounded-xl bg-indigo-600 py-2.5 text-xs font-bold text-white hover:bg-indigo-500">
            <Send className="h-4 w-4" /> {t('cskh.submitBtn')}
          </button>
        </form>

        {submitted && (
          <div className="rounded-2xl border border-emerald-500/40 bg-emerald-950/30 p-4 text-xs">
            <div className="flex items-center gap-2 font-bold text-emerald-300">
              <CheckCircle2 className="h-4 w-4" /> <span className="font-mono text-sm text-white">{submitted.itemCode}</span>
            </div>
            <p className="mt-1 text-emerald-200/80">SLA: {submitted.slaTargetHours}h · {submitted.assigneeName}</p>
          </div>
        )}

        <form onSubmit={handleTrack} className="space-y-3 rounded-2xl border border-slate-800 bg-slate-900/80 p-4">
          <div className="flex gap-2">
            <input value={trackCode} onChange={(e) => setTrackCode(e.target.value)} placeholder={t('cskh.trackPh')} className="flex-1 rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white" />
            <button type="submit" className="inline-flex items-center gap-1 rounded-xl bg-slate-800 px-3 py-2 text-xs font-semibold text-white hover:bg-slate-700">
              <Search className="h-3.5 w-3.5" /> {t('cskh.trackBtn')}
            </button>
          </div>
          {trackError && <p className="text-xs text-rose-400">{trackError}</p>}
          {tracked && (
            <div className="space-y-2 rounded-xl border border-slate-800 bg-slate-950 p-3 text-xs">
              <div className="font-semibold text-white">{tracked.title}</div>
              <div className="text-slate-400">
                <span className="text-sky-300">{tracked.status}</span> · {tracked.progressPercent}% · {tracked.assigneeName}
              </div>
              {tracked.resolutionSummary && <div className="text-emerald-300">{tracked.resolutionSummary}</div>}
              {(tracked.status === 'RESOLVED' || tracked.status === 'CLOSED') && !tracked.csatScore && (
                <div className="mt-2 space-y-2 border-t border-slate-800 pt-2">
                  <div className="flex items-center gap-1 font-semibold text-amber-300">
                    <Star className="h-3.5 w-3.5" /> {t('cskh.csatPrompt')}
                    {[1, 2, 3, 4, 5].map((s) => (
                      <button type="button" key={s} onClick={() => setCsatScore(s)} className={`ms-1 rounded px-2 py-0.5 ${csatScore >= s ? 'bg-amber-500 text-slate-950 font-bold' : 'bg-slate-800 text-slate-400'}`}>
                        {s}★
                      </button>
                    ))}
                  </div>
                  <div className="flex gap-2">
                    <input value={csatComment} onChange={(e) => setCsatComment(e.target.value)} placeholder={t('cskh.descPh')} className="flex-1 rounded-lg border border-slate-700 bg-slate-900 px-2 py-1 text-xs text-white" />
                    <button type="button" onClick={handleRate} className="rounded-lg bg-amber-500 px-3 py-1 text-xs font-bold text-slate-950">{t('cskh.sendCsat')}</button>
                  </div>
                </div>
              )}
              {(tracked.csatScore || csatSaved) && (
                <div className="text-amber-300">{t('cskh.thanksCsat', { score: tracked.csatScore || csatScore })}</div>
              )}
            </div>
          )}
        </form>
      </div>
    </div>
  );
};
