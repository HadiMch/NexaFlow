import type { WorkspaceMember } from "../../../services/workspaceService";

export const workspaceA = "11111111-1111-4111-8111-111111111111";
export const workspaceB = "22222222-2222-4222-8222-222222222222";

export const member: WorkspaceMember = {
  userId: "member-123",
  email: "member@example.com",
  role: "Member",
  joinedAt: "2026-11-23T10:00:00Z",
};

export const admin: WorkspaceMember = {
  ...member,
  userId: "admin-123",
  email: "admin@example.com",
  role: "Admin",
};

export const owner: WorkspaceMember = {
  ...member,
  userId: "owner-123",
  email: "owner@example.com",
  role: "Owner",
};