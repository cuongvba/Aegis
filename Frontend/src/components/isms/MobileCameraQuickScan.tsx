import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Camera, MapPin, UploadCloud } from 'lucide-react';
import { ismsApi } from './ismsApi';
import { mobileOfflineQueue } from './mobileOfflineQueue';

export type MobileScanScene = 'DOOR' | 'CAMERA' | 'THERMOMETER' | 'DEVICE_LED';

export interface MobileScanOutcome {
  sceneType: MobileScanScene;
  detectedStatus: string;
  summary: string;
  recommendation: string;
  dataUrl: string;
}

interface Props {
  onAnalyzed: (outcome: MobileScanOutcome) => void;
}

async function analyzeCanvasTelemetry(file: File): Promise<{
  dataUrl: string;
  redPct: number;
  amberPct: number;
  greenPct: number;
  brightness: number;
}> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const img = new Image();
      img.onload = () => {
        const w = Math.min(240, img.width);
        const h = Math.max(1, Math.round((img.height * w) / img.width));
        const sampleCanvas = document.createElement('canvas');
        sampleCanvas.width = w;
        sampleCanvas.height = h;
        const sCtx = sampleCanvas.getContext('2d');
        sCtx?.drawImage(img, 0, 0, w, h);
        const pixels = sCtx?.getImageData(0, 0, w, h).data || new Uint8ClampedArray();

        let red = 0, amber = 0, green = 0, sumLum = 0;
        const total = Math.max(1, pixels.length / 4);
        for (let i = 0; i < pixels.length; i += 4) {
          const r = pixels[i], g = pixels[i + 1], b = pixels[i + 2];
          sumLum += 0.299 * r + 0.587 * g + 0.114 * b;
          if (r > 180 && g < 85 && b < 85) red++;
          else if (r > 185 && g > 120 && b < 85) amber++;
          else if (g > 150 && r < 110 && b < 130) green++;
        }

        const outScale = Math.min(1, 800 / Math.max(img.width, img.height));
        const outCanvas = document.createElement('canvas');
        outCanvas.width = Math.round(img.width * outScale);
        outCanvas.height = Math.round(img.height * outScale);
        outCanvas.getContext('2d')?.drawImage(img, 0, 0, outCanvas.width, outCanvas.height);

        resolve({
          dataUrl: outCanvas.toDataURL('image/jpeg', 0.72),
          redPct: (red * 100) / total,
          amberPct: (amber * 100) / total,
          greenPct: (green * 100) / total,
          brightness: sumLum / total,
        });
      };
      img.onerror = reject;
      img.src = String(reader.result);
    };
    reader.onerror = reject;
    reader.readAsDataURL(file);
  });
}

const SCENES: { key: MobileScanScene; label: string }[] = [
  { key: 'DOOR', label: '🚪 Cửa PMC' },
  { key: 'CAMERA', label: '📹 Camera' },
  { key: 'THERMOMETER', label: '🌡️ Nhiệt/Ẩm kế' },
  { key: 'DEVICE_LED', label: '💡 Đèn Thiết bị (AI LED)' },
];

export const MobileCameraQuickScan: React.FC<Props> = ({ onAnalyzed }) => {
  const { t } = useTranslation('isms');
  const [busyScene, setBusyScene] = useState<string | null>(null);
  const [lastMsg, setLastMsg] = useState('');
  const [geoInfo, setGeoInfo] = useState<{ lat: number; lng: number; mapUrl: string } | null>(null);
  const [offlineCount, setOfflineCount] = useState(() => mobileOfflineQueue.list().length);

  const syncOfflineQueue = async () => {
    const pending = mobileOfflineQueue.list();
    for (const item of pending) {
      try {
        const res = await ismsApi.analyzeHardwarePhoto({
          sceneType: item.sceneType,
          redPct: item.redPct,
          amberPct: item.amberPct,
          greenPct: item.greenPct,
          brightness: item.brightness,
        });
        mobileOfflineQueue.remove(item.id);
        onAnalyzed({
          sceneType: item.sceneType,
          detectedStatus: res.detectedStatus,
          summary: `[Offline Sync] ${res.summary}`,
          recommendation: res.recommendation,
          dataUrl: item.dataUrl,
        });
      } catch {
        break;
      }
    }
    setOfflineCount(mobileOfflineQueue.list().length);
  };

  useEffect(() => {
    const onOnline = () => { void syncOfflineQueue(); };
    window.addEventListener('online', onOnline);
    return () => window.removeEventListener('online', onOnline);
  }, []);

  const handleCaptureGps = () => {
    if (!navigator.geolocation) return;
    navigator.geolocation.getCurrentPosition((pos) => {
      const lat = Number(pos.coords.latitude.toFixed(6));
      const lng = Number(pos.coords.longitude.toFixed(6));
      const mapUrl = `https://www.openstreetmap.org/?mlat=${lat}&mlon=${lng}#map=18/${lat}/${lng}`;
      setGeoInfo({ lat, lng, mapUrl });
      setLastMsg(`GPS: ${lat}, ${lng} (±${Math.round(pos.coords.accuracy)}m)`);
    });
  };

  const handleCapture = async (sceneType: MobileScanScene, e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setBusyScene(sceneType);
    try {
      const tel = await analyzeCanvasTelemetry(file);
      try {
        const res = await ismsApi.analyzeHardwarePhoto({
          sceneType,
          redPct: Number(tel.redPct.toFixed(2)),
          amberPct: Number(tel.amberPct.toFixed(2)),
          greenPct: Number(tel.greenPct.toFixed(2)),
          brightness: Number(tel.brightness.toFixed(1)),
        });
        setLastMsg(res.summary);
        onAnalyzed({
          sceneType,
          detectedStatus: res.detectedStatus,
          summary: res.summary,
          recommendation: res.recommendation,
          dataUrl: tel.dataUrl,
        });
      } catch {
        const count = mobileOfflineQueue.enqueue({
          id: `${Date.now()}`,
          sceneType,
          redPct: Number(tel.redPct.toFixed(2)),
          amberPct: Number(tel.amberPct.toFixed(2)),
          greenPct: Number(tel.greenPct.toFixed(2)),
          brightness: Number(tel.brightness.toFixed(1)),
          dataUrl: tel.dataUrl,
          geoLat: geoInfo?.lat,
          geoLng: geoInfo?.lng,
          capturedAt: new Date().toISOString(),
        });
        setOfflineCount(count);
        setLastMsg(`${t('itOps.offlineSaved')} (${count})`);
      }
    } finally {
      setBusyScene(null);
      e.target.value = '';
    }
  };

  return (
    <div className="rounded-xl bg-slate-950/75 border border-indigo-500/30 p-2.5 space-y-2">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span className="text-[11px] font-black text-indigo-300 flex items-center gap-1.5">
          <Camera className="w-3.5 h-3.5" /> {t('itOps.mobileScan')} (AI/LED Telemetry)
        </span>
        <div className="flex items-center gap-2">
          <button type="button" onClick={handleCaptureGps} className="inline-flex items-center gap-1 rounded-lg bg-sky-600/30 border border-sky-500/40 px-2 py-0.5 text-[10px] font-bold text-sky-200 hover:bg-sky-600/50">
            <MapPin className="w-3 h-3" /> {t('itOps.gpsBtn')}
          </button>
          {geoInfo && (
            <a href={geoInfo.mapUrl} target="_blank" rel="noreferrer" className="text-[10px] underline text-emerald-300 font-bold">
              Bản đồ ({geoInfo.lat}, {geoInfo.lng})
            </a>
          )}
          {offlineCount > 0 && (
            <button type="button" onClick={() => void syncOfflineQueue()} className="inline-flex items-center gap-1 rounded-lg bg-amber-600 px-2 py-0.5 text-[10px] font-bold text-white">
              <UploadCloud className="w-3 h-3" /> Đồng bộ {offlineCount} ảnh Offline
            </button>
          )}
          {lastMsg && <span className="text-[10px] font-bold text-emerald-300">{lastMsg}</span>}
        </div>
      </div>
      <div className="grid grid-cols-2 sm:grid-cols-4 gap-1.5">
        {SCENES.map((s) => (
          <label key={s.key} className="cursor-pointer rounded-xl bg-indigo-600/20 hover:bg-indigo-600/40 border border-indigo-500/40 px-2.5 py-2 text-center text-[11px] font-black text-white">
            {busyScene === s.key ? 'Đang phân tích...' : s.label}
            <input type="file" accept="image/*" capture="environment" className="hidden" onChange={(e) => void handleCapture(s.key, e)} />
          </label>
        ))}
      </div>
    </div>
  );
};
