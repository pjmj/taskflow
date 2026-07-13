import { Box, IconButton, Paper, Stack, Tooltip, Typography } from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import { useDroppable } from '@dnd-kit/core';
import { STATUS_LABELS } from '../../api/types';
import type { WorkItem, WorkItemStatus } from '../../api/types';
import { TaskCard } from '../tasks/TaskCard';

interface BoardColumnProps {
  status: WorkItemStatus;
  tasks: WorkItem[];
  onOpenTask: (task: WorkItem) => void;
  onAddTask: (status: WorkItemStatus) => void;
  canWrite: boolean;
}

export function BoardColumn({ status, tasks, onOpenTask, onAddTask, canWrite }: BoardColumnProps) {
  const { setNodeRef, isOver } = useDroppable({ id: status });

  return (
    <Paper
      ref={setNodeRef}
      variant="outlined"
      sx={{
        width: 300,
        flexShrink: 0,
        display: 'flex',
        flexDirection: 'column',
        bgcolor: isOver ? 'action.hover' : 'grey.50',
        maxHeight: '100%',
      }}
    >
      <Box sx={{ display: 'flex', alignItems: 'center', px: 2, py: 1.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, flexGrow: 1 }}>
          {STATUS_LABELS[status]}
        </Typography>
        <Typography variant="caption" color="text.secondary" sx={{ mr: canWrite ? 1 : 0 }}>
          {tasks.length}
        </Typography>
        {canWrite && (
          // "Add task" lives in the column header — the discoverable spot users look for (UX §4).
          <Tooltip title={`Add task to ${STATUS_LABELS[status]}`}>
            <IconButton
              size="small"
              aria-label={`Add task to ${STATUS_LABELS[status]}`}
              onClick={() => onAddTask(status)}
            >
              <AddIcon fontSize="small" />
            </IconButton>
          </Tooltip>
        )}
      </Box>
      <Stack spacing={1.5} sx={{ px: 1.5, pb: 2, overflowY: 'auto' }}>
        {tasks.length === 0 ? (
          <Typography variant="caption" color="text.disabled" sx={{ px: 1, py: 2, textAlign: 'center' }}>
            No tasks
          </Typography>
        ) : (
          tasks.map((task) => (
            <TaskCard key={task.id} task={task} onOpen={() => onOpenTask(task)} draggable={canWrite} />
          ))
        )}
      </Stack>
    </Paper>
  );
}
