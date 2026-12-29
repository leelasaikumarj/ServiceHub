import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import {
  Alert, Button, Card, CardContent, CircularProgress, MenuItem, Pagination,
  Stack, TextField, Typography,
} from '@mui/material';
import type { FormEvent } from 'react';
import { apiError } from '../auth/authUtils';
import type { Page } from '../catalogue/catalogueApi';
import {
  getProfessionalRequest,
  listProfessionalRequests,
  submitQuotation,
  listMyQuotations,
  getMyQuotation,
  locationLabel,
} from './professionalQuotationApi';
import type { ProfessionalRequestInfo, QuotationInfo } from './professionalQuotationApi';
import { ProfessionalLocation } from './ProfessionalLocation';

function formatDate(value: string) {
  return new Date(value).toLocaleString();
}

export function ProfessionalRequestsPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [requestType, setRequestType] = useState('');
  const [requiresInspection, setRequiresInspection] = useState('');
  const [data, setData] = useState<Page<ProfessionalRequestInfo> | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    listProfessionalRequests(page, 10, {
      search: search || undefined,
      requestType: requestType || undefined,
      requiresInspection: requiresInspection === '' ? undefined : requiresInspection === 'true',
    }).then(value => { if (active) { setData(value); setError(''); } })
      .catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, [page, search, requestType, requiresInspection]);

  return <Stack spacing={2}>
    <Typography variant="h4">Available requests</Typography>
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
      <TextField label="Search" value={search} onChange={event => { setSearch(event.target.value); setPage(1); }} />
      <TextField select label="Request type" value={requestType}
        onChange={event => { setRequestType(event.target.value); setPage(1); }} sx={{ minWidth: 220 }}>
        <MenuItem value="">All types</MenuItem>
        <MenuItem value="KnownProblem">Known problem</MenuItem>
        <MenuItem value="NeedsInspection">Needs inspection</MenuItem>
      </TextField>
      <TextField select label="Inspection" value={requiresInspection}
        onChange={event => { setRequiresInspection(event.target.value); setPage(1); }} sx={{ minWidth: 180 }}>
        <MenuItem value="">Any</MenuItem>
        <MenuItem value="true">Required</MenuItem>
        <MenuItem value="false">Not required</MenuItem>
      </TextField>
    </Stack>
    {error && <Alert severity="error">{error}</Alert>}
    {!data && !error && <CircularProgress />}
    {data?.items.length === 0 && <Typography>No matching open requests found.</Typography>}
    {data?.items.map(request => <Card key={request.id}>
      <CardContent>
        <Stack spacing={1}>
          <Typography variant="h6">{request.serviceName} - {request.categoryName}</Typography>
          <Typography>Request reference: {request.id}</Typography>
          <Typography>{request.description}</Typography>
          <Typography>Location: {locationLabel(request)}</Typography>
          <Typography>Inspection: {request.requiresInspection ? 'Required' : 'Not required'}</Typography>
          <Typography>Created: {formatDate(request.createdAt)} · Expires: {formatDate(request.expiresAt)}</Typography>
          {request.hasSubmittedQuotation && <Alert severity="success">Quotation submitted: {request.submittedQuotation?.status}</Alert>}
          <Button component={Link} to={`/professional/requests/${request.id}`} sx={{ alignSelf: 'flex-start' }}>
            View details
          </Button>
        </Stack>
      </CardContent>
    </Card>)}
    {data && data.totalRecords > data.pageSize &&
      <Pagination count={Math.ceil(data.totalRecords / data.pageSize)} page={page} onChange={(_, value) => setPage(value)} />}
  </Stack>;
}

export function ProfessionalRequestDetailsPage() {
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const [request, setRequest] = useState<ProfessionalRequestInfo | null>(null);
  const [amount, setAmount] = useState('');
  const [description, setDescription] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    getProfessionalRequest(id).then(setRequest).catch(reason => setError(apiError(reason)));
  }, [id]);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!request || busy) return;
    const numericAmount = Number(amount);
    if (!Number.isFinite(numericAmount) || numericAmount <= 0) {
      setError('Amount must be greater than zero.');
      return;
    }
    setError('');
    setBusy(true);
    try {
      const quotation = await submitQuotation(request.id, numericAmount, description);
      navigate(`/professional/quotations/${quotation.id}`);
    } catch (reason) {
      setError(apiError(reason));
    } finally {
      setBusy(false);
    }
  }

  return <Stack spacing={2}>
    <Typography variant="h4">Request details</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {!request && !error && <CircularProgress />}
    {request && <>
      <Card><CardContent><Stack spacing={1}>
        <Typography variant="h6">{request.serviceName}</Typography>
        <Typography>Request reference: {request.id}</Typography>
        <Typography>Category: {request.categoryName}</Typography>
        <Typography>Type: {request.requestType}</Typography>
        <Typography>Inspection: {request.requiresInspection ? 'Required' : 'Not required'}</Typography>
        <Typography>Description: {request.description}</Typography>
        <ProfessionalLocation location={request} />
        <Typography>Created: {formatDate(request.createdAt)}</Typography>
        <Typography>Expires: {formatDate(request.expiresAt)}</Typography>
      </Stack></CardContent></Card>
      {request.hasSubmittedQuotation && request.submittedQuotation
        ? <Alert severity="success">
          Original quotation submitted: ₹{request.submittedQuotation.originalAmount.toFixed(2)} ({request.submittedQuotation.status})
        </Alert>
        : <Stack component="form" onSubmit={submit} spacing={2}>
          <Typography variant="h6">Submit original quotation</Typography>
          <TextField label="Amount" required type="number" value={amount}
            onChange={event => setAmount(event.target.value)}
            slotProps={{ htmlInput: { min: 0.01, step: '0.01' } }} />
          <TextField label="Proposed work description" multiline minRows={3} value={description}
            onChange={event => setDescription(event.target.value)}
            slotProps={{ htmlInput: { maxLength: 2000 } }} />
          <Button type="submit" variant="contained" disabled={busy} sx={{ alignSelf: 'flex-start' }}>
            Submit quotation
          </Button>
        </Stack>}
    </>}
  </Stack>;
}

export function ProfessionalQuotationsPage() {
  const [page, setPage] = useState(1);
  const [data, setData] = useState<Page<QuotationInfo> | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    listMyQuotations(page).then(setData).catch(reason => setError(apiError(reason)));
  }, [page]);
  return <Stack spacing={2}>
    <Typography variant="h4">My quotations</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {!data && !error && <CircularProgress />}
    {data?.items.length === 0 && <Typography>No quotations submitted.</Typography>}
    {data?.items.map(quotation => <Card key={quotation.id}>
      <CardContent>
        <Stack spacing={1}>
          <Typography variant="h6">{quotation.serviceName} - ₹{quotation.originalAmount.toFixed(2)}</Typography>
          <Typography>Request reference: {quotation.serviceRequestId}</Typography>
          <Typography>{quotation.requestDescription}</Typography>
          <Typography>Location: {locationLabel(quotation)}</Typography>
          <Typography>Request created: {formatDate(quotation.requestCreatedAt)} · Expires: {formatDate(quotation.requestExpiresAt)}</Typography>
          <Typography>Status: {quotation.status}</Typography>
          <Typography>Submitted: {formatDate(quotation.submittedAt)}</Typography>
          <Typography>Expires: {formatDate(quotation.expiresAt)}</Typography>
          <Button component={Link} to={`/professional/quotations/${quotation.id}`} sx={{ alignSelf: 'flex-start' }}>
            View quotation
          </Button>
        </Stack>
      </CardContent>
    </Card>)}
    {data && data.totalRecords > data.pageSize &&
      <Pagination count={Math.ceil(data.totalRecords / data.pageSize)} page={page} onChange={(_, value) => setPage(value)} />}
  </Stack>;
}

export function ProfessionalQuotationDetailsPage() {
  const { id = '' } = useParams();
  const [quotation, setQuotation] = useState<QuotationInfo | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    getMyQuotation(id).then(setQuotation).catch(reason => setError(apiError(reason)));
  }, [id]);
  return <Stack spacing={2}>
    <Typography variant="h4">Quotation details</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {!quotation && !error && <CircularProgress />}
    {quotation && <Card><CardContent><Stack spacing={1}>
      <Typography variant="h6">{quotation.serviceName} - ₹{quotation.originalAmount.toFixed(2)}</Typography>
      <Typography>Request reference: {quotation.serviceRequestId}</Typography>
      <Typography>Request description: {quotation.requestDescription}</Typography>
      <Typography>Request created: {formatDate(quotation.requestCreatedAt)} · Expires: {formatDate(quotation.requestExpiresAt)}</Typography>
      <ProfessionalLocation location={quotation} />
      <Typography>Status: {quotation.status}</Typography>
      <Typography>Description: {quotation.description || 'No additional description provided.'}</Typography>
      <Typography>Submitted: {formatDate(quotation.submittedAt)}</Typography>
      <Typography>Expires: {formatDate(quotation.expiresAt)}</Typography>
      <Button component={Link} to="/professional/quotations" sx={{ alignSelf: 'flex-start' }}>Back to quotations</Button>
    </Stack></CardContent></Card>}
  </Stack>;
}
