// TypeScript mirror of the backend DTOs (backend/TaskFlow.Api/Dtos/Dtos.cs).
// The API serializes properties as camelCase and enums as PascalCase strings
// (JsonStringEnumConverter), so these string-literal unions match the wire format exactly.

export type UserRole = 'Viewer' | 'Member' | 'Manager' | 'Admin';

export type WorkItemStatus = 'Todo' | 'InProgress' | 'InReview' | 'Done';

export type WorkItemPriority = 'Low' | 'Medium' | 'High' | 'Critical';

export interface User {
  id: string;
  name: string;
  email: string;
  role: UserRole;
}

/** Lightweight directory entry from GET /api/users (no email/hash). */
export interface UserSummary {
  id: string;
  name: string;
  role: UserRole;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  user: User;
}

export interface Project {
  id: string;
  name: string;
  description: string;
  ownerId: string;
  createdAt: string;
  workItemCount: number;
}

export interface WorkItem {
  id: string;
  projectId: string;
  title: string;
  description: string;
  status: WorkItemStatus;
  priority: WorkItemPriority;
  assigneeId: string | null;
  dueDate: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface Comment {
  id: string;
  workItemId: string;
  authorId: string;
  body: string;
  createdAt: string;
}

// ---- Request payloads ----

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  name: string;
  email: string;
  password: string;
}

export interface CreateProjectRequest {
  name: string;
  description: string;
  ownerId: string;
}

export interface CreateWorkItemRequest {
  title: string;
  description: string;
  priority: WorkItemPriority;
  assigneeId: string | null;
  dueDate: string | null;
}

export interface UpdateWorkItemRequest extends CreateWorkItemRequest {
  status: WorkItemStatus;
}

export interface CreateCommentRequest {
  // The server overrides the author with the authenticated user; sent for shape completeness.
  authorId: string;
  body: string;
}

// ---- Analytics (read from the ETL-built store; asOf is the last pipeline run, or null if never) ----

export interface ThroughputPoint {
  date: string;
  tasksCreated: number;
  tasksCompleted: number;
}
export interface ThroughputResponse {
  asOf: string | null;
  points: ThroughputPoint[];
}

export interface CycleTimeByProject {
  projectName: string;
  averageCycleHours: number;
  completedCount: number;
}
export interface CycleTimeResponse {
  asOf: string | null;
  overallAverageCycleHours: number | null;
  completedCount: number;
  reopenedCount: number;
  byProject: CycleTimeByProject[];
}

export interface WorkloadRow {
  userId: string;
  userName: string;
  openTasks: number;
  completedTasks: number;
}
export interface WorkloadResponse {
  asOf: string | null;
  users: WorkloadRow[];
}

// ---- Display metadata (single source of truth for labels/order) ----

export const STATUS_ORDER: WorkItemStatus[] = ['Todo', 'InProgress', 'InReview', 'Done'];

export const STATUS_LABELS: Record<WorkItemStatus, string> = {
  Todo: 'To Do',
  InProgress: 'In Progress',
  InReview: 'In Review',
  Done: 'Done',
};

export const PRIORITY_ORDER: WorkItemPriority[] = ['Low', 'Medium', 'High', 'Critical'];

export const PRIORITY_COLORS: Record<WorkItemPriority, 'default' | 'info' | 'warning' | 'error'> = {
  Low: 'default',
  Medium: 'info',
  High: 'warning',
  Critical: 'error',
};
