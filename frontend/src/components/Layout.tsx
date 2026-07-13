import {
  AppBar,
  Box,
  Button,
  Chip,
  Container,
  Toolbar,
  Typography,
} from '@mui/material';
import { Link as RouterLink, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { usePermissions } from '../auth/usePermissions';

export function Layout() {
  const { user, logout } = useAuth();
  const { canViewAnalytics } = usePermissions();
  const location = useLocation();

  // Analytics is Manager/Admin only — hide the nav item for others (the server enforces it too).
  const nav = [
    { label: 'Projects', to: '/projects' },
    { label: 'My Tasks', to: '/my-tasks' },
    ...(canViewAnalytics ? [{ label: 'Analytics', to: '/analytics' }] : []),
  ];

  return (
    <Box sx={{ minHeight: '100vh', display: 'flex', flexDirection: 'column' }}>
      <AppBar position="static" color="primary">
        <Toolbar>
          <Typography variant="h6" component={RouterLink} to="/projects" sx={{ color: 'inherit', textDecoration: 'none', mr: 4 }}>
            TaskFlow
          </Typography>
          <Box sx={{ display: 'flex', gap: 1, flexGrow: 1 }}>
            {nav.map((item) => (
              <Button
                key={item.to}
                component={RouterLink}
                to={item.to}
                color="inherit"
                sx={{
                  fontWeight: location.pathname.startsWith(item.to) ? 700 : 400,
                  borderBottom: location.pathname.startsWith(item.to) ? '2px solid white' : '2px solid transparent',
                  borderRadius: 0,
                }}
              >
                {item.label}
              </Button>
            ))}
          </Box>
          {user && (
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5 }}>
              <Box sx={{ textAlign: 'right', display: { xs: 'none', sm: 'block' } }}>
                <Typography variant="body2" sx={{ lineHeight: 1.2 }}>
                  {user.name}
                </Typography>
              </Box>
              <Chip label={user.role} size="small" color="secondary" />
              <Button color="inherit" variant="outlined" size="small" onClick={logout}>
                Log out
              </Button>
            </Box>
          )}
        </Toolbar>
      </AppBar>
      <Container maxWidth="xl" sx={{ py: 3, flexGrow: 1 }}>
        <Outlet />
      </Container>
    </Box>
  );
}
