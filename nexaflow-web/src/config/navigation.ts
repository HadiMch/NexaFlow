
import {
  LayoutDashboard,
  Users,
  Package,
  ListTodo,
  ChartNoAxesCombined,
  Sparkles,
  Building2,
  UserRound,
  ShieldCheck,
} from "lucide-react";

import type { LucideIcon } from 'lucide-react'

export interface NavigationItem {
  name: string
  path: string
  icon: LucideIcon
  description: string
}

export const navigationItems: NavigationItem[] = [
  {
    name: "Workspaces",
    path: "/workspaces",
    icon: Building2,
    description: "Workspace and member management",
  },
  {
    name: "Dashboard",
    path: "/",
    icon: LayoutDashboard,
    description: "Business overview",
  },
  {
    name: "Customers",
    path: "/customers",
    icon: Users,
    description: "Customer management",
  },
  {
    name: "Inventory",
    path: "/inventory",
    icon: Package,
    description: "Products and stock",
  },
  {
    name: "Employees & Tasks",
    path: "/tasks",
    icon: ListTodo,
    description: "Task management",
  },
  {
    name: "Analytics",
    path: "/analytics",
    icon: ChartNoAxesCombined,
    description: "Insights and reporting",
  },
  {
    name: "AI Assistant",
    path: "/ai-assistant",
    icon: Sparkles,
    description: "Intelligent assistance",
  },
  {
    name: "My Account",
    path: "/account",
    icon: UserRound,
    description: "Personal profile and account settings",
  },
  {
    name: "Security",
    path: "/security",
    icon: ShieldCheck,
    description: "Authentication and account security",
  },
];
