interface AiBusinessMetric {
  key: string;
  label: string;
  value: number;
  unit: string;
}

interface AiBusinessChartPoint {
  label: string;
  value: number;
}

export interface AiBusinessChart {
  key: string;
  title: string;
  unit: string;
  points: AiBusinessChartPoint[];
}

export interface AiBusinessInsights {
  generatedAt: string;
  source: string;
  metrics: AiBusinessMetric[];
  charts: AiBusinessChart[];
  findings: string[];
  limitations: string[];
}
