import { useCallback, useEffect, useState } from "react";
import { ChartNoAxesCombined, RefreshCw, X } from "lucide-react";
import { getAiBusinessInsights } from "../../services/aiBusinessInsightsService";
import type { AiBusinessInsights } from "../../types/aiBusinessInsights";
import AiBusinessChartCard from "./AiBusinessChartCard";

interface AiBusinessInsightsPanelProps {
  onClose: () => void;
}

export default function AiBusinessInsightsPanel({
  onClose,
}: AiBusinessInsightsPanelProps) {
  const [data, setData] = useState<AiBusinessInsights | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [revision, setRevision] = useState(0);

  const refresh = useCallback(() => {
    setData(null);
    setLoading(true);
    setError("");
    setRevision((previous) => previous + 1);
  }, []);

  useEffect(() => {
    const controller = new AbortController();

    void getAiBusinessInsights(controller.signal)
      .then((result) => {
        if (!controller.signal.aborted) {
          setData(result);
        }
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setError("Workspace insights could not be loaded.");
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });

    return () => controller.abort();
  }, [revision]);

  const format = new Intl.NumberFormat(undefined, {
    maximumFractionDigits: 2,
  });

  return (
    <section
      className="nf-ai-insights-panel"
      aria-label="Verified workspace insights"
      aria-busy={loading}
    >
      <header className="nf-ai-insights-header">
        <div>
          <div className="nf-ai-insights-heading">
            <ChartNoAxesCombined size={21} aria-hidden="true" />
            <h2>Workspace intelligence</h2>
          </div>
          <p>Verified insights from your current workspace.</p>
        </div>

        <div className="nf-ai-insights-actions">
          <button
            type="button"
            className="nf-ai-icon-button nf-focusable"
            aria-label="Refresh workspace insights"
            disabled={loading}
            onClick={refresh}
          >
            <RefreshCw size={17} />
          </button>

          <button
            type="button"
            className="nf-ai-icon-button nf-focusable"
            aria-label="Close workspace insights"
            onClick={onClose}
          >
            <X size={19} />
          </button>
        </div>
      </header>

      {loading && (
        <p role="status" className="nf-ai-insights-status">
          Analyzing workspace statistics...
        </p>
      )}

      {error && <p role="alert">{error}</p>}

      {!loading && data && (
        <>
          <div className="nf-ai-insights-source">
            <strong>{data.source}</strong>
            <span>
              Snapshot: {new Date(data.generatedAt).toLocaleString()}
            </span>
            <span>No AI provider request was required.</span>
          </div>

          <div className="nf-ai-metrics-grid">
            {data.metrics.map((metric) => (
              <div className="nf-ai-metric-card" key={metric.key}>
                <span>{metric.label}</span>
                <strong>
                  {format.format(metric.value)}
                  {metric.unit === "percent" ? "%" : ""}
                </strong>
                {metric.unit === "workspace_currency" && (
                  <small>Recorded inventory value</small>
                )}
              </div>
            ))}
          </div>

          <div className="nf-ai-insights-charts">
            {data.charts.map((chart) => (
              <AiBusinessChartCard key={chart.key} chart={chart} />
            ))}
          </div>

          <section className="nf-ai-insight-section">
            <h3>Key findings and recommended actions</h3>
            <ul>
              {data.findings.map((finding) => (
                <li key={finding}>{finding}</li>
              ))}
            </ul>
          </section>

          <details className="nf-ai-insight-section">
            <summary>Data sources and limitations</summary>
            <ul>
              {data.limitations.map((limitation) => (
                <li key={limitation}>{limitation}</li>
              ))}
            </ul>
          </details>
        </>
      )}
    </section>
  );
}
