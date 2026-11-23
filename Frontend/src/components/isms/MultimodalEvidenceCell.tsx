import React from 'react';
import { Paperclip, X } from 'lucide-react';

interface Props {
  text: string;
  dataUrl?: string;
  onChange: (text: string, dataUrl?: string) => void;
  placeholder?: string;
}

async function encodeEvidenceFile(file: File): Promise<{ summary: string; dataUrl: string }> {
  if (file.type.startsWith('image/')) {
    const dataUrl = await new Promise<string>((resolve) => {
      const reader = new FileReader();
      reader.onload = () => {
        const img = new Image();
        img.onload = () => {
          const scale = Math.min(1, 800 / Math.max(img.width, img.height));
          const canvas = document.createElement('canvas');
          canvas.width = Math.round(img.width * scale);
          canvas.height = Math.round(img.height * scale);
          canvas.getContext('2d')?.drawImage(img, 0, 0, canvas.width, canvas.height);
          resolve(canvas.toDataURL('image/jpeg', 0.7));
        };
        img.src = String(reader.result);
      };
      reader.readAsDataURL(file);
    });
    return { summary: `📷 ${file.name}`, dataUrl };
  }

  if (file.name.match(/\.(log|txt|json|csv)$/i)) {
    const snippet = (await file.text()).slice(0, 600);
    return { summary: `📄 ${file.name}: ${snippet.slice(0, 80)}...`, dataUrl: `data:text/plain;charset=utf-8,${encodeURIComponent(snippet)}` };
  }

  const tag = file.type.startsWith('audio/') ? '🔊 Audio' : file.type.startsWith('video/') ? '🎬 Video' : '📎 File';
  return { summary: `${tag}: ${file.name} (${Math.round(file.size / 1024)}KB)`, dataUrl: '' };
}

export const MultimodalEvidenceCell: React.FC<Props> = ({ text, dataUrl, onChange, placeholder = 'Text / Logs / Bằng chứng...' }) => {
  const handleFile = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const { summary, dataUrl: encoded } = await encodeEvidenceFile(file);
    onChange(text ? `${text} | ${summary}` : summary, encoded || dataUrl);
    e.target.value = '';
  };

  return (
    <div className="flex items-center gap-1 min-w-[170px]">
      <input
        value={text}
        onChange={(e) => onChange(e.target.value, dataUrl)}
        placeholder={placeholder}
        className="w-full rounded-lg bg-slate-950 border border-slate-700 px-2 py-1 text-[11px] text-white"
      />
      <label className="cursor-pointer p-1 rounded-lg bg-slate-800 hover:bg-indigo-600 text-slate-300 hover:text-white shrink-0" title="Đính kèm Ảnh, Log, Audio, Video">
        <Paperclip className="w-3.5 h-3.5" />
        <input type="file" accept="image/*,audio/*,video/*,.log,.txt,.json,.csv" className="hidden" onChange={(e) => void handleFile(e)} />
      </label>
      {dataUrl && dataUrl.startsWith('data:image/') && (
        <div className="relative shrink-0">
          <img src={dataUrl} alt="Evidence" className="h-6 w-8 object-cover rounded border border-indigo-500/40" />
          <button type="button" onClick={() => onChange(text, undefined)} className="absolute -top-1 -right-1 bg-slate-900 rounded-full text-rose-400">
            <X className="w-2.5 h-2.5" />
          </button>
        </div>
      )}
    </div>
  );
};
