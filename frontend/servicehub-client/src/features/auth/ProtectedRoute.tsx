import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from './authState';
import { dashboardFor } from './authUtils';
import type { Role } from './types';

export function ProtectedRoute({ role }: { role?: Role }) {
  const { user } = useAuth();
  if (!user) return <Navigate to="/login" replace />;
  if (role && !user.roles.includes(role)) return <Navigate to={dashboardFor(user)} replace />;
  return <Outlet />;
}
