import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Coins, Calculator, Download } from 'lucide-react';
import api from '@/services/api';

export const AssetAccountingPanel: React.FC = () => {
  const { t } = useTranslation('smartform');
  const [profiles, setProfiles] = useState<any[]>([]);
  const [journals, setJournals] = useState<any[]>([]);
  const [assetCode, setAssetCode] = useState('ATM-SG-001');
  const [originalCost, setOriginalCost] = useState('650000000');
  const [usefulMonths, setUsefulMonths] = useState('60');
  const [glAsset, setGlAsset] = useState('2113');
  const [msg, setMsg] = useState('');

  const load = async () => {
    try {
      const [pRes, jRes] = await Promise.all([
        api.get('/api/asset-accounting/profiles'),
        api.get('/api/asset-accounting/journals'),
      ]);
      setProfiles(pRes.data || []);
      setJournals(jRes.data || []);
    } catch { /* ignore initial empty */ }
  };

  useEffect(() => { load(); }, []);

  const handleCreateAsset = async () => {
    const res = await api.post('/api/asset-accounting/profiles', {
      assetCode,
      assetName: `Máy ATM/CDM ${assetCode}`,
      unitOfMeasure: 'Máy',
      quantity: 1,
      currencyCode: 'VND',
      exchangeRate: 1,
      originalCost: Number(originalCost) || 0,
      fairMarketValue: Number(originalCost) || 0,
      salvageValue: 0,
      depreciationMethod: 'STRAIGHT_LINE',
      usefulLifeMonths: Number(usefulMonths) || 60,
      totalExpectedUnits: 0,
      accountingClass: 'FIXED_ASSET_TANGIBLE',
      glAssetAccount: glAsset,
      glDeprAccount: '2141',
      glExpenseAccount: '6424',
      costCenterCode: 'CN_SG',
    });
    setMsg(`Asset ${res.data?.profile?.assetCode} saved | NBV=${res.data?.profile?.netBookValue}`);
    await load();
  };

  const handleDepreciate = async (code: string) => {
    const res = await api.post(`/api/asset-accounting/profiles/${code}/depreciate`, { unitsUsed: 0 });
    setMsg(`Depreciated ${code}: -${res.data?.periodDepreciation} | NBV=${res.data?.netBookValue}`);
    await load();
  };

  return (
    <section className="rounded-xl bg-slate-900/70 border border-slate-800 p-4 space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-2 text-sm font-semibold text-amber-300">
          <Coins className="w-4 h-4" /> {t('accountingTitle')}
        </div>
        <a
          href="/api/asset-accounting/journals/export-csv"
          className="px-3 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-xs flex items-center gap-1.5"
        >
          <Download className="w-3.5 h-3.5" /> {t('exportJournalBtn')}
        </a>
      </div>
      {msg && <div className="text-xs text-emerald-400 font-mono">{msg}</div>}
      <div className="grid grid-cols-2 md:grid-cols-5 gap-2 text-xs">
        <input value={assetCode} onChange={e => setAssetCode(e.target.value)} placeholder="AssetCode" className="bg-slate-950 border border-slate-700 rounded px-2 py-1.5" />
        <input value={originalCost} onChange={e => setOriginalCost(e.target.value)} placeholder="OriginalCost" className="bg-slate-950 border border-slate-700 rounded px-2 py-1.5" />
        <input value={usefulMonths} onChange={e => setUsefulMonths(e.target.value)} placeholder="Months" className="bg-slate-950 border border-slate-700 rounded px-2 py-1.5" />
        <input value={glAsset} onChange={e => setGlAsset(e.target.value)} placeholder="GL Account" className="bg-slate-950 border border-slate-700 rounded px-2 py-1.5" />
        <button onClick={handleCreateAsset} className="px-3 py-1.5 rounded bg-amber-600 hover:bg-amber-500 font-semibold">
          {t('registerAssetBtn')}
        </button>
      </div>
      <div className="grid grid-cols-1 md:grid-cols-2 gap-3 text-xs">
        <div className="space-y-1 max-h-36 overflow-y-auto">
          {profiles.map(p => (
            <div key={p.id} className="flex items-center justify-between bg-slate-950/70 border border-slate-800 rounded px-3 py-1.5">
              <span><b>{p.assetCode}</b> ({p.quantity} {p.unitOfMeasure}) | NBV: {Number(p.netBookValue).toLocaleString()} {p.currencyCode}</span>
              <button onClick={() => handleDepreciate(p.assetCode)} className="px-2 py-0.5 rounded bg-indigo-600 hover:bg-indigo-500 flex items-center gap-1">
                <Calculator className="w-3 h-3" /> {t('depreciateBtn')}
              </button>
            </div>
          ))}
        </div>
        <div className="space-y-1 max-h-36 overflow-y-auto font-mono text-[11px]">
          {journals.map(j => (
            <div key={j.id} className="bg-slate-950/70 border border-slate-800 rounded px-2.5 py-1">
              {j.eventType} | Nợ <b>{j.debitAccount}</b> / Có <b>{j.creditAccount}</b> | {Number(j.amount).toLocaleString()} {j.currencyCode}
            </div>
          ))}
        </div>
      </div>
    </section>
  );
};
