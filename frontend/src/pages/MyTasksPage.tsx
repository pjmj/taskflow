import { useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import {
  Box,
  Card,
  CardActionArea,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material';
import { projectsApi, tasksApi } from '../api/endpoints';
import {
  PRIORITY_COLORS,
  STATUS_LABELS,
  STATUS_ORDER,
} from '../api/types';
import type { WorkItem } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { usePermissions } from '../auth/usePermissions';
import { QueryState } from '../components/QueryState';
import { TaskDialog } from '../components/tasks/TaskDialog';

interface MyTask {
  task: WorkItem;
  projectName: string;
}

/**
 * "My Tasks" has no dedicated backend endpoint, so it aggregates client-side: list projects, fetch
 * each project's tasks, then keep the ones assigned to the current user. A documented M3 trade-off.
 */
function useMyTasks(userId: string | undefined) {
  return useQuery({
    queryKey: ['my-tasks', userId],
    enabled: Boolean(userId),
    queryFn: async (): Promise<MyTask[]> => {
      const projects = await projectsApi.list();
      const perProject = await Promise.all(
        projects.map(async (project) => {
          const tasks = await tasksApi.listByProject(project.id);
          return tasks
            .filter((t) => t.assigneeId === userId)
            .map((task) => ({ task, projectName: project.name }));
        }),
      );
      return perProject.flat();
    },
  });
}

export function MyTasksPage() {
  const { user } = useAuth();
  const { canWriteTasks } = usePermissions();
  const myTasksQuery = useMyTasks(user?.id);
  const [selected, setSelected] = useState<MyTask | null>(null);

  const grouped = useMemo(() => {
    const data = myTasksQuery.data ?? [];
    const map: Record<string, MyTask[]> = {};
    for (const status of STATUS_ORDER) map[status] = [];
    for (const item of data) map[item.task.status].push(item);
    return map;
  }, [myTasksQuery.data]);

  return (
    <Box>
      <Typography variant="h4" sx={{ fontWeight: 700, mb: 3 }}>
        My Tasks
      </Typography>

      <QueryState
        query={myTasksQuery}
        isEmpty={(data) => data.length === 0}
        emptyMessage="Nothing is assigned to you right now."
      >
        {() => (
          <Stack spacing={3}>
            {STATUS_ORDER.filter((status) => grouped[status].length > 0).map((status) => (
              <Box key={status}>
                <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
                  {STATUS_LABELS[status]} ({grouped[status].length})
                </Typography>
                <Stack spacing={1}>
                  {grouped[status].map(({ task, projectName }) => (
                    <Card key={task.id} variant="outlined">
                      <CardActionArea onClick={() => setSelected({ task, projectName })}>
                        <CardContent sx={{ display: 'flex', alignItems: 'center', gap: 2, py: 1.5 }}>
                          <Box sx={{ flexGrow: 1 }}>
                            <Typography variant="subtitle2">{task.title}</Typography>
                            <Typography variant="caption" color="text.secondary">
                              {projectName}
                            </Typography>
                          </Box>
                          <Chip
                            label={task.priority}
                            size="small"
                            color={PRIORITY_COLORS[task.priority]}
                            variant="outlined"
                          />
                        </CardContent>
                      </CardActionArea>
                    </Card>
                  ))}
                </Stack>
              </Box>
            ))}
          </Stack>
        )}
      </QueryState>

      {selected && (
        <TaskDialog
          open
          onClose={() => setSelected(null)}
          projectId={selected.task.projectId}
          task={selected.task}
          canWrite={canWriteTasks}
        />
      )}
    </Box>
  );
}
