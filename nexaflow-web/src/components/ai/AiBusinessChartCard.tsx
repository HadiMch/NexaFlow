import { useState } from "react";
import type { AiBusinessChart } from "../../types/aiBusinessInsights";

interface AiBusinessChartCardProps {
  chart: AiBusinessChart;
}

export default function AiBusinessChartCard({
  chart,
}: AiBusinessChartCardProps) {
  const [selected, setSelected] = useState<number | null>(null);

  const maximum = Math.max(
    1,
    ...chart.points.map((point) => point.value),
  );

  const format = new Intl.NumberFormat(undefined, {
    maximumFractionDigits: 2,
  });

  return (
    <section className="nf-ai-insight-chart">
      <h3>{chart.title}</h3>

      {chart.points.every((point) => point.value === 0) && (
        <p className="nf-ai-insight-empty">
          No recorded values in this snapshot.
        </p>
      )}

      {chart.points.map((point, index) => (
        <button
          key={point.label}
          type="button"
          className="nf-ai-chart-row nf-focusable"
          aria-pressed={selected === index}
          aria-label={`${point.label}: ${format.format(point.value)}`}
          onClick={() =>
            setSelected((previous) =>
              previous === index ? null : index,
            )
          }
        >
          <span className="nf-ai-chart-label">
            {point.label}
          </span>

          <span className="nf-ai-chart-track" aria-hidden="true">
            <span
              className="nf-ai-chart-fill"
              style={{
                width: `${Math.max(0, Math.min(
                  100,
                  point.value / maximum * 100,
                ))}%`,
              }}
            />
          </span>

          <strong>{format.format(point.value)}</strong>
        </button>
      ))}

      {selected !== null && chart.points[selected] && (
        <p className="nf-ai-chart-detail" role="status">
          {chart.points[selected].label}:{" "}
          {format.format(chart.points[selected].value)}
          {" recorded"}
        </p>
      )}
    </section>
  );
}
