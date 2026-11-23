import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Activity, Camera, MapPin, Plus, Radio, Thermometer } from 'lucide-react';
import { omniworkApi, type IoTSensorDto } from './omniworkApi';

interface Props {
  sensors: IoTSensorDto[];
  onRefresh: () => Promise<void>;
}

export const OmniWorkIotGeoSection: React.FC<Props> = ({ sensors, onRefresh }) => {
  const { t } = useTranslation('omniwork');
  const [sensorName, setSensorName] = useState('');
  const [sensorCategory, setSensorCategory] = useState('TEMPERATURE_HUMIDITY');
  const [geoLat, setGeoLat] = useState(21.028511);
  const [geoLng, setGeoLng] = useState(105.804817);
  const [tempVal, setTempVal] = useState(28.5);
  const [humVal, setHumVal] = useState(65);
  const [geoMsg, setGeoMsg] = useState('');
  const [mapUrl, setMapUrl] = useState('');
  const [telemetryMsg, setTelemetryMsg] = useState('');

  const handleAddSensor = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!sensorName.trim()) return;
    await omniworkApi.saveIoTSensor({
      sensorName: sensorName.trim(),
      sensorCategory,
      geoLat,
      geoLng,
      geofenceRadiusMeters: 100,
      thresholds: { maxTemp: 27, maxHumidity: 70, maxDoorOpenMinutes: 5, maxPeople: 30 },
    });
    setSensorName('');
    await onRefresh();
  };

  const handleSimulateTelemetry = async (sensorCode: string, isCamera = false) => {
    const res = await omniworkApi.ingestIoTTelemetry({
      sensorCode,
      metrics: isCamera ? {} : { temp: tempVal, humidity: humVal },
      binaryAlertFlag: isCamera,
      snapshotUrl: isCamera ? 'https://camera-nvr/snapshot-alert.jpg' : undefined,
    });
    setTelemetryMsg(
      res.triggeredWorkItem
        ? `CẢNH BÁO [${res.evaluation.severity}]: ${res.evaluation.alertTitle} → Đã tự tạo việc ${res.triggeredWorkItem.itemCode}!`
        : `OK: ${res.evaluation.alertDetail}`
    );
    await onRefresh();
  };

  const handleMobileGpsCheckin = () => {
    if (!navigator.geolocation) {
      setGeoMsg('Trình duyệt không hỗ trợ GPS.');
      return;
    }
    navigator.geolocation.getCurrentPosition(
      async (pos) => {
        const res = await omniworkApi.verifyGeofence({
          userLat: pos.coords.latitude,
          userLng: pos.coords.longitude,
          siteLat: geoLat,
          siteLng: geoLng,
          radiusMeters: 100,
        });
        setGeoMsg(res.message);
        setMapUrl(res.mapUrl);
      },
      () => setGeoMsg('Không lấy được quyền GPS trên thiết bị.')
    );
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-800 bg-slate-900/70 p-4">
        <div>
          <h3 className="flex items-center gap-2 text-sm font-semibold text-white">
            <Radio className="h-4 w-4 text-emerald-400" />
            {t('iot.title')}
          </h3>
          {geoMsg && (
            <p className="mt-1 text-xs text-sky-300">
              {geoMsg}{' '}
              {mapUrl && (
                <a href={mapUrl} target="_blank" rel="noreferrer" className="underline font-semibold text-emerald-300">
                  {t('iot.openMap')}
                </a>
              )}
            </p>
          )}
          {telemetryMsg && <p className="mt-1 text-xs text-amber-300">{telemetryMsg}</p>}
        </div>
        <button onClick={handleMobileGpsCheckin} className="inline-flex items-center gap-1.5 rounded-lg bg-sky-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-sky-500">
          <MapPin className="h-3.5 w-3.5" /> {t('iot.gpsBtn')}
        </button>
      </div>

      <form onSubmit={handleAddSensor} className="grid grid-cols-1 gap-2 rounded-xl border border-slate-800 bg-slate-900/60 p-4 md:grid-cols-6">
        <input value={sensorName} onChange={(e) => setSensorName(e.target.value)} placeholder={t('iot.sensorNamePh')} className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-1.5 text-xs text-white md:col-span-2" />
        <select value={sensorCategory} onChange={(e) => setSensorCategory(e.target.value)} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white">
          <option value="TEMPERATURE_HUMIDITY">TEMPERATURE_HUMIDITY</option>
          <option value="CAMERA_ACCESS">CAMERA_ACCESS</option>
          <option value="DOOR_CONTACT">DOOR_CONTACT</option>
          <option value="PEOPLE_COUNTER">PEOPLE_COUNTER</option>
          <option value="POWER_UPS">POWER_UPS</option>
        </select>
        <input type="number" step="0.000001" value={geoLat} onChange={(e) => setGeoLat(Number(e.target.value))} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" title="Site Lat" />
        <input type="number" step="0.000001" value={geoLng} onChange={(e) => setGeoLng(Number(e.target.value))} className="rounded-lg border border-slate-700 bg-slate-950 px-2 py-1.5 text-xs text-white" title="Site Lng" />
        <button type="submit" className="inline-flex items-center justify-center gap-1 rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-500">
          <Plus className="h-3.5 w-3.5" /> {t('iot.addBtn')}
        </button>
      </form>

      <div className="flex flex-wrap items-center gap-3 rounded-xl border border-slate-800 bg-slate-900/60 p-3 text-xs">
        <span className="flex items-center gap-1 text-slate-300"><Thermometer className="h-3.5 w-3.5 text-rose-400" /> {t('iot.testTemp')}</span>
        <input type="number" step="0.5" value={tempVal} onChange={(e) => setTempVal(Number(e.target.value))} className="w-20 rounded border border-slate-700 bg-slate-950 px-2 py-1 text-white" />
        <span className="text-slate-300">{t('iot.humidity')}</span>
        <input type="number" value={humVal} onChange={(e) => setHumVal(Number(e.target.value))} className="w-20 rounded border border-slate-700 bg-slate-950 px-2 py-1 text-white" />
      </div>

      <div className="grid grid-cols-1 gap-2 md:grid-cols-2">
        {sensors.map((s) => (
          <div key={s.id} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-800 bg-slate-900/70 p-3 text-xs">
            <div>
              <div className="flex items-center gap-2">
                <span className="font-mono font-bold text-emerald-300">{s.sensorCode}</span>
                <span className="font-semibold text-white">{s.sensorName}</span>
              </div>
              <div className="mt-1 text-[11px] text-slate-400">
                {s.sensorCategory} · GPS: {s.geoLat.toFixed(4)}, {s.geoLng.toFixed(4)} ({s.geofenceRadiusMeters}m) · {s.visibilityScope}
              </div>
            </div>
            <button
              onClick={() => void handleSimulateTelemetry(s.sensorCode, s.sensorCategory === 'CAMERA_ACCESS')}
              className="inline-flex items-center gap-1 rounded-lg bg-amber-600 px-2.5 py-1 text-[11px] font-bold text-white hover:bg-amber-500"
            >
              {s.sensorCategory === 'CAMERA_ACCESS' ? <Camera className="h-3 w-3" /> : <Activity className="h-3 w-3" />}
              {t('iot.sendTelemetry')}
            </button>
          </div>
        ))}
      </div>
    </div>
  );
};
