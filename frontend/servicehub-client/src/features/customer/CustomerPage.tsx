import { useEffect, useState } from 'react';
import { Alert, Button, Card, CardContent, CircularProgress, Stack, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { apiError } from '../auth/authUtils';
import { listServiceRequests } from '../serviceRequests/serviceRequestsApi';
import type { RequestStatus } from '../serviceRequests/serviceRequestsApi';

export function CustomerPage() {
  const [counts, setCounts] = useState<{ total: number; Open: number; Closed: number; Cancelled: number } | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    const statuses: RequestStatus[] = ['Open', 'Closed', 'Cancelled'];
    Promise.all([
      listServiceRequests(1, undefined, 1),
      ...statuses.map(status => listServiceRequests(1, status, 1)),
    ]).then(([all, open, closed, cancelled]) => {
      if (active) setCounts({
        total: all.totalRecords,
        Open: open.totalRecords,
        Closed: closed.totalRecords,
        Cancelled: cancelled.totalRecords,
      });
    }).catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, []);

  return <Stack spacing={2}>
    <Typography variant="h4">Customer dashboard</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {!counts && !error && <CircularProgress />}
    {counts && <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
      {(['total', 'Open', 'Closed', 'Cancelled'] as const).map(key =>
        <Card key={key} sx={{ flex: 1 }}><CardContent>
          <Typography color="text.secondary">{key === 'total' ? 'Total requests' : `${key} requests`}</Typography>
          <Typography variant="h4">{counts[key]}</Typography>
        </CardContent></Card>)}
    </Stack>}
    <Stack direction="row" spacing={1}>
      <Button component={Link} to="/customer/requests" variant="outlined">My requests</Button>
      <Button component={Link} to="/customer/requests/new" variant="contained">Create request</Button>
    </Stack>
  </Stack>;
}
