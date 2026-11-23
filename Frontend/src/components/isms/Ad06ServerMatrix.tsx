import React, { useState } from 'react';
import { Plus, Trash2, Server } from 'lucide-react';
import { MultimodalEvidenceCell } from './MultimodalEvidenceCell';

export interface Ad06CheckRowState {
  assetCode: string;
  serverName: string;
  checkContent: string;
  status: string;
  evidenceSummary: string;
  evidenceDataUrl?: string;
  executor: string;
  executedAt: string;
  recommendation: string;
}

interface Props {
  rows: Ad06CheckRowState[];
  onUpdate: (idx: number, patch: Partial<Ad06CheckRowState>) => void;
  onAddCustomItem: (assetCode: string, serverName: string, checkContent: string) => Promise<void>;
  onRemoveCustomItem: (assetCode: string, checkContent: string) => Promise<void>;
}

export const Ad06ServerMatrix: React.FC<Props> = ({ rows, onUpdate, onAddCustomItem, onRemoveCustomItem }) => {
  const [newItemByServer, setNewItemByServer] = useState<Record<string, string>>({});
  if (rows.length === 0) return null;

  const grouped = rows.reduce<Record<string, { serverName: string; items: { row: Ad06CheckRowState; idx: number }[] }>>((acc, row, idx) => {
    if (!acc[row.assetCode]) acc[row.assetCode] = { serverName: row.serverName, items: [] };
    acc[row.assetCode].items.push({ row, idx });
    return acc;
  }, {});

  return (
    <div className="rounded-xl bg-slate-950/75 border border-violet-500/30 p-2.5 space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span className="font-black text-violet-300 text-xs flex items-center gap-1.5">
          <Server className="w-4 h-4" /> Vùng 2 — AD-06: Kiểm tra Sâu theo Máy chủ ({Object.keys(grouped).length} máy chủ)
        </span>
        <span className="text-[10px] text-slate-400">List nội dung kiểm tra được cấu hình tùy biến riêng cho từng thiết bị</span>
      </div>

      {Object.entries(grouped).map(([code, grp]) => (
        <div key={code} className="rounded-xl bg-slate-900/70 border border-slate-800 p-2.5 space-y-2">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div className="font-black text-white text-xs">
              [{code}] {grp.serverName} <span className="text-[10px] text-violet-300 font-normal">({grp.items.length} hạng mục)</span>
            </div>
            <div className="flex items-center gap-1">
              <input
                value={newItemByServer[code] || ''}
                onChange={(e) => setNewItemByServer({ ...newItemByServer, [code]: e.target.value })}
                placeholder="Thêm mục kiểm tra tùy biến..."
                className="rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-[11px] text-white w-48"
              />
              <button
                type="button"
                onClick={async () => {
                  const val = (newItemByServer[code] || '').trim();
                  if (!val) return;
                  await onAddCustomItem(code, grp.serverName, val);
                  setNewItemByServer({ ...newItemByServer, [code]: '' });
                }}
                className="inline-flex items-center gap-1 rounded-lg bg-violet-600 hover:bg-violet-500 px-2 py-1 text-[11px] font-black text-white"
              >
                <Plus className="w-3 h-3" /> Thêm List
              </button>
            </div>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-[11px] border-collapse">
              <thead>
                <tr className="border-b border-slate-800 text-slate-400">
                  <th className="py-1 px-1.5 font-bold">Nội dung kiểm tra</th>
                  <th className="py-1 px-1.5 font-bold">Tình trạng</th>
                  <th className="py-1 px-1.5 font-bold">Kết quả / Bằng chứng</th>
                  <th className="py-1 px-1.5 font-bold">Người thực hiện</th>
                  <th className="py-1 px-1.5 font-bold">Thời gian</th>
                  <th className="py-1 px-1.5 font-bold">Kiến nghị xử lý</th>
                  <th className="py-1 px-1"></th>
                </tr>
              </thead>
              <tbody>
                {grp.items.map(({ row, idx }) => (
                  <tr key={code + row.checkContent + idx} className="border-b border-slate-900">
                    <td className="py-1 px-1.5 text-slate-200 font-semibold min-w-[160px]">{row.checkContent}</td>
                    <td className="py-1 px-1.5">
                      <select
                        value={row.status}
                        onChange={(e) => onUpdate(idx, { status: e.target.value })}
                        className={`rounded-lg bg-slate-950 border px-2 py-1 font-black ${
                          row.status === 'Bình thường' ? 'border-emerald-500/40 text-emerald-300' : row.status === 'Cảnh báo nhẹ' ? 'border-amber-500/50 text-amber-300' : 'border-rose-500 text-rose-300'
                        }`}
                      >
                        <option value="Bình thường">Bình thường</option>
                        <option value="Cảnh báo nhẹ">Cảnh báo nhẹ</option>
                        <option value="Lỗi">Lỗi</option>
                      </select>
                    </td>
                    <td className="py-1 px-1.5">
                      <MultimodalEvidenceCell
                        text={row.evidenceSummary}
                        dataUrl={row.evidenceDataUrl}
                        onChange={(evidenceSummary, evidenceDataUrl) => onUpdate(idx, { evidenceSummary, evidenceDataUrl })}
                      />
                    </td>
                    <td className="py-1 px-1.5">
                      <input value={row.executor} onChange={(e) => onUpdate(idx, { executor: e.target.value })}
                        className="w-28 rounded-lg bg-slate-950 border border-slate-800 px-2 py-1 text-white" />
                    </td>
                    <td className="py-1 px-1.5">
                      <input value={row.executedAt} onChange={(e) => onUpdate(idx, { executedAt: e.target.value })}
                        className="w-28 rounded-lg bg-slate-950 border border-slate-800 px-2 py-1 text-slate-300" />
                    </td>
                    <td className="py-1 px-1.5">
                      <input value={row.recommendation} onChange={(e) => onUpdate(idx, { recommendation: e.target.value })} placeholder="Kiến nghị nếu có..."
                        className="w-36 rounded-lg bg-slate-950 border border-slate-800 px-2 py-1 text-amber-200" />
                    </td>
                    <td className="py-1 px-1">
                      <button type="button" onClick={() => void onRemoveCustomItem(code, row.checkContent)} className="p-1 text-slate-500 hover:text-rose-400" title="Xóa mục khỏi List">
                        <Trash2 className="w-3.5 h-3.5" />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ))}
    </div>
  );
};
