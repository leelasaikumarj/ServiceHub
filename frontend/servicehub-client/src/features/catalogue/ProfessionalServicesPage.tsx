import { useCallback, useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Alert, Button, CircularProgress, MenuItem, Pagination, Stack, TextField, Typography } from '@mui/material';
import { apiClient } from '../../services/api';
import { apiError } from '../auth/authUtils';
import { fetchPage } from './catalogueApi';
import type { Category, OfferedService, Page, Service } from './catalogueApi';

export function ProfessionalServicesPage() {
  const [categoryPage, setCategoryPage] = useState(1);
  const [servicePage, setServicePage] = useState(1);
  const [ownPage, setOwnPage] = useState(1);
  const [categories, setCategories] = useState<Page<Category> | null>(null);
  const [services, setServices] = useState<Page<Service> | null>(null);
  const [owned, setOwned] = useState<Page<OfferedService> | null>(null);
  const [categoryId, setCategoryId] = useState('');
  const [serviceId, setServiceId] = useState('');
  const [experience, setExperience] = useState('0');
  const [description, setDescription] = useState('');
  const [editing, setEditing] = useState<OfferedService | null>(null);
  const [feeService, setFeeService] = useState<OfferedService | null>(null);
  const [inspectionFee, setInspectionFee] = useState('');
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);

  const loadOwned = useCallback(async () => {
    setOwned(await fetchPage<OfferedService>('/api/v1/professional/services', ownPage));
  }, [ownPage]);
  useEffect(() => {
    fetchPage<OfferedService>('/api/v1/professional/services', ownPage).then(setOwned).catch(reason => setError(apiError(reason)));
  }, [ownPage]);
  useEffect(() => { fetchPage<Category>('/api/v1/service-categories', categoryPage)
    .then(setCategories).catch(reason => setError(apiError(reason))); }, [categoryPage]);
  useEffect(() => {
    if (!categoryId) return;
    let active = true;
    fetchPage<Service>('/api/v1/services', servicePage, categoryId)
      .then(value => { if (active) setServices(value); })
      .catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, [categoryId, servicePage]);

  async function save(event: FormEvent) {
    event.preventDefault(); setError(''); setMessage(''); setBusy(true);
    try {
      const body = { experienceYears: Number(experience), description: description || null };
      if (editing) await apiClient.put(`/api/v1/professional/services/${editing.id}`, body);
      else await apiClient.post('/api/v1/professional/services', { ...body, serviceId });
      setEditing(null); setServiceId(''); setExperience('0'); setDescription('');
      await loadOwned(); setMessage('Service saved.');
    } catch (reason) { setError(apiError(reason)); } finally { setBusy(false); }
  }
  async function toggle(item: OfferedService) {
    setError(''); setMessage(''); setBusy(true);
    try {
      await apiClient.patch(`/api/v1/professional/services/${item.id}/status`, { isActive: !item.isActive });
      await loadOwned(); setMessage('Status updated.');
    } catch (reason) { setError(apiError(reason)); } finally { setBusy(false); }
  }

  async function saveFee(event: FormEvent) {
    event.preventDefault();
    if (!feeService || busy) return;
    setError(''); setMessage(''); setBusy(true);
    try {
      await apiClient.put(`/api/v1/professional/services/${feeService.id}/inspection-fee`,
        { inspectionFee: Number(inspectionFee) });
      await loadOwned();
      setFeeService(null); setInspectionFee(''); setMessage('Inspection fee saved.');
    } catch (reason) { setError(apiError(reason)); } finally { setBusy(false); }
  }

  async function selectService(id: string) {
    setError(''); setServiceId(''); setBusy(true);
    try {
      const { data } = await apiClient.get<Page<OfferedService>>('/api/v1/professional/services',
        { params: { serviceId: id, pageSize: 1 } });
      if (data.totalRecords) setError('This service is already associated with your profile.');
      else setServiceId(id);
    } catch (reason) { setError(apiError(reason)); } finally { setBusy(false); }
  }

  return <Stack spacing={2}>
    <Typography variant="h4">My services</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {message && <Alert severity="success">{message}</Alert>}
    <Stack component="form" onSubmit={save} spacing={2} sx={{ maxWidth: 520 }}>
      <Typography variant="h6">{editing ? `Edit ${editing.serviceName}` : 'Add a service'}</Typography>
      {!editing && <>
        <TextField select label="Category" required value={categoryId} onChange={event => { setCategoryId(event.target.value); setServiceId(''); setServices(null); setServicePage(1); }}>
          {categoryId && !categories?.items.some(x => x.id === categoryId) && <MenuItem value={categoryId}>Selected category</MenuItem>}
          {categories?.items.map(category => <MenuItem key={category.id} value={category.id}>{category.name}</MenuItem>)}
        </TextField>
        {categories && categories.totalRecords > categories.pageSize && <Pagination count={Math.ceil(categories.totalRecords / categories.pageSize)} page={categoryPage} onChange={(_, value) => setCategoryPage(value)} />}
        <TextField select label="Service" required value={serviceId} onChange={event => { void selectService(event.target.value); }} disabled={!categoryId || busy}>
          {serviceId && !services?.items.some(x => x.id === serviceId) && <MenuItem value={serviceId}>Selected service</MenuItem>}
          {services?.items.map(service => <MenuItem key={service.id} value={service.id} disabled={owned?.items.some(item => item.serviceId === service.id)}>{service.name}</MenuItem>)}
        </TextField>
        {services && services.totalRecords > services.pageSize && <Pagination count={Math.ceil(services.totalRecords / services.pageSize)} page={servicePage} onChange={(_, value) => setServicePage(value)} />}
      </>}
      <TextField label="Experience (years)" required type="number" value={experience} onChange={event => setExperience(event.target.value)} slotProps={{ htmlInput: { min: 0, max: 100, step: 1 } }} />
      <TextField label="Description" multiline value={description} onChange={event => setDescription(event.target.value)} slotProps={{ htmlInput: { maxLength: 1000 } }} />
      <Stack direction="row" spacing={1}>
        <Button type="submit" variant="contained" disabled={busy}>Save</Button>
        {editing && <Button onClick={() => { setEditing(null); setExperience('0'); setDescription(''); }}>Cancel</Button>}
      </Stack>
    </Stack>
    {feeService && <Stack component="form" onSubmit={saveFee} spacing={2} sx={{ maxWidth: 520 }}>
      <Typography variant="h6">Inspection fee: {feeService.serviceName}</Typography>
      <TextField label="Inspection fee" required type="number" value={inspectionFee}
        onChange={event => setInspectionFee(event.target.value)}
        helperText="This fee applies to future paid inspection quotations."
        slotProps={{ htmlInput: { min: 0, step: '0.01' } }} />
      <Stack direction="row" spacing={1}>
        <Button type="submit" variant="contained" disabled={busy}>Save fee</Button>
        <Button onClick={() => { setFeeService(null); setInspectionFee(''); }} disabled={busy}>Cancel</Button>
      </Stack>
    </Stack>}
    {!owned && !error && <CircularProgress />}
    {owned?.items.length === 0 && <Typography>No services selected.</Typography>}
    {owned?.items.map(item => <Stack key={item.id} direction="row" spacing={1} sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
      <Typography>{item.categoryName}: {item.serviceName} ({item.isActive ? 'active' : 'inactive'}{!item.catalogueAvailable && ', unavailable in catalogue'})</Typography>
      <Typography>Inspection fee: {item.inspectionFee == null ? 'Not configured' : `₹${item.inspectionFee.toFixed(2)}`}</Typography>
      <Button onClick={() => { setEditing(item); setExperience(String(item.experienceYears)); setDescription(item.description ?? ''); }} disabled={busy}>Edit</Button>
      <Button onClick={() => { setFeeService(item); setInspectionFee(item.inspectionFee == null ? '' : String(item.inspectionFee)); }} disabled={busy}>Set inspection fee</Button>
      <Button onClick={() => toggle(item)} disabled={busy || (!item.isActive && !item.catalogueAvailable)}>{item.isActive ? 'Deactivate' : 'Activate'}</Button>
    </Stack>)}
    {!!owned && owned.totalRecords > owned.pageSize && <Pagination count={Math.ceil(owned.totalRecords / owned.pageSize)} page={ownPage} onChange={(_, value) => setOwnPage(value)} />}
  </Stack>;
}
