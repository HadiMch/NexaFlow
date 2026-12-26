import GlobalSearchTrigger from "./GlobalSearchTrigger";
import { Link, useLocation } from "react-router";

import {
  Menu,
  Sparkles,
} from "lucide-react";

import { navigationItems } from "../../config/navigation";
import { useAuth } from "../../context/AuthContext";
import useSessionGeneration from "../../hooks/useSessionGeneration";

import ThemeSwitcher from "./ThemeSwitcher";
import WorkspaceSelector from "./WorkspaceSelector";
import TopbarAccountMenu from "./TopbarAccountMenu";
import TopbarNotifications from "./TopbarNotifications";

import "../../styles/topbar.css";

interface TopbarProps {
  onOpenMenu: () => void;
}

export default function Topbar({ onOpenMenu }: TopbarProps) {
  const location = useLocation();
  const { user } = useAuth();
  const generation = useSessionGeneration();

  const currentPage = navigationItems.find(
    (item) => item.path === location.pathname,
  );

  const pageName = currentPage?.name ?? "Page Not Found";

  return (
    <header className="nf-topbar">
      <div className="nf-topbar-navigation">
        <button
          type="button"
          onClick={onOpenMenu}
          aria-label="Open navigation menu"
          aria-controls="nexaflow-sidebar"
          className="nf-topbar-icon nf-focusable lg:hidden"
        >
          <Menu size={21} aria-hidden="true" />
        </button>

        <div className="nf-topbar-page">
          <div className="nf-topbar-workspace">
            <WorkspaceSelector />
          </div>


          <h2 className="nf-topbar-page-title">
            {pageName}
          </h2>
        </div>
      </div>

      <div className="nf-topbar-actions">


        <GlobalSearchTrigger />

        {user && (
          <TopbarNotifications
            key={`notifications:${user.id}:${user.sessionId}:${generation}`}
            sessionKey={`${user.id}:${user.sessionId}:${generation}`}
          />
        )}

        <div className="nf-topbar-theme">
          <ThemeSwitcher />
        </div>

        <Link
          to="/ai-assistant"
          title="Ask NexaFlow AI"
          aria-label="Ask NexaFlow AI"
          className="nf-topbar-icon nf-topbar-ai nf-focusable"
        >
          <Sparkles size={21} strokeWidth={1.8} aria-hidden="true" />
        </Link>

        <div className="nf-topbar-separator" aria-hidden="true" />

        <TopbarAccountMenu
          key={`${user?.id ?? "anonymous"}:${user?.sessionId ?? "none"}:${generation}`}
        />
      </div>
    </header>
  );
}
