import { useMemo, useState } from 'react';
import { Alert, Box, Breadcrumbs, Link, Snackbar, Typography } from '@mui/material';
import { Link as RouterLink, useParams } from 'react-router-dom';
import {
  DndContext,
  DragOverlay,
  PointerSensor,
  useSensor,
  useSensors,
} from '@dnd-kit/core';
import type { DragEndEvent, DragStartEvent } from '@dnd-kit/core';
import { STATUS_ORDER } from '../api/types';
import type { WorkItem, WorkItemStatus } from '../api/types';
import { useProject, useTasks, useUpdateTaskStatus } from '../hooks/queries';
import { usePermissions } from '../auth/usePermissions';
import { QueryState } from '../components/QueryState';
import { BoardColumn } from '../components/board/BoardColumn';
import { TaskCard } from '../components/tasks/TaskCard';
import { TaskDialog } from '../components/tasks/TaskDialog';

type DialogState =
  | { mode: 'closed' }
  | { mode: 'create'; status: WorkItemStatus }
  | { mode: 'edit'; task: WorkItem };

export function BoardPage() {
  const { projectId } = useParams<{ projectId: string }>();
  const projectQuery = useProject(projectId);
  const tasksQuery = useTasks(projectId);
  const updateStatus = useUpdateTaskStatus(projectId ?? '');
  const { canWriteTasks } = usePermissions();

  const [dialog, setDialog] = useState<DialogState>({ mode: 'closed' });
  const [activeTask, setActiveTask] = useState<WorkItem | null>(null);
  const [moveError, setMoveError] = useState<string | null>(null);

  // Require a small drag distance so a plain click still opens the task instead of starting a drag.
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 8 } }));

  const tasks = useMemo(() => tasksQuery.data ?? [], [tasksQuery.data]);
  const grouped = useMemo(() => {
    const map: Record<WorkItemStatus, WorkItem[]> = { Todo: [], InProgress: [], InReview: [], Done: [] };
    for (const task of tasks) map[task.status].push(task);
    return map;
  }, [tasks]);

  function handleDragStart(event: DragStartEvent) {
    setActiveTask(tasks.find((t) => t.id === event.active.id) ?? null);
  }

  function handleDragEnd(event: DragEndEvent) {
    setActiveTask(null);
    const { active, over } = event;
    if (!over) return;
    const newStatus = over.id as WorkItemStatus;
    const task = tasks.find((t) => t.id === active.id);
    if (task && task.status !== newStatus) {
      // The hook rolls the board back on failure; surface a message so the change isn't lost silently
      // (heuristic eval F3: visibility of system status).
      updateStatus.mutate(
        { id: task.id, status: newStatus },
        { onError: () => setMoveError("Couldn't move the task — please try again.") },
      );
    }
  }

  return (
    <Box sx={{ height: 'calc(100vh - 112px)', display: 'flex', flexDirection: 'column' }}>
      <Breadcrumbs sx={{ mb: 1 }}>
        <Link component={RouterLink} to="/projects" underline="hover" color="inherit">
          Projects
        </Link>
        <Typography color="text.primary">{projectQuery.data?.name ?? '…'}</Typography>
      </Breadcrumbs>

      <QueryState query={tasksQuery}>
        {() => (
          <DndContext
            sensors={sensors}
            onDragStart={handleDragStart}
            onDragEnd={handleDragEnd}
            onDragCancel={() => setActiveTask(null)}
          >
            <Box sx={{ display: 'flex', gap: 2, overflowX: 'auto', flexGrow: 1, pb: 1, alignItems: 'flex-start' }}>
              {STATUS_ORDER.map((status) => (
                <BoardColumn
                  key={status}
                  status={status}
                  tasks={grouped[status]}
                  canWrite={canWriteTasks}
                  onOpenTask={(task) => setDialog({ mode: 'edit', task })}
                  onAddTask={(s) => setDialog({ mode: 'create', status: s })}
                />
              ))}
            </Box>
            <DragOverlay>
              {activeTask ? <TaskCard task={activeTask} onOpen={() => {}} draggable={false} /> : null}
            </DragOverlay>
          </DndContext>
        )}
      </QueryState>

      {projectId && dialog.mode !== 'closed' && (
        <TaskDialog
          open
          onClose={() => setDialog({ mode: 'closed' })}
          projectId={projectId}
          task={dialog.mode === 'edit' ? dialog.task : null}
          initialStatus={dialog.mode === 'create' ? dialog.status : undefined}
          canWrite={canWriteTasks}
        />
      )}

      <Snackbar
        open={moveError !== null}
        autoHideDuration={5000}
        onClose={() => setMoveError(null)}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
      >
        <Alert severity="error" onClose={() => setMoveError(null)} variant="filled">
          {moveError}
        </Alert>
      </Snackbar>
    </Box>
  );
}
