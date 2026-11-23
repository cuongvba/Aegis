import React from 'react';
import { MultimodalEvidenceCell } from './MultimodalEvidenceCell';

export interface Pmc02RowState {
  assetCode: string;
  deviceName: string;
  status: string;
  checkContent: string;
  evidenceSummary: string;
  evidenceDataUrl?: string;
}

interface Props {
  rows: Pmc02RowState[];
  onUpdate: (idx: number, patch: Partial<Pmc02RowState>) => void;
}

export const Pmc02ChecklistTable: React.FC<Props> = ({ rows, onUpdate }) => {
  if (rows.length === 0) return null;

  return (
    <div className="rounded-xl bg-slate-950/75 border border-sky-500/30 p-2.5 space-y-2">
      <div className="flex items-center justify-between">
        <span className="font-black text-sky-300 text-xs">
          Vùng 1 — PMC-02: Danh sách Thiết bị Phòng Máy chủ ({rows.length} thiết bị)
        </span>
        <span className="text-[10px] text-slate-400">Hỗ trợ bằng chứng: Text, Ảnh, Logs, Audio, Video</span>
      </div>

      <div className="overflow-x-auto">
        <table className="w-full text-left text-[11px] border-collapse">
          <thead>
            <tr className="border-b border-slate-800 text-slate-400">
              <th className="py-1.5 px-2 font-bold">Thiết bị</th>
              <th className="py-1.5 px-2 font-bold">Trạng thái</th>
              <th className="py-1.5 px-2 font-bold">Nội dung kiểm tra</th>
              <th className="py-1.5 px-2 font-bold">Kết quả / Bằng chứng</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r, idx) => (
              <tr key={r.assetCode + idx} className="border-b border-slate-900/90 hover:bg-slate-900/40">
                <td className="py-1.5 px-2 font-bold text-white whitespace-nowrap">
                  [{r.assetCode}] {r.deviceName}
                </td>
                <td className="py-1.5 px-2">
                  <select
                    value={r.status}
                    onChange={(e) => onUpdate(idx, { status: e.target.value })}
                    className={`rounded-lg bg-slate-900 border px-2 py-1 font-black ${
                      r.status === 'OK' ? 'border-emerald-500/40 text-emerald-300' : r.status === 'Warn' ? 'border-amber-500/50 text-amber-300' : 'border-rose-500 text-rose-300'
                    }`}
                  >
                    <option value="OK">OK</option>
                    <option value="Warn">Warn</option>
                    <option value="Error">Error</option>
                  </select>
                </td>
                <td className="py-1.5 px-2 min-w-[160px]">
                  <input
                    value={r.checkContent}
                    onChange={(e) => onUpdate(idx, { checkContent: e.target.value })}
                    className="w-full rounded-lg bg-slate-950 border border-slate-800 px-2 py-1 text-slate-200"
                  />
                </td>
                <td className="py-1.5 px-2">
                  <MultimodalEvidenceCell
                    text={r.evidenceSummary}
                    dataUrl={r.evidenceDataUrl}
                    onChange={(evidenceSummary, evidenceDataUrl) => onUpdate(idx, { evidenceSummary, evidenceDataUrl })}
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
};
