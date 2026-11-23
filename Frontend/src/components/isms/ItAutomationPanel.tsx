import React, { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Zap, Wrench, Server, Camera, ChevronDown, ChevronUp } from 'lucide-react';
import { ismsApi, type IsmsAssetItem } from './ismsApi';
import { Pmc02ChecklistTable, type Pmc02RowState } from './Pmc02ChecklistTable';
import { Ad06ServerMatrix, type Ad06CheckRowState } from './Ad06ServerMatrix';
import { MobileCameraQuickScan, type MobileScanOutcome } from './MobileCameraQuickScan';

interface Props {
  totpCode: string;
  assets: IsmsAssetItem[];
  onSuccess: (msg: string) => Promise<void>;
}

type OpType = 'BACKUP_PMC03' | 'CHANGE_PMC04' | 'MAINT_BTTB01' | 'AD_ADMIN_AD06';

function defaultItemsForServer(s: IsmsAssetItem): string[] {
  const txt = `${s.name} ${s.systemName || ''} ${s.controlNote}`.toLowerCase();
  if (txt.includes('rodc') || txt.includes('ad')) {
    return ['Kiểm tra AD Replication & DNS', 'Kiểm tra Dung lượng ổ đĩa (<80%)', 'Kiểm tra Event Viewer Security/System', 'Kiểm tra Kaspersky & Đồng bộ'];
  }
  if (txt.includes('kaspersky') || txt.includes('wsus') || txt.includes('ipcas')) {
    return ['Kiểm tra Kaspersky Security Center & Update', 'Kiểm tra WSUS & Windows Patch', 'Kiểm tra Dung lượng ổ đĩa & RAM', 'Kiểm tra Dịch vụ IPCAS_UPP BR'];
  }
  if (txt.includes('csdl') || txt.includes('sql')) {
    return ['Kiểm tra SQL/Database Service', 'Kiểm tra Dung lượng ổ đĩa Data & Log', 'Kiểm tra Job Sao lưu CSDL gần nhất'];
  }
  if (txt.includes('dfs') || txt.includes('hyper-v')) {
    return ['Kiểm tra Hyper-V Host & Các VM', 'Kiểm tra DFS Replication & Chia sẻ file', 'Kiểm tra Dung lượng RAID / Storage'];
  }
  return ['Kiểm tra Trạng thái OS & CPU/RAM', 'Kiểm tra Dung lượng Ổ đĩa (<80%)', 'Kiểm tra Bảo mật & Antivirus'];
}

async function compressMobilePhoto(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const img = new Image();
      img.onload = () => {
        const scale = Math.min(1, 960 / Math.max(img.width, img.height));
        const canvas = document.createElement('canvas');
        canvas.width = Math.round(img.width * scale);
        canvas.height = Math.round(img.height * scale);
        canvas.getContext('2d')?.drawImage(img, 0, 0, canvas.width, canvas.height);
        resolve(canvas.toDataURL('image/jpeg', 0.72));
      };
      img.onerror = reject;
      img.src = String(reader.result);
    };
    reader.onerror = reject;
    reader.readAsDataURL(file);
  });
}

export const ItAutomationPanel: React.FC<Props> = ({ totpCode, assets, onSuccess }) => {
  const { t } = useTranslation('isms');
  const physicalAssets = assets.filter((a) => a.category === 'PHYSICAL');
  const systemAssets = assets.filter((a) => a.category === 'SYSTEM' || a.category === 'DATA');
  const pmc02Devices = useMemo(() => assets.filter((a) => a.monitoringProfile === 'PMC_02'), [assets]);
  const ad06Servers = useMemo(() => assets.filter((a) => a.monitoringProfile === 'PMC_02_AND_AD_06'), [assets]);

  const [operatorName, setOperatorName] = useState('Cán bộ IT trực');
  const [temperature, setTemperature] = useState('21°C');
  const [humidity, setHumidity] = useState('52%');
  const [evidencePhoto, setEvidencePhoto] = useState('');
  const [customLists, setCustomLists] = useState<Record<string, string[]>>({});
  const [pmcRows, setPmcRows] = useState<Pmc02RowState[]>([]);
  const [adRows, setAdRows] = useState<Ad06CheckRowState[]>([]);
  const [showMatrices, setShowMatrices] = useState(true);

  const [opType, setOpType] = useState<OpType>('BACKUP_PMC03');
  const [selectedAssetId, setSelectedAssetId] = useState('');
  const [targetName, setTargetName] = useState('Hệ thống IPCAS / File Server / AD');
  const [actionDetail, setActionDetail] = useState('Sao lưu Full + đồng bộ NAS Offsite');
  const [backupType, setBackupType] = useState('Full + Offsite NAS');
  const [mode, setMode] = useState('Tại chỗ (Phòng Máy chủ)');
  const [enteredPmc, setEnteredPmc] = useState(true);
  const [showAdHoc, setShowAdHoc] = useState(false);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    void ismsApi.getAd06Checklists().then(setCustomLists).catch(() => {});
  }, []);

  useEffect(() => {
    setPmcRows(
      pmc02Devices.map((d) => ({
        assetCode: d.assetCode || d.id,
        deviceName: d.name,
        status: 'OK',
        checkContent: d.controlNote || 'Tình trạng hoạt động, đèn tín hiệu, nguồn',
        evidenceSummary: '',
      })),
    );
  }, [pmc02Devices]);

  useEffect(() => {
    const nowStr = new Date().toISOString().slice(0, 16).replace('T', ' ');
    const nextAd: Ad06CheckRowState[] = [];
    ad06Servers.forEach((s) => {
      const code = s.assetCode || s.id;
      const list = customLists[code] || defaultItemsForServer(s);
      list.forEach((checkContent) => {
        nextAd.push({
          assetCode: code,
          serverName: s.name,
          checkContent,
          status: 'Bình thường',
          evidenceSummary: '',
          executor: operatorName,
          executedAt: nowStr,
          recommendation: '',
        });
      });
    });
    setAdRows(nextAd);
  }, [ad06Servers, customLists]);

  const handleAddCustomItem = async (assetCode: string, _serverName: string, checkContent: string) => {
    const serverObj = ad06Servers.find((s) => (s.assetCode || s.id) === assetCode);
    const current = customLists[assetCode] || (serverObj ? defaultItemsForServer(serverObj) : []);
    const nextItems = Array.from(new Set([...current, checkContent]));
    await ismsApi.saveAd06Checklist(assetCode, nextItems);
    setCustomLists({ ...customLists, [assetCode]: nextItems });
  };

  const handleRemoveCustomItem = async (assetCode: string, checkContent: string) => {
    const serverObj = ad06Servers.find((s) => (s.assetCode || s.id) === assetCode);
    const current = customLists[assetCode] || (serverObj ? defaultItemsForServer(serverObj) : []);
    const nextItems = current.filter((i) => i !== checkContent);
    await ismsApi.saveAd06Checklist(assetCode, nextItems);
    setCustomLists({ ...customLists, [assetCode]: nextItems });
  };

  const handleDailyCheck = async () => {
    setBusy(true);
    try {
      const hasAnyWarn = pmcRows.some((r) => r.status !== 'OK') || adRows.some((r) => r.status !== 'Bình thường');
      const res = await ismsApi.triggerUnifiedItOperation({
        operationType: 'DAILY_CHECK',
        operatorName,
        targetName: 'Phòng Máy Chủ & AD',
        temperature,
        humidity,
        equipmentHealth: pmcRows.some((r) => r.status === 'Error') ? 'Lỗi phần cứng' : pmcRows.some((r) => r.status === 'Warn') ? 'Cảnh báo nhẹ' : 'Bình thường',
        adHealth: adRows.some((r) => r.status !== 'Bình thường') ? 'Cảnh báo' : 'Bình thường',
        enteredPmc: true,
        evidenceImageBase64: evidencePhoto || undefined,
        pmc02Checks: pmcRows,
        ad06Checks: adRows,
        totpCode: totpCode.trim() || undefined,
      });
      setEvidencePhoto('');
      await onSuccess(
        `⚡ Đã lưu 2 Vùng (${pmcRows.length} TB PMC-02 & ${adRows.length} mục AD-06): ${res.triggeredLedgers.join(' + ')}${hasAnyWarn ? ' + Auto mở Sự cố CAPA' : ''}`,
      );
    } finally {
      setBusy(false);
    }
  };

  const handleOperation = async () => {
    setBusy(true);
    try {
      const res = await ismsApi.triggerUnifiedItOperation({
        operationType: opType,
        operatorName,
        targetName,
        assetId: selectedAssetId || undefined,
        actionDetail,
        temperature,
        humidity,
        backupType,
        mode,
        enteredPmc,
        evidenceImageBase64: evidencePhoto || undefined,
        totpCode: totpCode.trim() || undefined,
      });
      setEvidencePhoto('');
      await onSuccess(`✅ Đã ghi tác vụ & đồng bộ: ${res.triggeredLedgers.join(' + ')}`);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="space-y-3">
      <div className="rounded-2xl bg-gradient-to-r from-sky-950/60 via-slate-950 to-emerald-950/50 border border-sky-500/30 p-3 space-y-2.5">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <div className="font-black text-sky-300 flex items-center gap-1.5 text-sm">
              <Zap className="w-4 h-4 text-amber-400" /> {t('itOps.panelTitle')}
            </div>
            <p className="text-[11px] text-slate-400">
              PMC-02: {pmcRows.length} • AD-06: {ad06Servers.length} ({adRows.length})
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <label className="cursor-pointer inline-flex items-center gap-1.5 rounded-xl bg-indigo-600 hover:bg-indigo-500 px-3 py-1.5 font-black text-white">
              <Camera className="w-4 h-4" /> {t('itOps.mobileScan')}
              <input type="file" accept="image/*" capture="environment" className="hidden" onChange={async (e) => {
                const f = e.target.files?.[0];
                if (f) setEvidencePhoto(await compressMobilePhoto(f));
                e.target.value = '';
              }} />
            </label>
            <button onClick={() => setShowMatrices((v) => !v)} className="rounded-xl bg-slate-800 px-3 py-1.5 font-bold text-slate-200">
              {showMatrices ? '▲ PMC-02 / AD-06' : '▼ PMC-02 / AD-06'}
            </button>
            <button onClick={() => void handleDailyCheck()} disabled={busy} className="inline-flex items-center gap-1.5 rounded-xl bg-emerald-600 hover:bg-emerald-500 px-3.5 py-1.5 font-black text-white shadow-lg">
              <Server className="w-4 h-4" /> {busy ? '...' : `⚡ ${t('itOps.recordBtn')}`}
            </button>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
          <input value={operatorName} onChange={(e) => setOperatorName(e.target.value)} placeholder="Cán bộ IT trực" className="rounded-xl bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
          <input value={temperature} onChange={(e) => setTemperature(e.target.value)} placeholder="Nhiệt độ (21°C)" className="rounded-xl bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
          <input value={humidity} onChange={(e) => setHumidity(e.target.value)} placeholder="Độ ẩm (52%)" className="rounded-xl bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white" />
        </div>

        <MobileCameraQuickScan
          onAnalyzed={(outcome: MobileScanOutcome) => {
            setEvidencePhoto(outcome.dataUrl);
            const kw = outcome.sceneType === 'DOOR' ? 'cửa|khóa'
              : outcome.sceneType === 'CAMERA' ? 'camera'
              : outcome.sceneType === 'THERMOMETER' ? 'điều hòa|nhiệt'
              : 'ups|switch|server|máy chủ|nas';
            const rx = new RegExp(kw, 'i');
            setPmcRows((prev) => prev.map((r, i) => (rx.test(r.deviceName) || (i === 0 && !prev.some((x) => rx.test(x.deviceName))))
              ? { ...r, status: outcome.detectedStatus, evidenceSummary: outcome.summary, evidenceDataUrl: outcome.dataUrl }
              : r));
            if (outcome.sceneType === 'DEVICE_LED' && outcome.detectedStatus !== 'OK') {
              setAdRows((prev) => prev.map((r, i) => i === 0
                ? { ...r, status: outcome.detectedStatus === 'Error' ? 'Lỗi' : 'Cảnh báo nhẹ', evidenceSummary: outcome.summary, evidenceDataUrl: outcome.dataUrl, recommendation: outcome.recommendation }
                : r));
            }
          }}
        />

        {evidencePhoto && (
          <div className="flex items-center gap-3 rounded-xl bg-slate-900/90 border border-indigo-500/40 p-2">
            <img src={evidencePhoto} alt="Ảnh PMC" className="h-10 w-14 object-cover rounded border border-slate-700" />
            <span className="text-[11px] text-indigo-200 font-semibold flex-1">Đã đính kèm ảnh tổng quan PMC-01.</span>
            <button onClick={() => setEvidencePhoto('')} className="text-xs text-rose-300 font-bold">Xóa</button>
          </div>
        )}

        {showMatrices && (
          <div className="space-y-3 pt-1">
            <Pmc02ChecklistTable
              rows={pmcRows}
              onUpdate={(idx, patch) => setPmcRows((prev) => prev.map((r, i) => (i === idx ? { ...r, ...patch } : r)))}
            />
            <Ad06ServerMatrix
              rows={adRows}
              onUpdate={(idx, patch) => setAdRows((prev) => prev.map((r, i) => (i === idx ? { ...r, ...patch } : r)))}
              onAddCustomItem={handleAddCustomItem}
              onRemoveCustomItem={handleRemoveCustomItem}
            />
          </div>
        )}
      </div>

      {/* TÁC VỤ ĐỊNH KỲ & PHÁT SINH */}
      <div className="rounded-2xl bg-slate-950/70 border border-slate-800 p-3 space-y-2.5">
        <button type="button" onClick={() => setShowAdHoc((v) => !v)} className="w-full flex items-center justify-between gap-2 text-left">
          <span className="font-black text-amber-300 flex items-center gap-1.5 text-xs">
            <Wrench className="w-4 h-4" /> Tác vụ Định kỳ &amp; Phát sinh (PMC-03 / PMC-04 / BTTB-01 / AD-06 • Auto PMC-01)
          </span>
          <span className="inline-flex items-center gap-1 text-[11px] font-bold text-slate-400 shrink-0">
            {showAdHoc ? <>Thu gọn <ChevronUp className="w-3.5 h-3.5" /></> : <>Mở nhập <ChevronDown className="w-3.5 h-3.5" /></>}
          </span>
        </button>

        {showAdHoc && (
          <>
            <div className="flex justify-end">
              <label className="inline-flex items-center gap-1.5 text-xs font-bold text-sky-300 cursor-pointer">
                <input type="checkbox" checked={enteredPmc} onChange={(e) => setEnteredPmc(e.target.checked)} className="accent-sky-500" />
                Có vào Phòng Máy Chủ (Auto ghi PMC-01)
              </label>
            </div>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
              <select value={opType} onChange={(e) => setOpType(e.target.value as OpType)} className="rounded-xl bg-slate-900 border border-amber-500/40 px-3 py-2 font-black text-white">
                <option value="BACKUP_PMC03">💾 Sao lưu Định kỳ (PMC-03)</option>
                <option value="CHANGE_PMC04">🔩 Cài đặt / Lắp đặt / Sửa chữa / Thay thế (PMC-04)</option>
                <option value="MAINT_BTTB01">🛠️ Bảo trì, Bảo hành Thiết bị (BTTB-01)</option>
                <option value="AD_ADMIN_AD06">🛡️ Quản trị AD / Cài đặt Máy chủ (AD-06)</option>
              </select>
              <select value={selectedAssetId} onChange={(e) => {
                setSelectedAssetId(e.target.value);
                const found = assets.find((a) => a.id === e.target.value);
                if (found) setTargetName(`${found.assetCode ? `[${found.assetCode}] ` : ''}${found.name}`);
              }} className="rounded-xl bg-slate-900 border border-slate-700 px-3 py-2 text-emerald-200">
                <option value="">-- Chọn từ Kho Tài sản ({assets.length}) --</option>
                {(opType === 'BACKUP_PMC03' ? systemAssets : physicalAssets).map((a) => (
                  <option key={a.id} value={a.id}>{a.assetCode ? `[${a.assetCode}] ` : ''}{a.name}</option>
                ))}
              </select>
              <input value={targetName} onChange={(e) => setTargetName(e.target.value)} placeholder="Tên hệ thống / thiết bị..." className="rounded-xl bg-slate-900 border border-slate-700 px-3 py-2 text-white" />
            </div>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
              <input value={actionDetail} onChange={(e) => setActionDetail(e.target.value)} placeholder="Nội dung thao tác chi tiết..." className="sm:col-span-2 rounded-xl bg-slate-900 border border-slate-700 px-3 py-2 text-white" />
              {opType === 'BACKUP_PMC03' ? (
                <select value={backupType} onChange={(e) => setBackupType(e.target.value)} className="rounded-xl bg-slate-900 border border-slate-700 px-3 py-2 text-amber-200 font-bold">
                  <option value="Full + Offsite NAS">Full + Offsite NAS</option>
                  <option value="Incremental Daily">Incremental Daily</option>
                  <option value="Snapshot VM">Snapshot VM</option>
                </select>
              ) : (
                <select value={mode} onChange={(e) => setMode(e.target.value)} className="rounded-xl bg-slate-900 border border-slate-700 px-3 py-2 text-amber-200 font-bold">
                  <option value="Tại chỗ (Phòng Máy chủ)">Tại chỗ (Phòng Máy chủ)</option>
                  <option value="Mang ra ngoài">Mang ra ngoài (Auto Mẫu 01/04)</option>
                </select>
              )}
            </div>
            <div className="flex justify-end">
              <button onClick={() => void handleOperation()} disabled={busy} className="rounded-xl bg-sky-600 hover:bg-sky-500 px-5 py-2 font-black text-white">
                {busy ? 'Đang xử lý...' : `Ghi nhận Tác vụ${enteredPmc ? ' + Auto PMC-01' : ''}`}
              </button>
            </div>
          </>
        )}
      </div>
    </div>
  );
};
