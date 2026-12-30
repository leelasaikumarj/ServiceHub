import { Alert, Button, CircularProgress } from '@mui/material';
import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from './authState';
import { dashboardFor } from './authUtils';
import type { Role } from './types';

export function ProtectedRoute({ role }: { role?: Role }) {
  const { user, restoreState, retryRestore, logout } = useAuth();
  if (restoreState === 'restoring') return <CircularProgress aria-label="Restoring your session" />;
  if (restoreState === 'failed') {
    return (
      <Alert severity="error" action={<>
        <Button color="inherit" onClick={retryRestore}>Retry</Button>
        <Button color="inherit" onClick={logout}>Logout</Button>
      </>}>
        Your session could not be checked because the server did not respond correctly.
      </Alert>
    );
  }
  if (!user) return <Navigate to="/login" replace />;
  if (role && !user.roles.includes(role)) return <Navigate to={dashboardFor(user)} replace />;
  return <Outlet />;
}
