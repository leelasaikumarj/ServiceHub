import { useEffect, useState } from 'react';
import { Alert, Card, CardContent, CircularProgress, Grid, Typography, Button, Stack } from '@mui/material';
import { Link } from 'react-router-dom';
import { getProfessionalSummary } from './professionalQuotationApi';
import type { ProfessionalQuotationSummary } from './professionalQuotationApi';
import { apiError } from '../auth/authUtils';

export function ProfessionalPage() {
  const [summary, setSummary] = useState<ProfessionalQuotationSummary | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    getProfessionalSummary().then(setSummary).catch(reason => setError(apiError(reason)));
  }, []);
  return (
    <Stack spacing={2}>
      <Typography variant="h4" gutterBottom>Professional</Typography>
      {error && <Alert severity="error">{error}</Alert>}
      {!summary && !error && <CircularProgress />}
      {summary && <Grid container spacing={2}>
        {([
          ['Available requests', summary.availableRequests],
          ['Requests already quoted', summary.quotedRequests],
          ['Active quotations', summary.activeQuotations],
          ['Expired quotations', summary.expiredQuotations],
          ['Inspection payments to confirm', summary.paymentsAwaitingConfirmation],
        ] as const).map(([label, value]) => <Grid key={label} size={{ xs: 12, sm: 6, md: 3 }}>
          <Card><CardContent>
            <Typography color="text.secondary">{label}</Typography>
            <Typography variant="h4">{value}</Typography>
          </CardContent></Card>
        </Grid>)}
      </Grid>}
      {summary && summary.paymentsAwaitingConfirmation > 0 &&
        <Alert severity="info">
          {summary.paymentsAwaitingConfirmation} inspection fee payment
          {summary.paymentsAwaitingConfirmation === 1 ? ' is' : 's are'} waiting for your confirmation.
          {' '}<Button component={Link} to="/professional/quotations" size="small">Review quotations</Button>
        </Alert>}
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
        <Button component={Link} to="/professional/requests" variant="contained">Available requests</Button>
        <Button component={Link} to="/professional/quotations" variant="outlined">My quotations</Button>
        <Button component={Link} to="/professional/services" variant="outlined">My services</Button>
      </Stack>
    </Stack>
  );
}
