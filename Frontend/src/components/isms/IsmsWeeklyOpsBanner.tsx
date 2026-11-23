import { useMemo, useState } from 'react';
import { CalendarDays, AlertCircle, CheckCircle2, ChevronLeft, ChevronRight, Eye, EyeOff } from 'lucide-react';
import { ismsApi, type IsmsIncidentItem } from './ismsApi';
import { type SmartLedgerDoc } from '@/components/ledger/smartLedgerRegistry';

interface Props {
  ledgers: SmartLedgerDoc[];
  incidents: IsmsIncidentItem[];
  totpCode: string;
  onUpdated: (msg: string) => Promise<void>;
}

const MONITOR_ITEMS = [
  { id: 'door', label: '1. Khóa cửa', desc: 'Có khóa cửa? Tình trạng?', source: 'PMC' },
  { id: 'cam', label: '2. Camera giám sát', desc: 'Có đủ, tình trạng, thời gian?', source: 'PMC' },
  { id: 'fire', label: '3. Hệ thống PCCC', desc: 'Có thiết bị? Tình trạng?', source: 'PMC' },
  { id: 'ac', label: '4. Điều hòa & Môi trường', desc: 'Tình trạng, nhiệt độ?', source: 'PMC_TEMP' },
  { id: 'ups', label: '5. Hệ thống UPS', desc: 'Đèn tín hiệu, hoạt động ổn định?', source: 'PMC' },
  { id: 'srv', label: '6. Server / NAS / Mạng', desc: 'Đèn báo, nguồn, kết nối', source: 'PMC' },
  { id: 'ad', label: '7. Hệ thống AD (AD-06)', desc: 'Replication, DNS, DHCP, Kaspersky', source: 'AD' },
  { id: 'bak', label: '8. Sao lưu (PMC-03)', desc: 'Backup Full / Offsite NAS', source: 'BACKUP' },
] as const;

const DAY_NAMES = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];

function getMonday(base: Date, weekOffset: number): Date {
  const d = new Date(base);
  const day = d.getDay();
  const diff = (day === 0 ? -6 : 1 - day) + weekOffset * 7;
  d.setDate(d.getDate() + diff);
  d.setHours(0, 0, 0, 0);
  return d;
}

export function IsmsWeeklyOpsBanner({ ledgers, incidents, totpCode, onUpdated }: Props) {
  const [weekOffset, setWeekOffset] = useState(0);
  const [showGrid, setShowGrid] = useState(true);
  const openIssues = useMemo(() => incidents.filter((i) => i.status !== 'CLOSED_VERIFIED'), [incidents]);

  const weekDays = useMemo(() => {
    const monday = getMonday(new Date(), weekOffset);
    const todayIso = new Date().toISOString().slice(0, 10);
    const pmc01Rows = ledgers.filter((l) => l.id === 'it-pmc-01' || l.kind === 'PMC_SERVER_ROOM').flatMap((l) => l.rows);
    const pmc02Rows = ledgers.filter((l) => l.id === 'it-pmc-02' || l.kind === 'PMC_DEVICE_CHECK').flatMap((l) => l.rows);
    const adRows = ledgers.filter((l) => l.id === 'it-ad-06' || l.kind === 'AD_OPERATIONS_06').flatMap((l) => l.rows);
    const bakRows = ledgers.filter((l) => l.id === 'it-pmc-03' || l.kind === 'PMC_BACKUP_03').flatMap((l) => l.rows);

    return DAY_NAMES.map((dayName, idx) => {
      const d = new Date(monday);
      d.setDate(monday.getDate() + idx);
      const iso = d.toISOString().slice(0, 10);
      const p1 = pmc01Rows.filter((r) => (r.cells?.dueDate || '').startsWith(iso));
      const p2 = pmc02Rows.filter((r) => (r.cells?.dueDate || '').startsWith(iso));
      const ad = adRows.filter((r) => (r.cells?.dueDate || '').startsWith(iso));
      const bk = bakRows.filter((r) => (r.cells?.dueDate || '').startsWith(iso));

      const pmcChecked = p1.length > 0 || p2.length > 0;
      const pmcWarn = [...p1, ...p2].some((r) => /cảnh báo/i.test(r.cells?.status || ''));
      const pmcErr = [...p1, ...p2].some((r) => /lỗi/i.test(r.cells?.status || ''));
      const tempText = p1.find((r) => r.cells?.temp)?.cells?.temp || '';
      const hasPhoto = [...p1, ...p2].some((r) => Boolean(r.cells?.evidence));
      const adWarn = ad.some((r) => /cảnh báo|lỗi/i.test(r.cells?.status || ''));

      return {
        iso,
        dayName,
        shortDate: `${d.getDate()}/${d.getMonth() + 1}`,
        isToday: iso === todayIso,
        pmcStatus: !pmcChecked ? 'NONE' : pmcErr ? 'ERR' : pmcWarn ? 'WARN' : 'OK',
        tempText,
        hasPhoto,
        adStatus: ad.length === 0 ? 'NONE' : adWarn ? 'WARN' : 'OK',
        bakStatus: bk.length === 0 ? 'NONE' : bk.some((r) => /lỗi|cảnh báo/i.test(r.cells?.status || '')) ? 'WARN' : 'OK',
      };
    });
  }, [ledgers, weekOffset]);

  const checkedDays = weekDays.filter((d) => d.pmcStatus !== 'NONE').length;

  const renderCell = (source: string, d: (typeof weekDays)[number]) => {
    const st = source === 'AD' ? d.adStatus : source === 'BACKUP' ? d.bakStatus : d.pmcStatus;
    if (st === 'NONE') return <span className="text-slate-600">—</span>;
    if (st === 'ERR') return <span className="px-1.5 py-0.5 rounded bg-rose-500/20 text-rose-300 font-black">Error</span>;
    if (st === 'WARN') return <span className="px-1.5 py-0.5 rounded bg-amber-500/20 text-amber-300 font-black">Warn</span>;
    if (source === 'PMC_TEMP' && d.tempText) {
      return <span className="text-emerald-300 font-bold text-[10px]">{d.tempText}</span>;
    }
    return <span className="px-1.5 py-0.5 rounded bg-emerald-500/20 text-emerald-300 font-black">OK</span>;
  };

  const handleCloseIssue = async (id: string, title: string) => {
    await ismsApi.closeIncident(id, totpCode.trim() || undefined);
    await onUpdated(`✓ Đã xử lý & đóng vấn đề tồn đọng: ${title}`);
  };

  return (
    <div className="rounded-2xl bg-slate-950/85 border border-slate-800 p-3 space-y-2.5">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex flex-wrap items-center gap-2 font-black text-sky-300 text-xs">
          <CalendarDays className="w-4 h-4" />
          <span>Lịch Giám sát Tuần (Mẫu PMC-02 &amp; AD-06)</span>
          <span className="px-2 py-0.5 rounded-full bg-emerald-500/15 text-emerald-300 text-[10px]">
            {checkedDays}/7 ngày đã kiểm tra
          </span>
        </div>

        <div className="flex items-center gap-1.5 text-[11px]">
          <button onClick={() => setWeekOffset((w) => w - 1)} className="p-1 rounded-lg bg-slate-900 border border-slate-700 text-slate-300 hover:text-white" title="Tuần trước">
            <ChevronLeft className="w-3.5 h-3.5" />
          </button>
          <button onClick={() => setWeekOffset(0)} className="px-2 py-1 rounded-lg bg-slate-900 border border-slate-700 text-slate-200 font-bold">
            {weekDays[0]?.shortDate} – {weekDays[6]?.shortDate}
          </button>
          <button onClick={() => setWeekOffset((w) => w + 1)} className="p-1 rounded-lg bg-slate-900 border border-slate-700 text-slate-300 hover:text-white" title="Tuần sau">
            <ChevronRight className="w-3.5 h-3.5" />
          </button>
          <button onClick={() => setShowGrid((v) => !v)} className="inline-flex items-center gap-1 px-2 py-1 rounded-lg bg-slate-900 border border-slate-700 text-sky-300 font-bold">
            {showGrid ? <><EyeOff className="w-3 h-3" /> Thu gọn</> : <><Eye className="w-3 h-3" /> Xem Lịch</>}
          </button>
        </div>
      </div>

      {showGrid && (
        <div className="overflow-x-auto rounded-xl border border-slate-800">
          <table className="w-full text-left text-[11px] border-collapse">
            <thead>
              <tr className="bg-slate-900/90 border-b border-slate-800 text-slate-300">
                <th className="py-1.5 px-2 font-black whitespace-nowrap">Thiết bị / Hạng mục</th>
                <th className="py-1.5 px-2 font-bold hidden sm:table-cell">Nội dung kiểm tra</th>
                {weekDays.map((d) => (
                  <th key={d.iso} className={`py-1.5 px-1.5 text-center font-black whitespace-nowrap ${d.isToday ? 'bg-sky-500/15 text-sky-300' : ''}`}>
                    <div>{d.dayName} {d.hasPhoto ? '📷' : ''}</div>
                    <div className="text-[9px] font-normal text-slate-400">{d.shortDate}</div>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {MONITOR_ITEMS.map((item) => (
                <tr key={item.id} className="border-b border-slate-900 hover:bg-slate-900/40">
                  <td className="py-1.5 px-2 font-bold text-white whitespace-nowrap">{item.label}</td>
                  <td className="py-1.5 px-2 text-slate-400 hidden sm:table-cell">{item.desc}</td>
                  {weekDays.map((d) => (
                    <td key={d.iso} className={`py-1.5 px-1 text-center ${d.isToday ? 'bg-sky-500/5' : ''}`}>
                      {renderCell(item.source, d)}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {openIssues.length > 0 && (
        <div className="rounded-xl bg-rose-950/35 border border-rose-500/35 p-2.5 space-y-1.5">
          <div className="font-black text-rose-300 text-[11px] flex items-center gap-1.5">
            <AlertCircle className="w-3.5 h-3.5" /> Vấn đề tồn đọng từ hôm trước cần theo dõi &amp; đóng ({openIssues.length})
          </div>
          {openIssues.map((inc) => (
            <div key={inc.id} className="flex flex-wrap items-center justify-between gap-2 rounded-lg bg-slate-950/80 border border-slate-800 px-2.5 py-1.5">
              <div className="min-w-0 flex-1">
                <div className="font-bold text-white text-[11px] truncate">[{inc.severity}] {inc.title}</div>
                <div className="text-[10px] text-slate-400 truncate">{inc.description}</div>
              </div>
              <button
                onClick={() => void handleCloseIssue(inc.id, inc.title)}
                className="inline-flex items-center gap-1 rounded-lg bg-emerald-600 hover:bg-emerald-500 px-2.5 py-1 text-[11px] font-black text-white shrink-0"
              >
                <CheckCircle2 className="w-3 h-3" /> Đóng vấn đề
              </button>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
