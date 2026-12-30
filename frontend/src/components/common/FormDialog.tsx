import { useState } from 'react';
import { Button, DatePicker, Drawer, Input, Modal, SelectPicker } from 'rsuite';
import type { ZodTypeAny } from 'zod';
import { useAction } from './hooks';

export interface Field {
  name: string; label: string;
  type?: 'text' | 'password' | 'number' | 'date' | 'select';
  options?: { label: string; value: string }[];
}
interface Props {
  title: string; fields: Field[]; schema: ZodTypeAny; initial?: object; drawer?: boolean;
  onSubmit: (values: any) => Promise<unknown>; onClose: () => void; onDone?: () => void;
}
const toIso = (d: Date) => new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10);

/** A modal (or drawer) form validated by Zod before anything is sent. */
export default function FormDialog({ title, fields, schema, initial, drawer, onSubmit, onClose, onDone }: Props) {
  const [values, setValues] = useState<Record<string, any>>({ ...initial });
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [busy, setBusy] = useState(false);
  const run = useAction();
  const set = (name: string, value: unknown) => setValues((v) => ({ ...v, [name]: value }));

  const submit = async () => {
    const parsed = schema.safeParse(values);
    if (!parsed.success) {
      setErrors(Object.fromEntries(parsed.error.issues.map((i) => [String(i.path[0]), i.message])));
      return;
    }
    setErrors({});
    setBusy(true);
    const ok = await run(() => onSubmit(parsed.data), 'Đã lưu');
    setBusy(false);
    if (ok) { onDone?.(); onClose(); }
  };

  const Shell: any = drawer ? Drawer : Modal;
  return (
    <Shell open onClose={onClose} size="xs">
      <Shell.Header><Shell.Title>{title}</Shell.Title></Shell.Header>
      <Shell.Body>
        {fields.map((f) => (
          <div className="field" key={f.name}>
            <label htmlFor={f.name}>{f.label}</label>
            {f.type === 'select' ? (
              <SelectPicker id={f.name} block data={f.options ?? []} value={values[f.name] ?? null} onChange={(v) => set(f.name, v ?? undefined)} />
            ) : f.type === 'date' ? (
              <DatePicker id={f.name} block oneTap format="dd/MM/yyyy"
                value={values[f.name] ? new Date(`${values[f.name]}T00:00`) : null} onChange={(d) => set(f.name, d ? toIso(d) : undefined)} />
            ) : (
              <Input id={f.name} type={f.type ?? 'text'} value={values[f.name] ?? ''} onChange={(v) => set(f.name, v)} />
            )}
            {errors[f.name] && <div className="error" role="alert">{errors[f.name]}</div>}
          </div>
        ))}
        <div className="toolbar">
          <Button appearance="primary" loading={busy} onClick={submit}>Lưu</Button>
          <Button appearance="subtle" onClick={onClose}>Hủy</Button>
        </div>
      </Shell.Body>
    </Shell>
  );
}
