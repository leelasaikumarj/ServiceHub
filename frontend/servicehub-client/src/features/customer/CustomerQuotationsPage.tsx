import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { Alert, Button, Card, CardContent, CircularProgress, Pagination, Stack, Typography } from '@mui/material';
import type { Page } from '../catalogue/catalogueApi';
import { apiError } from '../auth/authUtils';
import { InspectionTerms, PartyIdentity, QuotationAmount, QuotationStatusChip } from '../../components/QuotationDisplay';
import { getReceivedQuotation, listReceivedQuotations } from './customerQuotationApi';
import type { CustomerQuotation } from './customerQuotationApi';
import { CustomerQuotationDecisions } from './CustomerQuotationDecisions';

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
      <Typography variant="caption" color="text.secondary">Customer request reference: {id}</Typography>
      {quotations.map(quotation => <Card key={quotation.id} variant="outlined"><CardContent><Stack spacing={1}>
        <PartyIdentity role="Professional" name={quotation.professionalName} id={quotation.professionalProfileId} />
        <QuotationAmount amount={quotation.originalAmount} />
        <QuotationStatusChip status={quotation.status} />
        <InspectionTerms required={quotation.requiresInspection}
          isPaid={quotation.inspectionIsPaid} fee={quotation.inspectionFeeSnapshot} />
        {typeof quotation.professionalExperienceYears === 'number' &&
          <Typography>Professional experience for this service: {quotation.professionalExperienceYears} years</Typography>}
        <Typography>Quotation details: {quotation.description || 'No details provided.'}</Typography>
        <Typography variant="body2" color="text.secondary">
          Submitted: {formatDate(quotation.submittedAt)} · Quotation expires: {formatDate(quotation.expiresAt)}
        </Typography>
        <CustomerQuotationDecisions quotation={quotation} onChanged={updated => setData(current =>
          current ? {
            ...current,
            items: current.items.map(item => item.id === updated.id ? updated : item),
          } : current)} />
        <Button component={Link} to={`/customer/quotations/${quotation.id}`} sx={{ alignSelf: 'flex-start' }}>View quotation details</Button>
      </Stack></CardContent></Card>)}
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
      <PartyIdentity role="Professional" name={quotation.professionalName} id={quotation.professionalProfileId} />
      <Typography variant="h6">{quotation.serviceName}</Typography>
      <Typography variant="caption" color="text.secondary">Customer request reference: {quotation.serviceRequestId}</Typography>
      <Typography>Request: {quotation.requestDescription}</Typography>
      <QuotationAmount amount={quotation.originalAmount} />
      <QuotationStatusChip status={quotation.status} />
      <InspectionTerms required={quotation.requiresInspection}
        isPaid={quotation.inspectionIsPaid} fee={quotation.inspectionFeeSnapshot} />
      {typeof quotation.professionalExperienceYears === 'number' &&
        <Typography>Professional experience for this service: {quotation.professionalExperienceYears} years</Typography>}
      <Typography>Description: {quotation.description || 'No quotation description provided.'}</Typography>
      <Typography>Submitted: {formatDate(quotation.submittedAt)}</Typography>
      <Typography>Quotation expires: {formatDate(quotation.expiresAt)}</Typography>
      <CustomerQuotationDecisions quotation={quotation} onChanged={setQuotation} />
      <Button component={Link} to="/customer/quotations" sx={{ alignSelf: 'flex-start' }}>Back to received quotations</Button>
    </Stack></CardContent></Card>}
  </Stack>;
}
