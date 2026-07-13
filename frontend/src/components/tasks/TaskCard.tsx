import { Box, Card, CardContent, Chip, Typography } from '@mui/material';
import PersonOutlineIcon from '@mui/icons-material/PersonOutlined';
import EventIcon from '@mui/icons-material/Event';
import { useDraggable } from '@dnd-kit/core';
import { CSS } from '@dnd-kit/utilities';
import { PRIORITY_COLORS } from '../../api/types';
import type { WorkItem } from '../../api/types';
import { useUserName } from '../UserName';

interface TaskCardProps {
  task: WorkItem;
  onOpen: () => void;
  /** When false, drag is disabled (e.g. Viewer role). */
  draggable: boolean;
}

function formatDue(due: string | null): string | null {
  if (!due) return null;
  return new Date(due).toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
}

export function TaskCard({ task, onOpen, draggable }: TaskCardProps) {
  const assigneeName = useUserName(task.assigneeId);
  const { attributes, listeners, setNodeRef, transform, isDragging } = useDraggable({
    id: task.id,
    disabled: !draggable,
  });
  const due = formatDue(task.dueDate);

  return (
    <Card
      ref={setNodeRef}
      onClick={onOpen}
      sx={{
        cursor: draggable ? 'grab' : 'pointer',
        transform: CSS.Translate.toString(transform),
        opacity: isDragging ? 0.4 : 1,
        '&:hover': { boxShadow: 3 },
      }}
      {...listeners}
      {...attributes}
    >
      <CardContent sx={{ '&:last-child': { pb: 1.5 } }}>
        <Typography variant="subtitle2" sx={{ mb: 1 }}>
          {task.title}
        </Typography>
        <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
          <Chip label={task.priority} size="small" color={PRIORITY_COLORS[task.priority]} variant="outlined" />
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, color: 'text.secondary' }}>
            <PersonOutlineIcon fontSize="inherit" />
            <Typography variant="caption">{assigneeName}</Typography>
          </Box>
          {due && (
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, color: 'text.secondary' }}>
              <EventIcon fontSize="inherit" />
              <Typography variant="caption">{due}</Typography>
            </Box>
          )}
        </Box>
      </CardContent>
    </Card>
  );
}
