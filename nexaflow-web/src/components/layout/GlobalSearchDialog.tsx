import { accountSettingsSearchResults } from "../../utils/accountSettingsSearch";
import { useAuth } from "../../context/AuthContext";
import useSessionGeneration from "../../hooks/useSessionGeneration";
import useGlobalBusinessSearch from "../../hooks/useGlobalBusinessSearch";
import { getWorkspaceId } from "../../services/workspaceSelection";
import { useEffect, useMemo, useRef, useState } from "react";
import { useNavigate } from "react-router";

import {
  ArrowUpRight,
  Building2,
  FileText,
  ListTodo,
  Package,
  Search,
  Settings,
  UsersRound,
  X,
} from "lucide-react";

import {
  pageSearchResults,
  rankSearchResults,
} from "../../utils/globalSearch";

import type {
  GlobalSearchResult,
  SearchCategory,
} from "../../utils/globalSearch";

const categoryIcons = {
  Pages: FileText,
  Customers: UsersRound,
  Inventory: Package,
  Tasks: ListTodo,
  Workspaces: Building2,
  Settings,
};

interface GlobalSearchDialogProps {
  onClose: () => void;
}

export default function GlobalSearchDialog({
  onClose,
}: GlobalSearchDialogProps) {
  const navigate = useNavigate();

  const dialogRef = useRef<HTMLDialogElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  const [query, setQuery] = useState("");
  const [activeIndex, setActiveIndex] = useState(0);

  const { user } = useAuth();
  const generation = useSessionGeneration();
  const workspaceId = getWorkspaceId();

  const scope = `${user?.id ?? ""}:${user?.sessionId ?? ""}:${generation}:${workspaceId ?? ""}`;

  const businessSearch = useGlobalBusinessSearch(
    query,
    scope,
    Boolean(user && workspaceId),
  );

  const workspaceResults = useMemo<GlobalSearchResult[]>(
    () => (user?.workspaces ?? []).map((workspace) => ({
      id: workspace.id,
      title: workspace.name,
      description: "Workspace management",
      category: "Workspaces",
      path: `/workspaces?workspace=${encodeURIComponent(workspace.id)}`,
    })),
    [user?.workspaces],
  );

  const results = useMemo(() => {
    if (!query.trim()) return [];

    const ranked = rankSearchResults(
      [
        ...pageSearchResults,
        ...accountSettingsSearchResults,
        ...workspaceResults,
        ...businessSearch.results,
      ],
      query,
    );

    const groups = [...new Set(
      ranked.map((result) => result.category),
    )];

    return groups.flatMap((category) =>
      ranked.filter((result) => result.category === category),
    );
  }, [query, workspaceResults, businessSearch.results]);

  const selectedIndex = Math.min(
    activeIndex,
    Math.max(0, results.length - 1),
  );

  const categories = [
    ...new Set(results.map((result) => result.category)),
  ];

  useEffect(() => {
    const dialog = dialogRef.current;

    if (!dialog) return;

    const previousFocus = document.activeElement;

    dialog.showModal();
    inputRef.current?.focus();

    return () => {
      if (dialog.open) dialog.close();

      if (
        previousFocus instanceof HTMLElement &&
        previousFocus.isConnected
      ) {
        previousFocus.focus();
      }
    };
  }, []);

  function openResult(result: GlobalSearchResult) {
    onClose();
    navigate(result.path);
  }

  function renderResult(
    result: GlobalSearchResult,
    category: SearchCategory,
  ) {
    const Icon = categoryIcons[category];
    const index = results.indexOf(result);

    return (
      <button
        key={`${category}:${result.id}`}
        type="button"
        className="nf-global-search-result nf-focusable"
        data-selected={selectedIndex === index}
        onMouseEnter={() => setActiveIndex(index)}
        onFocus={() => setActiveIndex(index)}
        onClick={() => openResult(result)}
      >
        <span className="nf-global-search-result-icon">
          <Icon size={19} aria-hidden="true" />
        </span>

        <span className="nf-global-search-result-text">
          <span className="nf-global-search-result-title">
            {result.title}
          </span>

          <span className="nf-global-search-result-description">
            {result.description}
          </span>
        </span>

        <ArrowUpRight size={16} aria-hidden="true" />
      </button>
    );
  }

  return (
    <dialog
      ref={dialogRef}
      className="nf-global-search-dialog"
      aria-label="Search NexaFlow"
      onCancel={(event) => {
        event.preventDefault();
        onClose();
      }}
      onClick={(event) => {
        if (event.target === event.currentTarget) {
          onClose();
        }
      }}
    >
      <div className="nf-global-search-panel">
        <div className="nf-global-search-header">
          <Search size={22} aria-hidden="true" />

          <input
            ref={inputRef}
            type="search"
            value={query}
            maxLength={100}
            aria-label="Search NexaFlow"
            placeholder="Search NexaFlow..."
            autoComplete="off"
            onChange={(event) => {
              setQuery(event.target.value);
              setActiveIndex(0);
            }}
            onKeyDown={(event) => {
              if (event.key === "ArrowDown") {
                event.preventDefault();

                setActiveIndex(
                  (selectedIndex + 1) %
                  Math.max(1, results.length),
                );
              }

              if (event.key === "ArrowUp") {
                event.preventDefault();

                setActiveIndex(
                  (selectedIndex - 1 + results.length) %
                  Math.max(1, results.length),
                );
              }

              if (
                event.key === "Enter" &&
                results[selectedIndex]
              ) {
                event.preventDefault();
                openResult(results[selectedIndex]);
              }
            }}
          />

          {query && (
            <button
              type="button"
              aria-label="Clear search"
              className="nf-topbar-icon nf-focusable"
              onClick={() => {
                setQuery("");
                setActiveIndex(0);
                inputRef.current?.focus();
              }}
            >
              <X size={17} aria-hidden="true" />
            </button>
          )}

          <button
            type="button"
            aria-label="Close search"
            className="nf-global-search-key nf-focusable"
            onClick={onClose}
          >
            Esc
          </button>
        </div>

        <div className="nf-global-search-results" hidden={!query.trim()}>
          {businessSearch.loading && (
            <div className="nf-global-search-loading" role="status">
              <span className="nf-global-search-spinner" />
              Searching...
            </div>
          )}

          {businessSearch.error && !results.length && (
            <div className="nf-global-search-empty" role="status">
              <span>Search is temporarily unavailable.</span>
            </div>
          )}


          {query.trim() && !results.length && !businessSearch.loading && !businessSearch.error ? (
            <div className="nf-global-search-empty">
              <span>No results found.</span>
            </div>
          ) : (
            categories.map((category) => (
              <section key={category}>
                <h3 className="nf-global-search-category">
                  {category}
                </h3>

                {results
                  .filter((result) => result.category === category)
                  .map((result) => renderResult(result, category))}
              </section>
            ))
          )}
        </div>


      </div>
    </dialog>
  );
}
