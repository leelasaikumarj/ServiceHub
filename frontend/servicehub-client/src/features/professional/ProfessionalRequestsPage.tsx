import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import {
  Alert, Button, Card, CardContent, CircularProgress, Dialog, DialogActions, DialogContent,
  DialogContentText, DialogTitle, MenuItem, Pagination,
  Stack, TextField, Typography,
} from '@mui/material';
import type { FormEvent } from 'react';
import { apiError } from '../auth/authUtils';
import type { Page } from '../catalogue/catalogueApi';
import {
  getProfessionalRequest,
  listProfessionalRequests,
  submitQuotation,
  acceptInspectionAssignment,
  completeInspection,
  listMyQuotations,
  getMyQuotation,
  locationLabel,
  confirmInspectionPayment,
} from './professionalQuotationApi';
import type { ProfessionalRequestInfo, QuotationInfo } from './professionalQuotationApi';
import { ProfessionalLocation } from './ProfessionalLocation';
import {
  InspectionTerms, PartyIdentity, QuotationAmount, QuotationStatusChip, SettlementSummary,
} from '../../components/QuotationDisplay';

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
          <PartyIdentity role="Customer" name={request.customerDisplayName} id={request.customerProfileId} />
          <Typography variant="h6">{request.serviceName} - {request.categoryName}</Typography>
          <Typography variant="caption" color="text.secondary">Request reference: {request.id}</Typography>
          <Typography>{request.description}</Typography>
          <Typography>Location: {locationLabel(request)}</Typography>
          <Typography>Request type: {request.requestType === 'KnownProblem' ? 'Direct Service Request' : 'Inspection Required'}</Typography>
          {request.requestType === 'NeedsInspection' &&
            <Typography>Inspection assignment: {request.inspectionAssignmentStatus}</Typography>}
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
  const [inspectionPayment, setInspectionPayment] = useState('');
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
    if (request.requestType === 'NeedsInspection' && !inspectionPayment) {
      setError('Select whether the inspection is free or paid.');
      return;
    }
    setError('');
    setBusy(true);
    try {
      const quotation = await submitQuotation(request.id, numericAmount, description,
        request.requestType === 'NeedsInspection' ? inspectionPayment === 'paid' : undefined);
      navigate(`/professional/quotations/${quotation.id}`);
    } catch (reason) {
      setError(apiError(reason));
    } finally {
      setBusy(false);
    }
  }

  async function acceptInspection() {
    if (!request || busy) return;
    setError('');
    setBusy(true);
    try {
      setRequest(await acceptInspectionAssignment(request.id));
    } catch (reason) {
      setError(apiError(reason));
    } finally {
      setBusy(false);
    }
  }

  async function markInspectionCompleted() {
    if (!request || busy) return;
    setError('');
    setBusy(true);
    try {
      setRequest(await completeInspection(request.id));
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
        <PartyIdentity role="Customer" name={request.customerDisplayName} id={request.customerProfileId} />
        <Typography variant="h6">{request.serviceName}</Typography>
        <Typography variant="caption" color="text.secondary">Request reference: {request.id}</Typography>
        <Typography>Category: {request.categoryName}</Typography>
        <Typography>Request type: {request.requestType === 'KnownProblem' ? 'Direct Service Request' : 'Inspection Required'}</Typography>
        {request.requestType === 'NeedsInspection' &&
          <Typography>Inspection assignment: {request.inspectionAssignmentStatus}</Typography>}
        <Typography>Description: {request.description}</Typography>
        <ProfessionalLocation location={request} />
        {request.addressLine && <Typography>Full service address: {request.addressLine}</Typography>}
        {request.landmark && <Typography>Landmark: {request.landmark}</Typography>}
        <Typography>Created: {formatDate(request.createdAt)}</Typography>
        <Typography>Expires: {formatDate(request.expiresAt)}</Typography>
      </Stack></CardContent></Card>
      {request.requestType === 'NeedsInspection' && request.inspectionAssignmentStatus === 'Available' &&
        <Button onClick={acceptInspection} variant="contained" disabled={busy} sx={{ alignSelf: 'flex-start' }}>
          Accept inspection
        </Button>}
      {request.requestType === 'NeedsInspection' && request.inspectionAssignmentStatus === 'Assigned' &&
        <Button onClick={markInspectionCompleted} variant="contained" disabled={busy} sx={{ alignSelf: 'flex-start' }}>
          Mark inspection completed
        </Button>}
      {request.requestType === 'NeedsInspection' && request.inspectionAssignmentStatus === 'Completed' &&
        <Alert severity="success">Inspection completed and recorded.</Alert>}
      {request.hasSubmittedQuotation && request.submittedQuotation
        ? <Alert severity="success">
          Original quotation submitted: ₹{request.submittedQuotation.originalAmount.toFixed(2)} ({request.submittedQuotation.status})
        </Alert>
        : (request.requestType === 'KnownProblem' || request.inspectionAssignmentStatus === 'Completed') &&
          <Stack component="form" onSubmit={submit} spacing={2}>
          <Typography variant="h6">Submit original quotation</Typography>
          <TextField label="Amount" required type="number" value={amount}
            onChange={event => setAmount(event.target.value)}
            slotProps={{ htmlInput: { min: 0.01, step: '0.01' } }} />
          <TextField label="Proposed work description" multiline minRows={3} value={description}
            onChange={event => setDescription(event.target.value)}
            slotProps={{ htmlInput: { maxLength: 2000 } }} />
          {request.requestType === 'NeedsInspection' && <TextField select required label="Inspection fee option"
            value={inspectionPayment} onChange={event => setInspectionPayment(event.target.value)}
            helperText={request.configuredInspectionFee == null
              ? 'Configure a fee on My services before offering a paid inspection.'
              : `Paid inspection fee: ₹${request.configuredInspectionFee.toFixed(2)}; payable directly to you.`}>
            <MenuItem value="free">No inspection fee</MenuItem>
            <MenuItem value="paid" disabled={request.configuredInspectionFee == null}>Charge configured inspection fee</MenuItem>
          </TextField>}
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
          <PartyIdentity role="Customer" name={quotation.customerDisplayName} id={quotation.customerProfileId} />
          <Typography variant="h6">{quotation.serviceName}</Typography>
          <Typography variant="caption" color="text.secondary">Request reference: {quotation.serviceRequestId}</Typography>
          <QuotationAmount amount={quotation.originalAmount} />
          <QuotationStatusChip status={quotation.status} />
          <InspectionTerms required={quotation.requestType === 'NeedsInspection'}
            isPaid={quotation.inspectionIsPaid} fee={quotation.inspectionFeeSnapshot} />
          {quotation.requestType === 'NeedsInspection' && quotation.inspectionAssignmentStatus !== 'NotApplicable' &&
            <Typography>Inspection assignment: {quotation.inspectionAssignmentStatus}</Typography>}
          <Typography>{quotation.requestDescription}</Typography>
          <Typography>Location: {locationLabel(quotation)}</Typography>
          {quotation.addressLine && <Typography>Full service address: {quotation.addressLine}</Typography>}
          {quotation.landmark && <Typography>Landmark: {quotation.landmark}</Typography>}
          <Typography variant="body2" color="text.secondary">
            Request created: {formatDate(quotation.requestCreatedAt)} · Request expires: {formatDate(quotation.requestExpiresAt)}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Submitted: {formatDate(quotation.submittedAt)} · Quotation expires: {formatDate(quotation.expiresAt)}
          </Typography>
          <SettlementSummary settlement={quotation.settlement} />
          <ProfessionalPaymentAcknowledgement quotation={quotation} onChanged={updated => setData(current =>
            current ? {
              ...current,
              items: current.items.map(item => item.id === updated.id ? updated : item),
            } : current)} />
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
      <PartyIdentity role="Customer" name={quotation.customerDisplayName} id={quotation.customerProfileId} />
      <Typography variant="h6">{quotation.serviceName}</Typography>
      <Typography variant="caption" color="text.secondary">Request reference: {quotation.serviceRequestId}</Typography>
      <QuotationAmount amount={quotation.originalAmount} />
      <QuotationStatusChip status={quotation.status} />
      <InspectionTerms required={quotation.requestType === 'NeedsInspection'}
        isPaid={quotation.inspectionIsPaid} fee={quotation.inspectionFeeSnapshot} />
      {quotation.requestType === 'NeedsInspection' && quotation.inspectionAssignmentStatus !== 'NotApplicable' &&
        <Typography>Inspection assignment: {quotation.inspectionAssignmentStatus}</Typography>}
      <Typography>Request description: {quotation.requestDescription}</Typography>
      <Typography>Request created: {formatDate(quotation.requestCreatedAt)} · Expires: {formatDate(quotation.requestExpiresAt)}</Typography>
      <ProfessionalLocation location={quotation} />
      {quotation.addressLine && <Typography>Full service address: {quotation.addressLine}</Typography>}
      {quotation.landmark && <Typography>Landmark: {quotation.landmark}</Typography>}
      <Typography>Description: {quotation.description || 'No additional description provided.'}</Typography>
      <Typography>Submitted: {formatDate(quotation.submittedAt)}</Typography>
      <Typography>Quotation expires: {formatDate(quotation.expiresAt)}</Typography>
      <SettlementSummary settlement={quotation.settlement} />
      <ProfessionalPaymentAcknowledgement quotation={quotation} onChanged={setQuotation} />
      <Button component={Link} to="/professional/quotations" sx={{ alignSelf: 'flex-start' }}>Back to quotations</Button>
    </Stack></CardContent></Card>}
  </Stack>;
}

function ProfessionalPaymentAcknowledgement({
  quotation,
  onChanged,
}: {
  quotation: QuotationInfo;
  onChanged: (quotation: QuotationInfo) => void;
}) {
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const payment = quotation.settlement.inspectionPayment;
  if (!payment || payment.status !== 'AwaitingConfirmation') return null;

  async function confirmReceipt() {
    if (busy) return;
    setBusy(true);
    setError('');
    try {
      onChanged(await confirmInspectionPayment(quotation.id));
      setConfirming(false);
    } catch (reason) {
      setError(apiError(reason));
    } finally {
      setBusy(false);
    }
  }

  return <Stack spacing={1} sx={{ alignItems: 'flex-start' }}>
    {error && <Alert severity="error">{error}</Alert>}
    <Button variant="contained" onClick={() => setConfirming(true)}>
      Confirm payment received
    </Button>
    <Dialog open={confirming} onClose={busy ? undefined : () => setConfirming(false)}>
      <DialogTitle>Confirm inspection fee receipt?</DialogTitle>
      <DialogContent>
        <DialogContentText>
          Confirm that you received ₹{payment.amount.toFixed(2)} directly from the customer.
          This records the manual acknowledgement; it does not collect or transfer payment.
        </DialogContentText>
      </DialogContent>
      <DialogActions>
        <Button onClick={() => setConfirming(false)} disabled={busy}>Cancel</Button>
        <Button variant="contained" onClick={confirmReceipt} disabled={busy}>Confirm receipt</Button>
      </DialogActions>
    </Dialog>
  </Stack>;
}
