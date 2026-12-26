import api from "./api";

export interface BusinessSearchResult {
  category: "Customers" | "Inventory" | "Tasks";
  id: number;
  title: string;
  description: string;
  score: number;
}

export const globalSearchService = {
  async search(
    query: string,
    signal?: AbortSignal,
  ): Promise<BusinessSearchResult[]> {
    const term = query.trim();

    if (!term) return [];

    const response = await api.get<BusinessSearchResult[]>(
      "/search",
      {
        params: { q: term },
        signal,
        timeout: 10_000,
      },
    );

    return response.data;
  },
};
