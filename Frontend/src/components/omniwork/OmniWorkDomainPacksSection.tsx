import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Boxes, CheckCircle2, Navigation, PackagePlus, Sparkles } from 'lucide-react';
import { omniworkApi, type IndustryDomainPackDto, type OmniResourceDto, type OptimizedRouteDto } from './omniworkApi';

interface Props {
  packs: IndustryDomainPackDto[];
  resources: OmniResourceDto[];
  onRefresh: () => Promise<void>;
}

export const OmniWorkDomainPacksSection: React.FC<Props> = ({ packs, resources, onRefresh }) => {
  const { t } = useTranslation('omniwork');
  const [msg, setMsg] = useState('');
  const [resName, setResName] = useState('');
  const [resType, setResType] = useState('SKU_STOCK');
  const [resQty, setResQty] = useState(10);
  const [resMin, setResMin] = useState(5);
  const [routeResult, setRouteResult] = useState<OptimizedRouteDto | null>(null);

  const handleInstallPack = async (packCode: string) => {
    const res = await omniworkApi.installPack(packCode);
    setMsg(`Đã cài đặt gói ${res.packCode}: +${res.domainsAdded} mảng công việc, +${res.templatesAdded} mẫu quy trình định kỳ.`);
    await onRefresh();
  };

  const handleAddResource = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!resName.trim()) return;
    await omniworkApi.saveResource({
      name: resName.trim(),
      resourceType: resType,
      quantityOnHand: resQty,
      minSafetyStock: resMin,
      unit: resType === 'TABLE_ROOM' ? 'Phòng/Bàn' : 'Cái',
    });
    setResName('');
    await onRefresh();
  };

  const handleAdjust = async (id: string, delta: number) => {
    const res = await omniworkApi.adjustResource(id, delta);
    if (res.restockWorkItem) {
      setMsg(`Cảnh báo tồn kho thấp! Tự động sinh phiếu nhập kho ${res.restockWorkItem.itemCode}.`);
    }
    await onRefresh();
  };

  const handleOptimizeDemoRoute = async () => {
    const res = await omniworkApi.optimizeRoute(21.0285, 105.8048, [
      { stopId: 'D1', label: 'Điểm giao A (Hoàn Kiếm)', lat: 21.0288, lng: 105.8525 },
      { stopId: 'D2', label: 'Điểm giao B (Cầu Giấy)', lat: 21.0362, lng: 105.7906 },
      { stopId: 'D3', label: 'Điểm giao C (Đống Đa)', lat: 21.0190, lng: 105.8260 },
    ]);
    setRouteResult(res);
  };

  return (
    <div className="space-y-4">
      {msg && <div className="rounded-xl border border-emerald-500/30 bg-emerald-950/30 px-4 py-2 text-xs text-emerald-200">{msg}</div>}

      <div className="space-y-2 rounded-xl border border-slate-800 bg-slate-900/70 p-4">
        <h3 className="flex items-center gap-2 text-sm font-semibold text-white">
          <Sparkles className="h-4 w-4 text-sky-400" />
          {t('packs.title')}
        </h3>
        <div className="grid grid-cols-1 gap-2 md:grid-cols-3">
          {packs.map((p) => (
            <div key={p.packCode} className="flex flex-col justify-between rounded-xl border border-slate-800 bg-slate-950/70 p-3 text-xs space-y-2">
              <div>
                <div className="font-bold text-sky-300">{p.industryName}</div>
                <p className="mt-1 text-[11px] text-slate-400">{p.description}</p>
              </div>
              <button onClick={() => void handleInstallPack(p.packCode)} className="inline-flex items-center justify-center gap-1 rounded-lg bg-sky-600 px-3 py-1.5 text-[11px] font-bold text-white hover:bg-sky-500">
                <CheckCircle2 className="h-3.5 w-3.5" /> {t('packs.installBtn')}
              </button>
            </div>
          ))}
        </div>
      </div>

      <div className="space-y-3 rounded-xl border border-slate-800 bg-slate-900/70 p-4">
        <h3 className="flex items-center gap-2 text-sm font-semibold text-white">
          <Boxes className="h-4 w-4 text-amber-400" />
          {t('packs.resourcesTitle')}
        </h3>
        <form onSubmit={handleAddResource} className="grid grid-cols-1 gap-2 md:grid-cols-5">
          <input value={resName} onChange={(e) => setResName(e.target.value)} placeholder={t('packs.resNamePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-1.5 text-xs text-white md:col-span-2" />
          <select value={resType} onChange={(e) => setResType(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
            <option value="SKU_STOCK">SKU_STOCK</option>
            <option value="TABLE_ROOM">TABLE_ROOM</option>
            <option value="REPAIR_PART">REPAIR_PART</option>
          </select>
          <div className="flex gap-1">
            <input type="number" value={resQty} onChange={(e) => setResQty(Number(e.target.value))} className="w-1/2 rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" />
            <input type="number" value={resMin} onChange={(e) => setResMin(Number(e.target.value))} className="w-1/2 rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" />
          </div>
          <button type="submit" className="inline-flex items-center justify-center gap-1 rounded-lg bg-amber-600 px-3 py-1.5 text-xs font-bold text-white hover:bg-amber-500">
            <PackagePlus className="h-3.5 w-3.5" /> {t('templates.addBtn')}
          </button>
        </form>
        <div className="grid grid-cols-1 gap-2 md:grid-cols-2">
          {resources.map((r) => (
            <div key={r.id} className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-950 px-3 py-2 text-xs">
              <div>
                <span className="font-semibold text-white">{r.name}</span>{' '}
                <span className="font-mono text-[10px] text-sky-300">[{r.resourceType}]</span>
                <div className="text-[11px] text-slate-400"><strong className="text-white">{r.quantityOnHand}</strong> {r.unit} · {r.status}</div>
              </div>
              <div className="flex gap-1">
                <button onClick={() => void handleAdjust(r.id, -1)} className="rounded bg-slate-800 px-2 py-1 font-bold text-rose-300 hover:bg-slate-700">-1</button>
                <button onClick={() => void handleAdjust(r.id, 1)} className="rounded bg-slate-800 px-2 py-1 font-bold text-emerald-300 hover:bg-slate-700">+1</button>
              </div>
            </div>
          ))}
        </div>
      </div>

      <div className="rounded-xl border border-indigo-500/30 bg-indigo-950/15 p-4 text-xs space-y-2">
        <div className="flex items-center justify-between">
          <span className="flex items-center gap-1.5 font-bold text-indigo-200"><Navigation className="h-4 w-4" /> {t('packs.routeTitle')}</span>
          <button onClick={() => void handleOptimizeDemoRoute()} className="rounded-lg bg-indigo-600 px-3 py-1 font-bold text-white hover:bg-indigo-500">{t('packs.optimizeBtn')}</button>
        </div>
        {routeResult && (
          <div className="text-emerald-300">
            ({routeResult.totalDistanceMeters}m): {routeResult.orderedStops.map((s) => s.label).join(' → ')}
          </div>
        )}
      </div>
    </div>
  );
};
