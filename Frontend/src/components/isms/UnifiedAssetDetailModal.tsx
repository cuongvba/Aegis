import { useEffect, useState } from 'react';
import { X, Save, FileText, KeyRound, Network, ExternalLink } from 'lucide-react';
import { Link } from 'react-router-dom';
import { ismsApi } from './ismsApi';
import { AssetAd06ChecklistConfig } from './AssetAd06ChecklistConfig';

interface Props {
  assetCodeOrId: string | null;
  onClose: () => void;
  onSaved: (msg: string) => void;
}

export function UnifiedAssetDetailModal({ assetCodeOrId, onClose, onSaved }: Props) {
  const [loading, setLoading] = useState(false);
  const [asset, setAsset] = useState<any>(null);
  const [attrs, setAttrs] = useState<Record<string, any>>({});
  const [schemas, setSchemas] = useState<any[]>([]);
  const [linkedDispatches, setLinkedDispatches] = useState<any[]>([]);
  const [linkedVaults, setLinkedVaults] = useState<any[]>([]);
  const [relatedAssets, setRelatedAssets] = useState<any[]>([]);

  useEffect(() => {
    if (!assetCodeOrId) return;
    setLoading(true);
    void ismsApi.getUnifiedAssetGraph(assetCodeOrId)
      .then((res) => {
        setAsset(res.asset);
        try { setAttrs(JSON.parse(res.asset?.attributesJson || '{}')); } catch { setAttrs({}); }
        setSchemas(res.schemas || []);
        setLinkedDispatches(res.linkedDispatches || []);
        setLinkedVaults(res.linkedVaults || []);
        setRelatedAssets(res.relatedAssets || []);
      })
      .finally(() => setLoading(false));
  }, [assetCodeOrId]);

  if (!assetCodeOrId) return null;

  const handleSave = async () => {
    if (!asset) return;
    await ismsApi.saveUnifiedAsset({
      ...asset,
      attributesJson: JSON.stringify(attrs),
    });
    onSaved(`Đã cập nhật tài sản hợp nhất [${asset.assetCode}] ${asset.name}.`);
    onClose();
  };

  return (
    <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
      <div className="w-full max-w-3xl max-h-[90vh] overflow-y-auto rounded-2xl bg-slate-900 border border-slate-700 p-5 space-y-4 text-xs shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-800 pb-3">
          <div>
            <div className="text-[11px] font-bold text-sky-400">
              ĐỒ THỊ TÀI SẢN HỢP NHẤT • {asset?.assetType} / {asset?.subType}
            </div>
            <h3 className="text-base font-black text-white">
              {asset ? `[${asset.assetCode}] ${asset.name}` : 'Đang tải đồ thị tài sản...'}
            </h3>
          </div>
          <button onClick={onClose} className="p-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300">
            <X className="w-4 h-4" />
          </button>
        </div>

        {loading && <div className="text-slate-400 py-6 text-center">Đang truy vấn IsmsAssets + JSONB Schema + Đồ thị liên kết...</div>}

        {!loading && asset && (
          <>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <label className="space-y-1">
                <span className="text-slate-400 font-bold">Tên tài sản</span>
                <input value={asset.name || ''} onChange={(e) => setAsset({ ...asset, name: e.target.value })}
                  className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
              </label>
              <label className="space-y-1">
                <span className="text-slate-400 font-bold">Cấp độ / Phân loại</span>
                <input value={asset.classification || ''} onChange={(e) => setAsset({ ...asset, classification: e.target.value })}
                  className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-amber-300 font-bold" />
              </label>
              <label className="space-y-1">
                <span className="text-slate-400 font-bold">Chủ sở hữu / Đơn vị chủ quản</span>
                <input value={asset.ownerUnit || ''} onChange={(e) => setAsset({ ...asset, ownerUnit: e.target.value })}
                  className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
              </label>
              <label className="space-y-1">
                <span className="text-slate-400 font-bold">Bộ phận / Người quản lý</span>
                <input value={asset.custodian || ''} onChange={(e) => setAsset({ ...asset, custodian: e.target.value })}
                  className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
              </label>
              <label className="space-y-1">
                <span className="text-slate-400 font-bold">Nơi lắp đặt / Lưu trữ / URL</span>
                <input value={asset.location || ''} onChange={(e) => setAsset({ ...asset, location: e.target.value })}
                  className="w-full rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
              </label>
              <label className="space-y-1">
                <span className="text-slate-400 font-bold">Ngày / Năm nhập & Tình trạng</span>
                <div className="flex gap-2">
                  <input value={asset.acquiredDate || ''} onChange={(e) => setAsset({ ...asset, acquiredDate: e.target.value })} placeholder="YYYY-MM-DD"
                    className="w-1/2 rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-white" />
                  <input value={asset.status || ''} onChange={(e) => setAsset({ ...asset, status: e.target.value })}
                    className="w-1/2 rounded-xl bg-slate-950 border border-slate-700 px-3 py-2 text-emerald-300 font-bold" />
                </div>
              </label>
            </div>

            {schemas.length > 0 && (
              <div className="rounded-xl bg-slate-950/70 border border-slate-800 p-3 space-y-2.5">
                <div className="font-black text-indigo-300">Thuộc tính Mở rộng (JSONB Schema: {asset.subType})</div>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                  {schemas.map((f) => (
                    <label key={f.fieldKey} className="space-y-1">
                      <span className="text-slate-400 flex items-center justify-between">
                        <span>{f.label}</span>
                        {f.isCustom && <span className="text-[10px] text-emerald-400 font-bold">Custom</span>}
                      </span>
                      {f.dataType === 'boolean' ? (
                        <input type="checkbox" checked={Boolean(attrs[f.fieldKey])}
                          onChange={(e) => setAttrs({ ...attrs, [f.fieldKey]: e.target.checked })} className="h-4 w-4 accent-sky-500" />
                      ) : f.dataType === 'select' && f.options?.length > 0 ? (
                        <select value={attrs[f.fieldKey] ?? ''} onChange={(e) => setAttrs({ ...attrs, [f.fieldKey]: e.target.value })}
                          className="w-full rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white">
                          <option value="">-- Chọn --</option>
                          {f.options.map((o: string) => <option key={o} value={o}>{o}</option>)}
                        </select>
                      ) : (
                        <input value={attrs[f.fieldKey] ?? ''} onChange={(e) => setAttrs({ ...attrs, [f.fieldKey]: e.target.value })}
                          className="w-full rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
                      )}
                    </label>
                  ))}
                </div>
              </div>
            )}

            {(asset.assetType === 'PHYSICAL' || asset.subType === 'SERVER_NET' || attrs.monitoringProfile === 'PMC_02_AND_AD_06') && (
              <AssetAd06ChecklistConfig assetCode={asset.assetCode} />
            )}

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div className="rounded-xl bg-slate-950/70 border border-slate-800 p-3 space-y-1.5">
                <div className="font-black text-amber-300 flex items-center gap-1.5"><FileText className="w-3.5 h-3.5" /> Công văn (/dispatches)</div>
                {linkedDispatches.length === 0 && <div className="text-slate-500">Chưa có công văn liên kết.</div>}
                {linkedDispatches.map((d) => (
                  <Link key={d.id} to="/dispatches" className="block rounded-lg bg-slate-900 border border-slate-800 p-2 hover:border-amber-500/50">
                    <div className="font-bold text-white flex items-center justify-between">
                      <span>{d.dispatchNumber}</span><ExternalLink className="w-3 h-3 text-amber-400" />
                    </div>
                    <div className="text-[11px] text-slate-400 truncate">{d.title}</div>
                  </Link>
                ))}
              </div>

              <div className="rounded-xl bg-slate-950/70 border border-slate-800 p-3 space-y-1.5">
                <div className="font-black text-emerald-300 flex items-center gap-1.5"><KeyRound className="w-3.5 h-3.5" /> Két mật khẩu (/app-vault)</div>
                {linkedVaults.length === 0 && <div className="text-slate-500">Chưa gắn tài khoản két.</div>}
                {linkedVaults.map((v) => (
                  <Link key={v.id} to="/app-vault" className="block rounded-lg bg-slate-900 border border-slate-800 p-2 hover:border-emerald-500/50">
                    <div className="font-bold text-white flex items-center justify-between">
                      <span>{v.appCode} ({v.environment})</span><ExternalLink className="w-3 h-3 text-emerald-400" />
                    </div>
                    <div className="text-[11px] text-slate-400">{v.username} • Xoay {v.rotationDays}d</div>
                  </Link>
                ))}
              </div>

              <div className="rounded-xl bg-slate-950/70 border border-slate-800 p-3 space-y-1.5">
                <div className="font-black text-sky-300 flex items-center gap-1.5"><Network className="w-3.5 h-3.5" /> Tài sản & Hệ thống liên quan</div>
                {relatedAssets.length === 0 && <div className="text-slate-500">Chưa có cạnh đồ thị.</div>}
                {relatedAssets.slice(0, 5).map((r) => (
                  <div key={r.id} className="rounded-lg bg-slate-900 border border-slate-800 p-2">
                    <div className="font-bold text-white truncate">[{r.assetCode}] {r.name}</div>
                    <div className="text-[10px] text-sky-400">{r.relationType} • {r.subType}</div>
                  </div>
                ))}
              </div>
            </div>

            <div className="flex justify-end gap-2 pt-2 border-t border-slate-800">
              <button onClick={onClose} className="px-4 py-2 rounded-xl bg-slate-800 text-slate-300 font-bold">Đóng</button>
              <button onClick={() => void handleSave()} className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-sky-600 hover:bg-sky-500 text-white font-black">
                <Save className="w-4 h-4" /> Lưu Tài sản & JSONB
              </button>
            </div>
          </>
        )}
      </div>
    </div>
  );
}
