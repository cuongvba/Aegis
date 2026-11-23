import { useEffect, useState } from 'react';
import { ListChecks, Plus, Save, Trash2 } from 'lucide-react';
import { ismsApi } from './ismsApi';

interface Props {
  assetCode: string;
}

const DEFAULT_SERVER_CHECKS = [
  'Kiểm tra đèn LED ổ đĩa & RAID',
  'Kiểm tra CPU / RAM / Nhiệt độ',
  'Kiểm tra trạng thái Backup & Event Log',
];

export function AssetAd06ChecklistConfig({ assetCode }: Props) {
  const [items, setItems] = useState<string[]>([]);
  const [newItem, setNewItem] = useState('');
  const [savedMsg, setSavedMsg] = useState('');

  useEffect(() => {
    if (!assetCode) return;
    void ismsApi.getAd06Checklists().then((map) => {
      const existing = map[assetCode];
      setItems(existing && existing.length > 0 ? existing : DEFAULT_SERVER_CHECKS);
    }).catch(() => setItems(DEFAULT_SERVER_CHECKS));
  }, [assetCode]);

  const handleAdd = () => {
    if (!newItem.trim()) return;
    setItems((prev) => [...prev, newItem.trim()]);
    setNewItem('');
    setSavedMsg('');
  };

  const handleSave = async () => {
    await ismsApi.saveAd06Checklist(assetCode, items);
    setSavedMsg('Đã lưu danh mục AD-06 cho máy chủ này.');
  };

  return (
    <div className="rounded-xl bg-slate-950/80 border border-amber-500/30 p-3 space-y-2.5">
      <div className="flex items-center justify-between">
        <div className="font-black text-amber-300 flex items-center gap-1.5">
          <ListChecks className="w-4 h-4" /> Cấu hình Quản trị: Danh mục Kiểm tra AD-06 ({assetCode})
        </div>
        <button type="button" onClick={() => void handleSave()} className="inline-flex items-center gap-1 rounded-lg bg-amber-600 px-2.5 py-1 text-[11px] font-bold text-white hover:bg-amber-500">
          <Save className="w-3 h-3" /> Lưu List AD-06
        </button>
      </div>
      <div className="space-y-1.5">
        {items.map((it, idx) => (
          <div key={idx} className="flex items-center justify-between gap-2 rounded-lg bg-slate-900 border border-slate-800 px-2.5 py-1.5">
            <span className="text-slate-200">{idx + 1}. {it}</span>
            <button type="button" onClick={() => setItems((prev) => prev.filter((_, i) => i !== idx))} className="text-rose-400 hover:text-rose-300">
              <Trash2 className="w-3.5 h-3.5" />
            </button>
          </div>
        ))}
      </div>
      <div className="flex gap-2">
        <input
          value={newItem}
          onChange={(e) => setNewItem(e.target.value)}
          placeholder="Thêm mục kiểm tra AD-06 mới (VD: Kiểm tra AD Replication)..."
          className="flex-1 rounded-lg bg-slate-900 border border-slate-700 px-2.5 py-1.5 text-white"
        />
        <button type="button" onClick={handleAdd} className="inline-flex items-center gap-1 rounded-lg bg-slate-800 px-3 py-1.5 font-bold text-sky-300 hover:bg-slate-700">
          <Plus className="w-3.5 h-3.5" /> Thêm
        </button>
      </div>
      {savedMsg && <div className="text-[11px] text-emerald-300 font-semibold">{savedMsg}</div>}
    </div>
  );
}
