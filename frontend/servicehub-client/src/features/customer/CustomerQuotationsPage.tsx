import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { Alert, Button, Card, CardContent, CircularProgress, Pagination, Stack, Typography } from '@mui/material';
import type { Page } from '../catalogue/catalogueApi';
import { apiError } from '../auth/authUtils';
import { getReceivedQuotation, listReceivedQuotations } from './customerQuotationApi';
import type { CustomerQuotation } from './customerQuotationApi';

const formatDate = (value: string) => new Date(value).toLocaleString();

export function CustomerQuotationsPage() {
  const [page, setPage] = useState(1);
  const [data, setData] = useState<Page<CustomerQuotation> | null>(null);
  const [error, setError] = useState('');
  const [loadedPage, setLoadedPage] = useState(0);

  useEffect(() => {
    let active = true;
    listReceivedQuotations(page)
      .then(result => { if (active) { setData(result); setError(''); setLoadedPage(page); } })
      .catch(reason => { if (active) { setError(apiError(reason)); setLoadedPage(page); } });
    return () => { active = false; };
  }, [page]);

  const current = loadedPage === page && !error ? data : null;
  const groups = new Map<string, CustomerQuotation[]>();
  current?.items.forEach(item => {
    const group = groups.get(item.serviceRequestId) ?? [];
    group.push(item);
    groups.set(item.serviceRequestId, group);
  });
  return <Stack spacing={2}>
    <Typography variant="h4">Received quotations</Typography>
    {loadedPage === page && error && <Alert severity="error">{error}</Alert>}
    {loadedPage !== page && <CircularProgress />}
    {current?.items.length === 0 && <Typography>No quotations received.</Typography>}
    {[...groups.entries()].map(([id, quotations]) => <Card key={id}><CardContent><Stack spacing={2}>
      <Typography variant="h6">{quotations[0].serviceName}</Typography>
      <Typography>{quotations[0].requestDescription}</Typography>
      <Typography>Request reference: {id}</Typography>
      {quotations.map(quotation => <Stack key={quotation.id} spacing={0.5}>
        <Typography variant="subtitle1">{quotation.professionalName} · ₹{quotation.originalAmount.toFixed(2)} · {quotation.status}</Typography>
        <Typography>{quotation.description || 'No quotation description provided.'}</Typography>
        <Typography>Estimated duration: Not provided</Typography>
        <Typography>Submitted: {formatDate(quotation.submittedAt)} · Expires: {formatDate(quotation.expiresAt)}</Typography>
        <Button component={Link} to={`/customer/quotations/${quotation.id}`} sx={{ alignSelf: 'flex-start' }}>View quotation</Button>
      </Stack>)}
    </Stack></CardContent></Card>)}
    {current && current.totalRecords > current.pageSize && <>
      <Typography variant="body2">A request with many quotations may continue on another page.</Typography>
      <Pagination count={Math.ceil(current.totalRecords / current.pageSize)} page={page} onChange={(_, value) => setPage(value)} />
    </>}
  </Stack>;
}

export function CustomerQuotationDetailsPage() {
  const { id = '' } = useParams();
  const [quotation, setQuotation] = useState<CustomerQuotation | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    getReceivedQuotation(id).then(value => { if (active) setQuotation(value); })
      .catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, [id]);
  return <Stack spacing={2}>
    <Typography variant="h4">Quotation details</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {!quotation && !error && <CircularProgress />}
    {quotation && <Card><CardContent><Stack spacing={1}>
      <Typography variant="h6">{quotation.serviceName}</Typography>
      <Typography>Request reference: {quotation.serviceRequestId}</Typography>
      <Typography>Request: {quotation.requestDescription}</Typography>
      <Typography>Professional: {quotation.professionalName}</Typography>
      <Typography>Amount: ₹{quotation.originalAmount.toFixed(2)}</Typography>
      <Typography>Description: {quotation.description || 'No quotation description provided.'}</Typography>
      <Typography>Estimated duration: Not provided</Typography>
      <Typography>Status: {quotation.status}</Typography>
      <Typography>Submitted: {formatDate(quotation.submittedAt)}</Typography>
      <Typography>Expires: {formatDate(quotation.expiresAt)}</Typography>
      <Button component={Link} to="/customer/quotations" sx={{ alignSelf: 'flex-start' }}>Back to received quotations</Button>
    </Stack></CardContent></Card>}
  </Stack>;
}
