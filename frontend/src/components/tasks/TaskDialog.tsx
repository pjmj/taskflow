import { useEffect, useState } from 'react';
import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  Divider,
  IconButton,
  MenuItem,
  Stack,
  TextField,
  Tooltip,
} from '@mui/material';
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutlined';
import {
  PRIORITY_ORDER,
  STATUS_LABELS,
  STATUS_ORDER,
} from '../../api/types';
import type {
  UpdateWorkItemRequest,
  WorkItem,
  WorkItemPriority,
  WorkItemStatus,
} from '../../api/types';
import { useCreateTask, useDeleteTask, useUpdateTask } from '../../hooks/queries';
import { useUsers } from '../../hooks/queries';
import { CommentList } from './CommentList';
import { errorMessage } from '../../api/client';

interface TaskDialogProps {
  open: boolean;
  onClose: () => void;
  projectId: string;
  /** The task being viewed/edited, or null to create a new one. */
  task: WorkItem | null;
  /** Status a newly created task should land in (the column it was added from). */
  initialStatus?: WorkItemStatus;
  canWrite: boolean;
}

interface FormState {
  title: string;
  description: string;
  priority: WorkItemPriority;
  assigneeId: string;
  dueDate: string; // yyyy-MM-dd for the native date input, or '' when unset
  status: WorkItemStatus;
}

function toDateInput(iso: string | null): string {
  return iso ? iso.slice(0, 10) : '';
}

function buildInitialForm(task: WorkItem | null, initialStatus?: WorkItemStatus): FormState {
  return {
    title: task?.title ?? '',
    description: task?.description ?? '',
    priority: task?.priority ?? 'Medium',
    assigneeId: task?.assigneeId ?? '',
    dueDate: toDateInput(task?.dueDate ?? null),
    status: task?.status ?? initialStatus ?? 'Todo',
  };
}

export function TaskDialog({ open, onClose, projectId, task, initialStatus, canWrite }: TaskDialogProps) {
  const isEdit = Boolean(task);
  const usersQuery = useUsers();
  const createTask = useCreateTask(projectId);
  const updateTask = useUpdateTask(projectId);
  const deleteTask = useDeleteTask(projectId);

  const [form, setForm] = useState<FormState>(() => buildInitialForm(task, initialStatus));
  const [error, setError] = useState<string | null>(null);
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  // Reset the form whenever the dialog opens for a different task (or a new create).
  useEffect(() => {
    if (open) {
      setForm(buildInitialForm(task, initialStatus));
      setError(null);
      setConfirmingDelete(false);
    }
  }, [open, task, initialStatus]);

  const set = <K extends keyof FormState>(key: K, value: FormState[K]) =>
    setForm((prev) => ({ ...prev, [key]: value }));

  const readOnly = !canWrite;
  const busy = createTask.isPending || updateTask.isPending || deleteTask.isPending;

  async function save() {
    setError(null);
    const dueDate = form.dueDate ? new Date(form.dueDate).toISOString() : null;
    const assigneeId = form.assigneeId || null;
    try {
      if (isEdit && task) {
        const body: UpdateWorkItemRequest = {
          title: form.title,
          description: form.description,
          priority: form.priority,
          assigneeId,
          dueDate,
          status: form.status,
        };
        await updateTask.mutateAsync({ id: task.id, body });
      } else {
        await createTask.mutateAsync({
          title: form.title,
          description: form.description,
          priority: form.priority,
          assigneeId,
          dueDate,
        });
      }
      onClose();
    } catch (err) {
      setError(errorMessage(err, 'Could not save the task.'));
    }
  }

  async function remove() {
    if (!task) return;
    setError(null);
    try {
      await deleteTask.mutateAsync(task.id);
      setConfirmingDelete(false);
      onClose();
    } catch (err) {
      setConfirmingDelete(false);
      setError(errorMessage(err, 'Could not delete the task.'));
    }
  }

  return (
    <>
    <Dialog open={open} onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle sx={{ display: 'flex', alignItems: 'center' }}>
        <Box sx={{ flexGrow: 1 }}>{isEdit ? (readOnly ? 'Task details' : 'Edit task') : 'New task'}</Box>
        {isEdit && canWrite && (
          <Tooltip title="Delete task">
            <IconButton
              aria-label="Delete task"
              onClick={() => setConfirmingDelete(true)}
              disabled={busy}
              edge="end"
            >
              <DeleteOutlineIcon />
            </IconButton>
          </Tooltip>
        )}
      </DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2}>
          {error && <Alert severity="error">{error}</Alert>}
          <TextField
            label="Title"
            value={form.title}
            onChange={(e) => set('title', e.target.value)}
            required
            fullWidth
            slotProps={{ input: { readOnly } }}
          />
          <TextField
            label="Description"
            value={form.description}
            onChange={(e) => set('description', e.target.value)}
            multiline
            minRows={3}
            fullWidth
            slotProps={{ input: { readOnly } }}
          />
          <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
            <TextField
              select
              label="Status"
              value={form.status}
              onChange={(e) => set('status', e.target.value as WorkItemStatus)}
              disabled={readOnly}
              sx={{ minWidth: 160, flex: 1 }}
            >
              {STATUS_ORDER.map((status) => (
                <MenuItem key={status} value={status}>
                  {STATUS_LABELS[status]}
                </MenuItem>
              ))}
            </TextField>
            <TextField
              select
              label="Priority"
              value={form.priority}
              onChange={(e) => set('priority', e.target.value as WorkItemPriority)}
              disabled={readOnly}
              sx={{ minWidth: 160, flex: 1 }}
            >
              {PRIORITY_ORDER.map((priority) => (
                <MenuItem key={priority} value={priority}>
                  {priority}
                </MenuItem>
              ))}
            </TextField>
          </Box>
          <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
            <TextField
              select
              label="Assignee"
              value={form.assigneeId}
              onChange={(e) => set('assigneeId', e.target.value)}
              disabled={readOnly}
              sx={{ minWidth: 160, flex: 1 }}
            >
              <MenuItem value="">Unassigned</MenuItem>
              {(usersQuery.data ?? []).map((u) => (
                <MenuItem key={u.id} value={u.id}>
                  {u.name}
                </MenuItem>
              ))}
            </TextField>
            <TextField
              label="Due date"
              type="date"
              value={form.dueDate}
              onChange={(e) => set('dueDate', e.target.value)}
              disabled={readOnly}
              slotProps={{ inputLabel: { shrink: true } }}
              sx={{ minWidth: 160, flex: 1 }}
            />
          </Box>

          {isEdit && task && (
            <>
              <Divider />
              <CommentList taskId={task.id} canComment={canWrite} />
            </>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{readOnly ? 'Close' : 'Cancel'}</Button>
        {!readOnly && (
          <Button variant="contained" onClick={save} disabled={!form.title.trim() || busy}>
            {isEdit ? 'Save' : 'Create'}
          </Button>
        )}
      </DialogActions>
    </Dialog>

    {/* Confirm destructive deletes (heuristic eval F1: error prevention). */}
    <Dialog open={confirmingDelete} onClose={() => setConfirmingDelete(false)} maxWidth="xs">
      <DialogTitle>Delete this task?</DialogTitle>
      <DialogContent>
        <DialogContentText>
          "{task?.title}" will be permanently deleted. This can't be undone.
        </DialogContentText>
      </DialogContent>
      <DialogActions>
        <Button onClick={() => setConfirmingDelete(false)}>Cancel</Button>
        <Button color="error" variant="contained" onClick={remove} disabled={busy}>
          Delete
        </Button>
      </DialogActions>
    </Dialog>
    </>
  );
}
