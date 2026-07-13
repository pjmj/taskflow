import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { analyticsApi, commentsApi, projectsApi, tasksApi, usersApi } from '../api/endpoints';
import type {
  CreateCommentRequest,
  CreateProjectRequest,
  CreateWorkItemRequest,
  UpdateWorkItemRequest,
  WorkItem,
  WorkItemStatus,
} from '../api/types';

// Centralized query keys so invalidation stays consistent across the app.
export const qk = {
  users: ['users'] as const,
  projects: ['projects'] as const,
  project: (id: string) => ['projects', id] as const,
  tasks: (projectId: string) => ['projects', projectId, 'tasks'] as const,
  task: (id: string) => ['tasks', id] as const,
  comments: (taskId: string) => ['tasks', taskId, 'comments'] as const,
  throughput: (days: number) => ['analytics', 'throughput', days] as const,
  cycleTime: ['analytics', 'cycle-time'] as const,
  workload: ['analytics', 'workload'] as const,
};

// ---- Analytics ----
export function useThroughput(days = 30) {
  return useQuery({ queryKey: qk.throughput(days), queryFn: () => analyticsApi.throughput(days) });
}
export function useCycleTime() {
  return useQuery({ queryKey: qk.cycleTime, queryFn: analyticsApi.cycleTime });
}
export function useWorkload() {
  return useQuery({ queryKey: qk.workload, queryFn: analyticsApi.workload });
}

// ---- Users ----
export function useUsers() {
  return useQuery({ queryKey: qk.users, queryFn: usersApi.list, staleTime: 5 * 60 * 1000 });
}

// ---- Projects ----
export function useProjects() {
  return useQuery({ queryKey: qk.projects, queryFn: projectsApi.list });
}

export function useProject(id: string | undefined) {
  return useQuery({
    queryKey: qk.project(id ?? ''),
    queryFn: () => projectsApi.get(id!),
    enabled: Boolean(id),
  });
}

export function useCreateProject() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateProjectRequest) => projectsApi.create(body),
    onSuccess: () => client.invalidateQueries({ queryKey: qk.projects }),
  });
}

// ---- Tasks ----
export function useTasks(projectId: string | undefined) {
  return useQuery({
    queryKey: qk.tasks(projectId ?? ''),
    queryFn: () => tasksApi.listByProject(projectId!),
    enabled: Boolean(projectId),
  });
}

export function useCreateTask(projectId: string) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateWorkItemRequest) => tasksApi.create(projectId, body),
    onSuccess: () => {
      client.invalidateQueries({ queryKey: qk.tasks(projectId) });
      client.invalidateQueries({ queryKey: qk.projects });
    },
  });
}

export function useUpdateTask(projectId: string) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body: UpdateWorkItemRequest }) =>
      tasksApi.update(id, body),
    onSuccess: (updated) => {
      client.invalidateQueries({ queryKey: qk.tasks(projectId) });
      client.setQueryData(qk.task(updated.id), updated);
    },
  });
}

/**
 * Moves a task to a new status with an optimistic update so the board feels instant,
 * rolling back to the previous cache if the PATCH fails.
 */
export function useUpdateTaskStatus(projectId: string) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: ({ id, status }: { id: string; status: WorkItemStatus }) =>
      tasksApi.updateStatus(id, status),
    onMutate: async ({ id, status }) => {
      await client.cancelQueries({ queryKey: qk.tasks(projectId) });
      const previous = client.getQueryData<WorkItem[]>(qk.tasks(projectId));
      client.setQueryData<WorkItem[]>(qk.tasks(projectId), (old) =>
        old?.map((t) => (t.id === id ? { ...t, status } : t)),
      );
      return { previous };
    },
    onError: (_err, _vars, context) => {
      if (context?.previous) client.setQueryData(qk.tasks(projectId), context.previous);
    },
    onSettled: () => client.invalidateQueries({ queryKey: qk.tasks(projectId) }),
  });
}

export function useDeleteTask(projectId: string) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => tasksApi.remove(id),
    onSuccess: () => {
      client.invalidateQueries({ queryKey: qk.tasks(projectId) });
      client.invalidateQueries({ queryKey: qk.projects });
    },
  });
}

// ---- Comments ----
export function useComments(taskId: string | undefined) {
  return useQuery({
    queryKey: qk.comments(taskId ?? ''),
    queryFn: () => commentsApi.listByTask(taskId!),
    enabled: Boolean(taskId),
  });
}

export function useAddComment(taskId: string) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateCommentRequest) => commentsApi.add(taskId, body),
    onSuccess: () => client.invalidateQueries({ queryKey: qk.comments(taskId) }),
  });
}
