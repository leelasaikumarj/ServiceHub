import { useCallback, useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Alert, Button, CircularProgress, MenuItem, Pagination, Stack, TextField, Typography } from '@mui/material';
import { apiClient } from '../../services/api';
import { apiError } from '../auth/authUtils';
import { fetchPage } from './catalogueApi';
import type { Category, Page, Service } from './catalogueApi';

type Item = Category | Service;
type Draft = { name: string; description: string; imageUrl: string; displayOrder: number; categoryId: string };
const emptyDraft: Draft = { name: '', description: '', imageUrl: '', displayOrder: 0, categoryId: '' };

function AdminCataloguePage({ type }: { type: 'categories' | 'services' }) {
  const isService = type === 'services';
  const path = isService ? '/api/v1/admin/services' : '/api/v1/admin/service-categories';
  const [page, setPage] = useState(1);
  const [data, setData] = useState<Page<Item> | null>(null);
  const [categoryPage, setCategoryPage] = useState(1);
  const [categories, setCategories] = useState<Page<Category> | null>(null);
  const [listCategoryId, setListCategoryId] = useState('');
  const [draft, setDraft] = useState<Draft>(emptyDraft);
  const [editing, setEditing] = useState<string | null>(null);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    const result = await fetchPage<Item>(path, page, listCategoryId);
    setData(result);
  }, [path, page, listCategoryId]);

  useEffect(() => {
    fetchPage<Item>(path, page, listCategoryId).then(setData).catch(reason => setError(apiError(reason)));
  }, [path, page, listCategoryId]);
  useEffect(() => {
    if (isService) fetchPage<Category>('/api/v1/admin/service-categories', categoryPage)
      .then(setCategories).catch(reason => setError(apiError(reason)));
  }, [isService, categoryPage]);

  async function save(event: FormEvent) {
    event.preventDefault();
    setError(''); setMessage(''); setBusy(true);
    const body = { name: draft.name, description: draft.description || null, imageUrl: draft.imageUrl || null,
      displayOrder: draft.displayOrder, ...(isService ? { categoryId: draft.categoryId } : {}) };
    try {
      if (editing) await apiClient.put(`${path}/${editing}`, body);
      else await apiClient.post(path, body);
      setDraft(emptyDraft); setEditing(null); await load(); setMessage('Saved successfully.');
    } catch (reason) { setError(apiError(reason)); } finally { setBusy(false); }
  }

  async function toggle(item: Item) {
    setError(''); setMessage(''); setBusy(true);
    try {
      await apiClient.patch(`${path}/${item.id}/status`, { isActive: !item.isActive });
      await load(); setMessage('Status updated.');
    } catch (reason) { setError(apiError(reason)); } finally { setBusy(false); }
  }

  function edit(item: Item) {
    setEditing(item.id);
    setDraft({ name: item.name, description: item.description ?? '', imageUrl: item.imageUrl ?? '',
      displayOrder: item.displayOrder, categoryId: 'categoryId' in item ? item.categoryId : '' });
  }

  return <Stack spacing={2}>
    <Typography variant="h4">Manage {type}</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {message && <Alert severity="success">{message}</Alert>}
    <Stack component="form" onSubmit={save} spacing={2} sx={{ maxWidth: 520 }}>
      <Typography variant="h6">{editing ? 'Edit' : 'Add'} {isService ? 'service' : 'category'}</Typography>
      {isService && <>
        <TextField select label="Category" required value={draft.categoryId} onChange={event => setDraft({ ...draft, categoryId: event.target.value })}>
          {draft.categoryId && !categories?.items.some(x => x.id === draft.categoryId) &&
            <MenuItem value={draft.categoryId}>Selected category</MenuItem>}
          {categories?.items.map(category => <MenuItem key={category.id} value={category.id} disabled={!category.isActive && category.id !== draft.categoryId}>
            {category.name}{!category.isActive && ' (inactive)'}
          </MenuItem>)}
        </TextField>
        {categories && categories.totalRecords > categories.pageSize && <Pagination count={Math.ceil(categories.totalRecords / categories.pageSize)} page={categoryPage} onChange={(_, value) => setCategoryPage(value)} />}
      </>}
      <TextField label="Name" required value={draft.name} onChange={event => setDraft({ ...draft, name: event.target.value })} slotProps={{ htmlInput: { maxLength: 100 } }} />
      <TextField label="Description" multiline value={draft.description} onChange={event => setDraft({ ...draft, description: event.target.value })} slotProps={{ htmlInput: { maxLength: isService ? 1000 : 500 } }} />
      <TextField label="Image URL" type={isService ? 'url' : 'text'} value={draft.imageUrl} onChange={event => setDraft({ ...draft, imageUrl: event.target.value })} slotProps={{ htmlInput: { maxLength: 500 } }} />
      <TextField label="Display order" type="number" value={draft.displayOrder} onChange={event => setDraft({ ...draft, displayOrder: Number(event.target.value) })} />
      <Stack direction="row" spacing={1}>
        <Button type="submit" variant="contained" disabled={busy}>Save</Button>
        {editing && <Button onClick={() => { setEditing(null); setDraft(emptyDraft); }}>Cancel</Button>}
      </Stack>
    </Stack>
    {isService && <TextField select label="Filter services by category" value={listCategoryId}
      onChange={event => { setListCategoryId(event.target.value); setPage(1); }}>
      <MenuItem value="">All categories</MenuItem>
      {listCategoryId && !categories?.items.some(x => x.id === listCategoryId) &&
        <MenuItem value={listCategoryId}>Selected category</MenuItem>}
      {categories?.items.map(category => <MenuItem key={category.id} value={category.id}>{category.name}</MenuItem>)}
    </TextField>}
    {!data && !error && <CircularProgress />}
    {data?.items.length === 0 && <Typography>No {type} found.</Typography>}
    {data?.items.map(item => <Stack key={item.id} direction="row" spacing={1} sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
      <Typography>{item.name} ({item.isActive ? 'active' : 'inactive'})</Typography>
      <Button onClick={() => edit(item)} disabled={busy}>Edit</Button>
      <Button onClick={() => toggle(item)} disabled={busy}>{item.isActive ? 'Deactivate' : 'Activate'}</Button>
    </Stack>)}
    {!!data && data.totalRecords > data.pageSize && <Pagination count={Math.ceil(data.totalRecords / data.pageSize)} page={page} onChange={(_, value) => setPage(value)} />}
  </Stack>;
}

export function AdminCategoriesPage() { return <AdminCataloguePage key="categories" type="categories" />; }
export function AdminServicesPage() { return <AdminCataloguePage key="services" type="services" />; }
