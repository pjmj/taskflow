import { useState } from 'react';
import {
  Alert,
  Box,
  Button,
  Card,
  CardActionArea,
  CardContent,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import { useNavigate } from 'react-router-dom';
import { useCreateProject, useProjects } from '../hooks/queries';
import { QueryState } from '../components/QueryState';
import { usePermissions } from '../auth/usePermissions';
import { useAuth } from '../auth/AuthContext';
import { errorMessage } from '../api/client';
import type { Project } from '../api/types';

function ProjectCard({ project, onOpen }: { project: Project; onOpen: () => void }) {
  return (
    <Card sx={{ width: 300 }}>
      <CardActionArea onClick={onOpen} sx={{ height: '100%' }}>
        <CardContent>
          <Typography variant="h6" gutterBottom noWrap>
            {project.name}
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ minHeight: 40 }}>
            {project.description || 'No description.'}
          </Typography>
          <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
            {project.workItemCount} {project.workItemCount === 1 ? 'task' : 'tasks'}
          </Typography>
        </CardContent>
      </CardActionArea>
    </Card>
  );
}

function NewProjectDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { user } = useAuth();
  const createProject = useCreateProject();
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [error, setError] = useState<string | null>(null);

  async function submit() {
    if (!user) return;
    setError(null);
    try {
      await createProject.mutateAsync({ name, description, ownerId: user.id });
      setName('');
      setDescription('');
      onClose();
    } catch (err) {
      setError(errorMessage(err, 'Could not create project.'));
    }
  }

  return (
    <Dialog open={open} onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>New project</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          {error && <Alert severity="error">{error}</Alert>}
          <TextField label="Name" value={name} onChange={(e) => setName(e.target.value)} autoFocus required fullWidth />
          <TextField
            label="Description"
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            multiline
            minRows={2}
            fullWidth
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" onClick={submit} disabled={!name.trim() || createProject.isPending}>
          Create
        </Button>
      </DialogActions>
    </Dialog>
  );
}

export function ProjectsPage() {
  const navigate = useNavigate();
  const projectsQuery = useProjects();
  const { canManageProjects } = usePermissions();
  const [dialogOpen, setDialogOpen] = useState(false);

  return (
    <Box>
      <Box sx={{ display: 'flex', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4" sx={{ fontWeight: 700, flexGrow: 1 }}>
          Projects
        </Typography>
        {canManageProjects && (
          <Button variant="contained" startIcon={<AddIcon />} onClick={() => setDialogOpen(true)}>
            New project
          </Button>
        )}
      </Box>

      <QueryState
        query={projectsQuery}
        isEmpty={(data) => data.length === 0}
        emptyMessage={
          canManageProjects
            ? 'No projects yet. Create your first one to get started.'
            : 'No projects yet.'
        }
      >
        {(projects) => (
          <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2 }}>
            {projects.map((project) => (
              <ProjectCard key={project.id} project={project} onOpen={() => navigate(`/projects/${project.id}`)} />
            ))}
          </Box>
        )}
      </QueryState>

      {canManageProjects && <NewProjectDialog open={dialogOpen} onClose={() => setDialogOpen(false)} />}
    </Box>
  );
}
