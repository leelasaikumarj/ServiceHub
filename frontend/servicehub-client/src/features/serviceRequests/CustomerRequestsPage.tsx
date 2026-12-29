import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom';
import {
  Alert,
  Button,
  Card,
  CardContent,
  CircularProgress,
  MenuItem,
  Pagination,
  Stack,
  TextField,
  Typography,
} from '@mui/material';
import { apiClient } from '../../services/api';
import { LocationSelector } from '../../components/LocationSelector';
import type { LocationValue } from '../../components/LocationSelector';
import { apiError } from '../auth/authUtils';
import type { Category, Page as CataloguePage, Service } from '../catalogue/catalogueApi';
import {
  cancelServiceRequest,
  createServiceRequest,
  getServiceRequest,
  listServiceRequests,
} from './serviceRequestsApi';
import type { RequestStatus, RequestType, ServiceRequest } from './serviceRequestsApi';

const statuses: RequestStatus[] = ['Open', 'Closed', 'Cancelled'];

function formatDate(value: string) {
  return new Date(value).toLocaleString();
}

export function CreateServiceRequestPage() {
  const navigate = useNavigate();
  const [categories, setCategories] = useState<Category[]>([]);
  const [services, setServices] = useState<Service[]>([]);
  const [categoryId, setCategoryId] = useState('');
  const [serviceId, setServiceId] = useState('');
  const [requestType, setRequestType] = useState<RequestType | ''>('');
  const [requiresInspection, setRequiresInspection] = useState('');
  const [description, setDescription] = useState('');
  const [location, setLocation] = useState<LocationValue>({
    addressLine: '', city: '', locality: '', state: '', postalCode: '', landmark: '', latitude: '', longitude: '',
  });
  const [locationConfirmed, setLocationConfirmed] = useState(false);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    apiClient.get<CataloguePage<Category>>('/api/v1/service-categories', { params: { pageSize: 100 } })
      .then(({ data }) => { if (active) setCategories(data.items); })
      .catch(reason => { if (active) setError(apiError(reason)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  useEffect(() => {
    let active = true;
    if (!categoryId) return () => { active = false; };
    apiClient.get<CataloguePage<Service>>('/api/v1/services', { params: { categoryId, pageSize: 100 } })
      .then(({ data }) => { if (active) setServices(data.items); })
      .catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, [categoryId]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    setError('');
    if (!requestType || requiresInspection === '') {
      setError('Select a request type and inspection preference.');
      return;
    }
    if (!locationConfirmed) {
      setError('Review and confirm the service location.');
      return;
    }
    setBusy(true);
    try {
      const request = await createServiceRequest({
        serviceId,
        description,
        requestType,
        requiresInspection: requiresInspection === 'true',
        addressLine: location.addressLine,
        city: location.city,
        locality: location.locality.trim() || null,
        state: location.state.trim() || null,
        postalCode: location.postalCode || null,
        landmark: location.landmark.trim() || null,
        latitude: Number(location.latitude),
        longitude: Number(location.longitude),
      });
      navigate(`/customer/requests/${request.id}`, { replace: true, state: { created: true } });
    } catch (reason) {
      setError(apiError(reason));
    } finally {
      setBusy(false);
    }
  }

  return <Stack spacing={2} sx={{ maxWidth: 720 }}>
    <Typography variant="h4">Create a service request</Typography>
    <Typography color="text.secondary">
      Enter a service address and coordinates manually or select them on the map.
    </Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {loading ? <CircularProgress /> : <Stack component="form" onSubmit={submit} spacing={2}>
      <TextField select label="Category" required value={categoryId}
        onChange={event => {
          setCategoryId(event.target.value);
          setServiceId('');
          setServices([]);
        }}>
        {categories.map(category => <MenuItem key={category.id} value={category.id}>{category.name}</MenuItem>)}
      </TextField>
      <TextField select label="Service" required value={serviceId} disabled={!categoryId}
        onChange={event => setServiceId(event.target.value)}>
        {services.map(service => <MenuItem key={service.id} value={service.id}>{service.name}</MenuItem>)}
      </TextField>
      <TextField select label="Request type" required value={requestType}
        onChange={event => setRequestType(event.target.value as RequestType | '')}>
        <MenuItem value="KnownProblem">I know the problem</MenuItem>
        <MenuItem value="NeedsInspection">I need a professional inspection</MenuItem>
      </TextField>
      <TextField select label="Is an inspection required?" required value={requiresInspection}
        onChange={event => setRequiresInspection(event.target.value)}>
        <MenuItem value="true">Yes</MenuItem>
        <MenuItem value="false">No</MenuItem>
      </TextField>
      <TextField label="Describe the problem or requirement" required multiline minRows={4}
        value={description} onChange={event => setDescription(event.target.value)}
        helperText="Professionals can read this description. Do not include your phone number or full address."
        slotProps={{ htmlInput: { maxLength: 3000 } }} />
      <LocationSelector value={location} confirmed={locationConfirmed}
        onChange={next => { setLocation(next); setLocationConfirmed(false); }}
        onConfirm={() => setLocationConfirmed(true)} />
      <Stack direction="row" spacing={1}>
        <Button type="submit" variant="contained" disabled={busy || categories.length === 0}>
          {busy ? 'Submitting…' : 'Submit request'}
        </Button>
        <Button component={Link} to="/customer/requests">Cancel</Button>
      </Stack>
    </Stack>}
  </Stack>;
}

export function CustomerRequestsPage() {
  const [pageNumber, setPageNumber] = useState(1);
  const [status, setStatus] = useState('');
  const [data, setData] = useState<CataloguePage<ServiceRequest> | null>(null);
  const [loadedKey, setLoadedKey] = useState('');
  const [error, setError] = useState('');
  const requestKey = `${pageNumber}:${status}`;

  useEffect(() => {
    let active = true;
    listServiceRequests(pageNumber, status ? status as RequestStatus : undefined)
      .then(value => { if (active) { setData(value); setError(''); setLoadedKey(requestKey); } })
      .catch(reason => { if (active) { setError(apiError(reason)); setLoadedKey(requestKey); } });
    return () => { active = false; };
  }, [pageNumber, status, requestKey]);

  const currentData = loadedKey === requestKey ? data : null;
  const currentError = loadedKey === requestKey ? error : '';

  return <Stack spacing={2}>
    <Typography variant="h4">My service requests</Typography>
    <Button component={Link} to="/customer/requests/new" variant="contained" sx={{ alignSelf: 'flex-start' }}>
      Create request
    </Button>
    <TextField select label="Filter by status" value={status}
      onChange={event => { setStatus(event.target.value); setPageNumber(1); }}>
      <MenuItem value="">All statuses</MenuItem>
      {statuses.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}
    </TextField>
    {currentError && <Alert severity="error">{currentError}</Alert>}
    {!currentData && !currentError && <CircularProgress />}
    {currentData?.items.length === 0 && <Typography>No service requests found.</Typography>}
    {currentData?.items.map(request => <Card key={request.id}>
      <CardContent>
        <Stack spacing={1}>
          <Typography variant="h6">{request.serviceName} · {request.status}</Typography>
          <Typography>Request ID: {request.id}</Typography>
          <Typography>Category: {request.categoryName}</Typography>
          <Typography>Requested: {formatDate(request.createdAt)}</Typography>
          <Typography>Expires: {formatDate(request.expiresAt)}</Typography>
          <Typography>Location: {request.addressLine}</Typography>
          <Button component={Link} to={`/customer/requests/${request.id}`} sx={{ alignSelf: 'flex-start' }}>
            View details
          </Button>
        </Stack>
      </CardContent>
    </Card>)}
    {currentData && currentData.totalRecords > currentData.pageSize &&
      <Pagination count={Math.ceil(currentData.totalRecords / currentData.pageSize)} page={pageNumber} onChange={(_, value) => setPageNumber(value)} />}
  </Stack>;
}

export function CustomerRequestDetailsPage() {
  const { id = '' } = useParams();
  const location = useLocation();
  const [request, setRequest] = useState<ServiceRequest | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    let active = true;
    getServiceRequest(id)
      .then(value => { if (active) { setRequest(value); setError(''); } })
      .catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, [id]);

  async function cancel() {
    if (busy || !request) return;
    setBusy(true);
    setError('');
    try {
      setRequest(await cancelServiceRequest(request.id));
    } catch (reason) {
      setError(apiError(reason));
    } finally {
      setBusy(false);
    }
  }

  return <Stack spacing={2}>
    <Typography variant="h4">Service request details</Typography>
    {location.state?.created && <Alert severity="success">Your service request was submitted.</Alert>}
    {error && <Alert severity="error">{error}</Alert>}
    {!request && !error && <CircularProgress />}
    {request && <Card><CardContent><Stack spacing={1}>
      <Typography variant="h6">{request.serviceName}</Typography>
      <Typography>Category: {request.categoryName}</Typography>
      <Typography>Status: {request.status}</Typography>
      <Typography>Request ID: {request.id}</Typography>
      <Typography>Type: {request.requestType}</Typography>
      <Typography>Inspection requested: {request.requiresInspection ? 'Yes' : 'No'}</Typography>
      <Typography>Description: {request.description}</Typography>
      <Typography>Service address: {request.addressLine}</Typography>
      {request.city && <Typography>City: {request.city}</Typography>}
      {request.locality && <Typography>General locality: {request.locality}</Typography>}
      {request.state && <Typography>State: {request.state}</Typography>}
      {request.postalCode && <Typography>PIN code: {request.postalCode}</Typography>}
      {request.landmark && <Typography>Landmark: {request.landmark}</Typography>}
      <Typography>Coordinates: {request.latitude}, {request.longitude}</Typography>
      <Typography>Created: {formatDate(request.createdAt)}</Typography>
      <Typography>Expires: {formatDate(request.expiresAt)}</Typography>
      {request.closedAt && <Typography>Closed: {formatDate(request.closedAt)}</Typography>}
      {request.cancelledAt && <Typography>Cancelled: {formatDate(request.cancelledAt)}</Typography>}
      {request.status === 'Open' && <Button color="error" onClick={cancel} disabled={busy}>Cancel request</Button>}
      <Button component={Link} to="/customer/requests">Back to requests</Button>
    </Stack></CardContent></Card>}
  </Stack>;
}
