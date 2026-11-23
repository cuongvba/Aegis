import { useEffect, useState } from 'react';
import { BellRing } from 'lucide-react';
import { ismsApi } from './ismsApi';

export interface ItScheduleItem {
  ledgerId: string;
  ledgerName: string;
  cadence: string;
  cadenceLabel: string;
  lastExecutedAt: string;
  nextDueDate: string;
  daysRemaining: number;
  urgencyStatus: 'OVERDUE' | 'DUE_TODAY' | 'UPCOMING' | 'ON_TRACK' | 'AD_HOC';
}

const CADENCE_OPTIONS = [
  ['AD_HOC', 'Đột xuất'],
  ['DAILY', 'Hàng ngày'],
  ['WEEKLY', 'Hàng tuần'],
  ['BIWEEKLY', '15 ngày'],
  ['MONTHLY', 'Hàng tháng'],
  ['QUARTERLY', 'Hàng quý'],
  ['SEMI_ANNUAL', '6 tháng'],
  ['ANNUAL', 'Hàng năm'],
];

interface Props {
  refreshKey?: number;
  onNotice?: (msg: string) => void;
}

export function IsmsPeriodicReminderBar({ refreshKey = 0, onNotice }: Props) {
  const [items, setItems] = useState<ItScheduleItem[]>([]);

  const load = async () => {
    try {
      setItems(await ismsApi.getItSchedules());
    } catch { /* ignore */ }
  };

  useEffect(() => {
    void load();
  }, [refreshKey]);

  const urgentCount = items.filter((i) => i.urgencyStatus === 'OVERDUE' || i.urgencyStatus === 'DUE_TODAY').length;

  const handleCadenceChange = async (ledgerId: string, cadence: string) => {
    await ismsApi.saveItSchedule(ledgerId, cadence);
    await load();
    onNotice?.(`Đã cập nhật chu kỳ nhắc nhở cho sổ ${ledgerId}.`);
  };

  if (items.length === 0) return null;

  return (
    <div className="rounded-2xl bg-slate-950/85 border border-slate-800 p-3 space-y-2">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="font-black text-amber-300 text-xs flex items-center gap-1.5">
          <BellRing className="w-4 h-4 text-rose-400" /> Nhắc việc Định kỳ 8 Chu kỳ (Tránh quên Sổ IT)
          {urgentCount > 0 && (
            <span className="px-2 py-0.5 rounded-full bg-rose-500/20 border border-rose-500/40 text-rose-300 text-[10px]">
              {urgentCount} sổ cần làm / quá hạn
            </span>
          )}
        </div>
        <span className="text-[10px] text-slate-400">Đột xuất • Ngày • Tuần • 15 ngày • Tháng • Quý • 6 tháng • Năm</span>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-2">
        {items.map((s) => {
          const badgeCls =
            s.urgencyStatus === 'OVERDUE'
              ? 'border-rose-500/50 bg-rose-950/35 text-rose-200'
              : s.urgencyStatus === 'DUE_TODAY'
                ? 'border-amber-500/50 bg-amber-950/35 text-amber-200'
                : s.urgencyStatus === 'UPCOMING'
                  ? 'border-sky-500/40 bg-sky-950/30 text-sky-200'
                  : s.urgencyStatus === 'ON_TRACK'
                    ? 'border-emerald-500/35 bg-emerald-950/25 text-emerald-200'
                    : 'border-slate-800 bg-slate-900/60 text-slate-300';
          const statusLabel =
            s.urgencyStatus === 'OVERDUE'
              ? `Quá hạn ${Math.abs(s.daysRemaining)}d`
              : s.urgencyStatus === 'DUE_TODAY'
                ? 'Đến hạn hôm nay'
                : s.urgencyStatus === 'AD_HOC'
                  ? 'Khi phát sinh'
                  : `Còn ${s.daysRemaining} ngày`;

          return (
            <div key={s.ledgerId} className={`rounded-xl border p-2 space-y-1 text-[11px] ${badgeCls}`}>
              <div className="font-bold truncate" title={s.ledgerName}>{s.ledgerName}</div>
              <div className="flex items-center justify-between gap-1">
                <span className="font-black text-[10px]">{statusLabel}</span>
                <select
                  value={s.cadence}
                  onChange={(e) => void handleCadenceChange(s.ledgerId, e.target.value)}
                  className="rounded-lg bg-slate-950/90 border border-slate-700 px-1.5 py-0.5 text-[10px] font-bold text-white"
                >
                  {CADENCE_OPTIONS.map(([k, lbl]) => (
                    <option key={k} value={k}>{lbl}</option>
                  ))}
                </select>
              </div>
              <div className="text-[10px] opacity-80 truncate">Gần nhất: {s.lastExecutedAt}</div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
