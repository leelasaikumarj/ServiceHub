import { useEffect, useState } from 'react';
import { Alert, Button, Card, CardContent, CircularProgress, Stack, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { apiError } from '../auth/authUtils';
import { getCustomerDashboard } from './customerQuotationApi';
import type { CustomerDashboard } from './customerQuotationApi';

export function CustomerPage() {
  const [counts, setCounts] = useState<CustomerDashboard | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    getCustomerDashboard().then(value => { if (active) setCounts(value); })
      .catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, []);

  return <Stack spacing={2}>
    <Typography variant="h4">Customer dashboard</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {!counts && !error && <CircularProgress />}
    {counts && <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
      {([
        ['totalRequests', 'Total requests'],
        ['openRequests', 'Open requests'],
        ['requestsWithQuotations', 'Requests with quotations'],
        ['totalQuotations', 'Received quotations'],
      ] as const).map(([key, label]) =>
        <Card key={key} sx={{ flex: 1 }}><CardContent>
          <Typography color="text.secondary">{label}</Typography>
          <Typography variant="h4">{counts[key]}</Typography>
        </CardContent></Card>)}
    </Stack>}
    <Stack direction="row" spacing={1}>
      <Button component={Link} to="/customer/requests" variant="outlined">My requests</Button>
      <Button component={Link} to="/customer/quotations" variant="outlined">Received quotations</Button>
      <Button component={Link} to="/customer/requests/new" variant="contained">Create request</Button>
    </Stack>
  </Stack>;
}
