import { memo, useMemo } from 'react';
import type { IkonUiComponentResolver, UiComponentRendererProps } from '@ikonai/sdk-react-ui';
import { useUiNode } from '@ikonai/sdk-react-ui';

const COLORS = ['#6366f1', '#ec4899', '#10b981', '#f59e0b', '#3b82f6', '#8b5cf6', '#ef4444', '#06b6d4'];

const ChartRenderer = memo(function ChartRenderer({ nodeId, context, className }: UiComponentRendererProps) {
  const node = useUiNode(context.store, nodeId);
  if (!node) return null;

  const chartType = (node.props?.['chartType'] as string) ?? 'bar';
  const dataStr = (node.props?.['data'] as string) ?? '[]';
  const seriesStr = (node.props?.['series'] as string) ?? '[]';
  const dataKey = (node.props?.['dataKey'] as string) ?? 'value';
  const nameKey = (node.props?.['nameKey'] as string) ?? 'label';
  const height = (node.props?.['height'] as number) ?? 300;

  const data = useMemo(() => {
    try { return JSON.parse(dataStr) as Record<string, unknown>[]; }
    catch { return []; }
  }, [dataStr]);

  const series = useMemo(() => {
    try { return JSON.parse(seriesStr) as { dataKey: string; color: string; name: string }[]; }
    catch { return []; }
  }, [seriesStr]);

  if (data.length === 0) {
    return <div className={className} style={{ height, display: 'flex', alignItems: 'center', justifyContent: 'center', color: '#9ca3af', fontSize: 14 }}>No data</div>;
  }

  if (chartType === 'pie') {
    return <PieChartSvg data={data} dataKey={dataKey} nameKey={nameKey} height={height} className={className} />;
  }

  const maxVal = Math.max(...data.flatMap(d => series.map(s => Number(d[s.dataKey]) || 0)), 1);

  return (
    <div className={className} style={{ height }}>
      <svg viewBox={`0 0 ${data.length * 60 + 40} ${height}`} width="100%" height={height} style={{ overflow: 'visible' }}>
        {data.map((d, i) => {
          const x = i * 60 + 30;
          const label = String(d['label'] ?? '');

          return (
            <g key={i}>
              {series.map((s, si) => {
                const val = Number(d[s.dataKey]) || 0;
                const barH = (val / maxVal) * (height - 50);
                const barW = Math.max(8, 40 / series.length);
                const barX = x - (series.length * barW) / 2 + si * barW;

                if (chartType === 'line' && i < data.length - 1) {
                  const nextVal = Number(data[i + 1]?.[s.dataKey]) || 0;
                  const y1 = height - 30 - (val / maxVal) * (height - 50);
                  const y2 = height - 30 - (nextVal / maxVal) * (height - 50);
                  return (
                    <g key={`${i}-${si}`}>
                      <line x1={x} y1={y1} x2={x + 60} y2={y2} stroke={s.color} strokeWidth={2} />
                      <circle cx={x} cy={y1} r={3} fill={s.color} />
                    </g>
                  );
                }

                return (
                  <rect key={`${i}-${si}`} x={barX} y={height - 30 - barH} width={barW - 2} height={barH} rx={2} fill={s.color} opacity={0.85} />
                );
              })}
              <text x={x} y={height - 10} textAnchor="middle" fontSize={10} fill="#6b7280">{label.length > 8 ? label.slice(0, 8) + '…' : label}</text>
            </g>
          );
        })}
      </svg>
      {series.length > 1 && (
        <div style={{ display: 'flex', gap: 12, justifyContent: 'center', marginTop: 4 }}>
          {series.map((s, i) => (
            <div key={i} style={{ display: 'flex', alignItems: 'center', gap: 4, fontSize: 11, color: '#6b7280' }}>
              <div style={{ width: 10, height: 10, borderRadius: 2, backgroundColor: s.color }} />
              {s.name}
            </div>
          ))}
        </div>
      )}
    </div>
  );
});

function PieChartSvg({ data, dataKey, nameKey, height, className }: {
  data: Record<string, unknown>[];
  dataKey: string;
  nameKey: string;
  height: number;
  className?: string;
}) {
  const total = data.reduce((sum, d) => sum + (Number(d[dataKey]) || 0), 0);
  if (total === 0) return <div className={className}>No data</div>;

  const cx = height / 2;
  const cy = height / 2;
  const r = height / 2 - 30;
  let cumAngle = -Math.PI / 2;

  return (
    <div className={className} style={{ height }}>
      <svg viewBox={`0 0 ${height} ${height}`} width="100%" height={height}>
        {data.map((d, i) => {
          const val = Number(d[dataKey]) || 0;
          const angle = (val / total) * 2 * Math.PI;
          const startX = cx + r * Math.cos(cumAngle);
          const startY = cy + r * Math.sin(cumAngle);
          cumAngle += angle;
          const endX = cx + r * Math.cos(cumAngle);
          const endY = cy + r * Math.sin(cumAngle);
          const large = angle > Math.PI ? 1 : 0;
          const color = COLORS[i % COLORS.length];
          const label = String(d[nameKey] ?? '');

          return (
            <g key={i}>
              <path d={`M ${cx} ${cy} L ${startX} ${startY} A ${r} ${r} 0 ${large} 1 ${endX} ${endY} Z`} fill={color} opacity={0.85} />
              <text x={cx + (r * 0.65) * Math.cos(cumAngle - angle / 2)} y={cy + (r * 0.65) * Math.sin(cumAngle - angle / 2)} textAnchor="middle" fontSize={10} fill="white" fontWeight="bold">{label.length > 6 ? label.slice(0, 6) : label}</text>
            </g>
          );
        })}
      </svg>
    </div>
  );
}

export function createChartResolver(): IkonUiComponentResolver {
  return (node) => {
    if (node.type !== 'ikon-chart') return undefined;
    return ChartRenderer;
  };
}
