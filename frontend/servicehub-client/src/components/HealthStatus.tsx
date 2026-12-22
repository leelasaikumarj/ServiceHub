import { useEffect, useState } from 'react';
import { Alert, CircularProgress } from '@mui/material';
import { apiClient } from '../services/api';

type HealthState = 'loading' | 'connected' | 'unavailable';

export function HealthStatus() {
  const [state, setState] = useState<HealthState>('loading');

  useEffect(() => {
    let active = true;

    apiClient
      .get('/health')
      .then(() => {
        if (active) setState('connected');
      })
      .catch(() => {
        if (active) setState('unavailable');
      });

    return () => {
      active = false;
    };
  }, []);

  if (state === 'loading') {
    return <Alert icon={<CircularProgress size={20} />} severity="info">Checking backend connection...</Alert>;
  }

  if (state === 'connected') {
    return <Alert severity="success">Backend connection successful</Alert>;
  }

  return <Alert severity="error">Backend connection unavailable</Alert>;
}
