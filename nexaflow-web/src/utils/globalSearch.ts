import { navigationItems } from "../config/navigation";

export type SearchCategory =
  | "Pages"
  | "Customers"
  | "Inventory"
  | "Tasks"
  | "Workspaces"
  | "Settings";

export interface GlobalSearchResult {
  id: string;
  title: string;
  description: string;
  category: SearchCategory;
  path: string;
  keywords?: string[];
  serverScore?: number;
}

export function normalizeSearch(value: string): string {
  return value.trim().normalize("NFKC").toLowerCase();
}

function getSearchScore(
  result: GlobalSearchResult,
  query: string,
): number {
  const term = normalizeSearch(query);

  if (!term) return 0;

  const title = normalizeSearch(result.title);
  const description = normalizeSearch(result.description);

  if (title === term) return 100;
  if (title.startsWith(term)) return 90;
  if (title.split(/\s+/).some((word) => word.startsWith(term))) {
    return 85;
  }
  if (title.includes(term)) return 80;

  if (
    result.keywords?.some(
      (keyword) => normalizeSearch(keyword).includes(term),
    )
  ) {
    return 60;
  }

  if (description.includes(term)) return 40;

  return 0;
}

export function rankSearchResults(
  results: GlobalSearchResult[],
  query: string,
  limit = 30,
): GlobalSearchResult[] {
  const unique = new Map<
    string,
    { result: GlobalSearchResult; score: number }
  >();

  for (const result of results) {
    const score = result.serverScore ?? getSearchScore(result, query);

    if (score === 0) continue;

    const key = `${result.category}:${result.id}`;
    const existing = unique.get(key);

    if (!existing || score > existing.score) {
      unique.set(key, { result, score });
    }
  }

  return [...unique.values()]
    .sort(
      (a, b) =>
        b.score - a.score ||
        a.result.title.localeCompare(b.result.title) ||
        a.result.id.localeCompare(b.result.id),
    )
    .slice(0, limit)
    .map(({ result }) => result);
}

export const pageSearchResults: GlobalSearchResult[] =
  navigationItems.map((item) => ({
    id: item.path,
    title: item.name,
    description: item.description,
    category: "Pages",
    path: item.path,
  }));
