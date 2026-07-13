import { MenuItem, TextField } from '@mui/material';
import { STATUS_LABELS, STATUS_ORDER } from '../../api/types';
import type { WorkItemStatus } from '../../api/types';

interface StatusSelectProps {
  value: WorkItemStatus;
  onChange: (status: WorkItemStatus) => void;
  disabled?: boolean;
  size?: 'small' | 'medium';
  label?: string;
}

/**
 * Keyboard/click-accessible way to change a task's status — the non-drag fallback required by the
 * UX design (§2.2) so the board is usable without a mouse and on touch devices.
 */
export function StatusSelect({ value, onChange, disabled, size = 'small', label }: StatusSelectProps) {
  return (
    <TextField
      select
      size={size}
      label={label}
      value={value}
      disabled={disabled}
      onChange={(e) => onChange(e.target.value as WorkItemStatus)}
      // Stop the click from reaching the card (which would open the detail dialog).
      onClick={(e) => e.stopPropagation()}
      sx={{ minWidth: 140 }}
    >
      {STATUS_ORDER.map((status) => (
        <MenuItem key={status} value={status}>
          {STATUS_LABELS[status]}
        </MenuItem>
      ))}
    </TextField>
  );
}
