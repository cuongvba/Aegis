import { useEffect, useState } from 'react';
import { X, Plus } from 'lucide-react';
import { ismsApi } from './ismsApi';

interface Props {
  open: boolean;
  onClose: () => void;
  onSaved: (msg: string) => void;
}

const SUB_TYPES = [
  ['INFO_SYSTEM', 'Hệ thống TT (Mẫu 01)'],
  ['INTERNAL_SW', 'Phần mềm (Mẫu 02)'],
  ['APP_CATALOG', 'Ứng dụng (3.App)'],
  ['SERVER_NET', 'Vật lý / Server (Mẫu 03)'],
  ['WORKSTATION_PC', 'Máy trạm PC/Laptop'],
  ['DATA_RECORD', 'Dữ liệu (Mẫu 04)'],
  ['LEGAL_DOC', 'Văn bản Pháp lý'],
];

export function AssetSchemaManagerModal({ open, onClose, onSaved }: Props) {
  const [subType, setSubType] = useState('WORKSTATION_PC');
  const [fields, setFields] = useState<any[]>([]);
  const [fieldKey, setFieldKey] = useState('');
  const [label, setLabel] = useState('');
  const [dataType, setDataType] = useState('text');
  const [excelHeader, setExcelHeader] = useState('');

  const loadSchemas = async (st: string) => {
    const res = await ismsApi.getAssetSchemas(st);
    setFields(res || []);
  };

  useEffect(() => {
    if (open) void loadSchemas(subType);
  }, [open, subType]);

  if (!open) return null;

  const handleAdd = async () => {
    if (!fieldKey.trim() || !label.trim()) return;
    await ismsApi.saveAssetSchema({
      subType,
      fieldKey: fieldKey.trim(),
      label: label.trim(),
      dataType,
      excelHeader: excelHeader.trim() || label.trim(),
      displayOrder: fields.length + 1,
    });
    setFieldKey('');
    setLabel('');
    setExcelHeader('');
    await loadSchemas(subType);
    onSaved(`Đã thêm trường mở rộng [${fieldKey.trim()}] cho nhóm ${subType}.`);
  };

  return (
    <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
      <div className="w-full max-w-2xl rounded-2xl bg-slate-900 border border-slate-700 p-5 space-y-4 text-xs shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-800 pb-3">
          <h3 className="text-base font-black text-white">Cấu hình Trường Mở rộng Đặc thù (Dynamic JSONB Schema)</h3>
          <button onClick={onClose} className="p-1.5 rounded-lg bg-slate-800 text-slate-300"><X className="w-4 h-4" /></button>
        </div>

        <div className="flex flex-wrap gap-1.5">
          {SUB_TYPES.map(([k, lbl]) => (
            <button key={k} onClick={() => setSubType(k)}
              className={`px-2.5 py-1.5 rounded-lg font-bold ${subType === k ? 'bg-indigo-600 text-white' : 'bg-slate-950 text-slate-400'}`}>
              {lbl}
            </button>
          ))}
        </div>

        <div className="max-h-52 overflow-y-auto space-y-1.5">
          {fields.map((f) => (
            <div key={f.fieldKey} className="rounded-lg bg-slate-950 border border-slate-800 px-3 py-2 flex items-center justify-between">
              <div>
                <span className="font-bold text-white">{f.label}</span>
                <span className="ml-2 text-slate-400">({f.fieldKey} • {f.dataType})</span>
              </div>
              <span className="text-[11px] text-indigo-300">Excel: {f.excelHeader || '—'}</span>
            </div>
          ))}
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-4 gap-2 pt-2 border-t border-slate-800">
          <input value={fieldKey} onChange={(e) => setFieldKey(e.target.value)} placeholder="Mã key (vd: maHopDong)"
            className="rounded-xl bg-slate-950 border border-slate-700 px-2.5 py-2 text-white" />
          <input value={label} onChange={(e) => setLabel(e.target.value)} placeholder="Tên hiển thị"
            className="rounded-xl bg-slate-950 border border-slate-700 px-2.5 py-2 text-white" />
          <select value={dataType} onChange={(e) => setDataType(e.target.value)}
            className="rounded-xl bg-slate-950 border border-slate-700 px-2.5 py-2 text-indigo-300 font-bold">
            <option value="text">Text</option>
            <option value="number">Number</option>
            <option value="date">Date</option>
            <option value="boolean">Boolean</option>
            <option value="url">URL</option>
          </select>
          <button onClick={() => void handleAdd()}
            className="inline-flex items-center justify-center gap-1 rounded-xl bg-indigo-600 hover:bg-indigo-500 px-3 py-2 font-black text-white">
            <Plus className="w-4 h-4" /> Thêm trường
          </button>
        </div>
      </div>
    </div>
  );
}
