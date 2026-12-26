import { describe, expect, it } from "vitest";

import {
  normalizeSearch,
  pageSearchResults,
  rankSearchResults,
} from "../globalSearch";

import type { GlobalSearchResult } from "../globalSearch";

const account: GlobalSearchResult = {
  id: "/account",
  title: "Account",
  description: "Personal settings",
  category: "Pages",
  path: "/account",
};

describe("Global search", () => {
  it("normalizes case and whitespace", () => {
    expect(normalizeSearch("  ACC  ")).toBe("acc");
  });

  it("matches partial page names", () => {
    const results = rankSearchResults(
      pageSearchResults,
      "acc",
    );

    expect(results.some(
      (result) => result.path === "/account",
    )).toBe(true);
  });

  it("matches case insensitively", () => {
    expect(rankSearchResults([account], "ACC"))
      .toEqual([account]);
  });

  it("does not duplicate the same entity", () => {
    expect(rankSearchResults(
      [account, account, account],
      "acc",
    )).toHaveLength(1);
  });

  it("preserves distinct records sharing the same name", () => {
    const customers: GlobalSearchResult[] = [
      {
        ...account,
        id: "1",
        category: "Customers",
      },
      {
        ...account,
        id: "2",
        category: "Customers",
      },
    ];

    expect(rankSearchResults(customers, "acc"))
      .toHaveLength(2);
  });

  it("ranks exact matches before partial matches", () => {
    const partial = {
      ...account,
      id: "2",
      title: "Accounting supplies",
    };

    expect(rankSearchResults(
      [partial, account],
      "account",
    )[0]).toEqual(account);
  });

  it("matches search keywords without duplicating results", () => {
    const result = {
      ...account,
      keywords: ["account", "account settings"],
    };

    expect(rankSearchResults([result], "acc"))
      .toHaveLength(1);
  });

  it("returns no unrelated matches", () => {
    expect(rankSearchResults([account], "xyz"))
      .toEqual([]);
  });

  it("limits the number of results", () => {
    const results = Array.from(
      { length: 50 },
      (_, index) => ({
        ...account,
        id: String(index),
      }),
    );

    expect(rankSearchResults(results, "acc", 10))
      .toHaveLength(10);
  });
});
