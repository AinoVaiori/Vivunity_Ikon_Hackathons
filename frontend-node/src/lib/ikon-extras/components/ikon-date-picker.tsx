import { memo, useState, useRef, useEffect } from 'react';
import type { IkonUiComponentResolver, UiComponentRendererProps } from '@ikonai/sdk-react-ui';
import { useUiNode } from '@ikonai/sdk-react-ui';

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const DAYS = ['Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa', 'Su'];

const DatePickerRenderer = memo(function DatePickerRenderer({ nodeId, context, className }: UiComponentRendererProps) {
  const node = useUiNode(context.store, nodeId);
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const handler = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false);
    };
    document.addEventListener('mousedown', handler);
    return () => document.removeEventListener('mousedown', handler);
  }, []);

  if (!node) return null;

  const valueStr = node.props?.['value'] as string | undefined;
  const placeholder = (node.props?.['placeholder'] as string) ?? 'Select a date';
  const disabled = node.props?.['disabled'] as boolean | undefined;
  const onDateChangeId = node.props?.['onDateChangeId'] as string | undefined;

  const selected = valueStr ? new Date(valueStr + 'T00:00:00') : null;
  const [viewDate, setViewDate] = useState(() => selected ?? new Date());

  const year = viewDate.getFullYear();
  const month = viewDate.getMonth();
  const firstDay = new Date(year, month, 1);
  const startOffset = (firstDay.getDay() + 6) % 7;
  const daysInMonth = new Date(year, month + 1, 0).getDate();

  const cells: (number | null)[] = [];
  for (let i = 0; i < startOffset; i++) cells.push(null);
  for (let i = 1; i <= daysInMonth; i++) cells.push(i);

  const selectDay = (day: number) => {
    const date = `${year}-${String(month + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
    if (onDateChangeId) {
      context.dispatchAction(onDateChangeId, { date });
    }
    setOpen(false);
  };

  return (
    <div ref={ref} className={className} style={{ position: 'relative', display: 'inline-block' }}>
      <button
        onClick={() => !disabled && setOpen(!open)}
        disabled={disabled ?? false}
        style={{
          padding: '8px 12px', border: '1px solid #d1d5db', borderRadius: 6, fontSize: 14,
          background: 'white', cursor: disabled ? 'not-allowed' : 'pointer', minWidth: 160,
          color: selected ? '#1f2937' : '#9ca3af', textAlign: 'left'
        }}
      >
        {selected ? `${MONTHS[selected.getMonth()]} ${selected.getDate()}, ${selected.getFullYear()}` : placeholder}
      </button>
      {open && (
        <div style={{
          position: 'absolute', top: '100%', left: 0, marginTop: 4, zIndex: 50,
          background: 'white', border: '1px solid #e5e7eb', borderRadius: 8, padding: 12,
          boxShadow: '0 4px 12px rgba(0,0,0,0.1)', width: 260
        }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
            <button onClick={() => setViewDate(new Date(year, month - 1, 1))} style={{ border: 'none', background: 'none', cursor: 'pointer', fontSize: 16 }}>‹</button>
            <span style={{ fontSize: 14, fontWeight: 600 }}>{MONTHS[month]} {year}</span>
            <button onClick={() => setViewDate(new Date(year, month + 1, 1))} style={{ border: 'none', background: 'none', cursor: 'pointer', fontSize: 16 }}>›</button>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(7, 1fr)', gap: 2, textAlign: 'center' }}>
            {DAYS.map(d => <div key={d} style={{ fontSize: 10, color: '#9ca3af', padding: 4 }}>{d}</div>)}
            {cells.map((day, i) => {
              if (day === null) return <div key={`e${i}`} />;
              const isSelected = selected && selected.getDate() === day && selected.getMonth() === month && selected.getFullYear() === year;
              return (
                <button
                  key={day}
                  onClick={() => selectDay(day)}
                  style={{
                    border: 'none', borderRadius: 4, padding: 6, fontSize: 13, cursor: 'pointer',
                    background: isSelected ? '#6366f1' : 'transparent',
                    color: isSelected ? 'white' : '#374151',
                    fontWeight: isSelected ? 600 : 400
                  }}
                >
                  {day}
                </button>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
});

export function createDatePickerResolver(): IkonUiComponentResolver {
  return (node) => {
    if (node.type !== 'ikon-date-picker') return undefined;
    return DatePickerRenderer;
  };
}
