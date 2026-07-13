import { api } from './client';
import type {
  AuthResponse,
  Comment,
  CreateCommentRequest,
  CreateProjectRequest,
  CreateWorkItemRequest,
  CycleTimeResponse,
  LoginRequest,
  Project,
  RegisterRequest,
  ThroughputResponse,
  UpdateWorkItemRequest,
  User,
  UserSummary,
  WorkItem,
  WorkItemStatus,
  WorkloadResponse,
} from './types';

// ---- Auth ----
export const authApi = {
  login: (body: LoginRequest) => api.post<AuthResponse>('/api/auth/login', body).then((r) => r.data),
  register: (body: RegisterRequest) =>
    api.post<AuthResponse>('/api/auth/register', body).then((r) => r.data),
  me: () => api.get<User>('/api/auth/me').then((r) => r.data),
};

// ---- Users ----
export const usersApi = {
  list: () => api.get<UserSummary[]>('/api/users').then((r) => r.data),
};

// ---- Projects ----
export const projectsApi = {
  list: () => api.get<Project[]>('/api/projects').then((r) => r.data),
  get: (id: string) => api.get<Project>(`/api/projects/${id}`).then((r) => r.data),
  create: (body: CreateProjectRequest) =>
    api.post<Project>('/api/projects', body).then((r) => r.data),
};

// ---- Work items (tasks) ----
export const tasksApi = {
  listByProject: (projectId: string) =>
    api.get<WorkItem[]>(`/api/projects/${projectId}/tasks`).then((r) => r.data),
  get: (id: string) => api.get<WorkItem>(`/api/tasks/${id}`).then((r) => r.data),
  create: (projectId: string, body: CreateWorkItemRequest) =>
    api.post<WorkItem>(`/api/projects/${projectId}/tasks`, body).then((r) => r.data),
  update: (id: string, body: UpdateWorkItemRequest) =>
    api.put<WorkItem>(`/api/tasks/${id}`, body).then((r) => r.data),
  updateStatus: (id: string, status: WorkItemStatus) =>
    api.patch<WorkItem>(`/api/tasks/${id}/status`, { status }).then((r) => r.data),
  remove: (id: string) => api.delete(`/api/tasks/${id}`).then(() => undefined),
};

// ---- Analytics ----
export const analyticsApi = {
  throughput: (days = 30) =>
    api.get<ThroughputResponse>('/api/analytics/throughput', { params: { days } }).then((r) => r.data),
  cycleTime: () => api.get<CycleTimeResponse>('/api/analytics/cycle-time').then((r) => r.data),
  workload: () => api.get<WorkloadResponse>('/api/analytics/workload').then((r) => r.data),
};

// ---- Comments ----
export const commentsApi = {
  listByTask: (taskId: string) =>
    api.get<Comment[]>(`/api/tasks/${taskId}/comments`).then((r) => r.data),
  add: (taskId: string, body: CreateCommentRequest) =>
    api.post<Comment>(`/api/tasks/${taskId}/comments`, body).then((r) => r.data),
};
