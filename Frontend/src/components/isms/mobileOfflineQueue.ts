export interface QueuedMobileScan {
  id: string;
  sceneType: 'DOOR' | 'CAMERA' | 'THERMOMETER' | 'DEVICE_LED';
  redPct: number;
  amberPct: number;
  greenPct: number;
  brightness: number;
  dataUrl: string;
  geoLat?: number;
  geoLng?: number;
  capturedAt: string;
}

const STORAGE_KEY = 'aegis_mobile_it_offline_scans_v1';

export const mobileOfflineQueue = {
  list(): QueuedMobileScan[] {
    try {
      return JSON.parse(localStorage.getItem(STORAGE_KEY) || '[]');
    } catch {
      return [];
    }
  },
  enqueue(item: QueuedMobileScan): number {
    const next = [...this.list(), item].slice(-20);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
    return next.length;
  },
  remove(id: string): number {
    const next = this.list().filter((x) => x.id !== id);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
    return next.length;
  },
};
