import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { apiClient } from '../../services/api';
import { apiError } from '../auth/authUtils';
import { fetchPage } from './catalogueApi';
import type { Category, Page, Service } from './catalogueApi';
import {
  Alert,
  Button,
  Box,
  Card,
  CardContent,
  CardMedia,
  CircularProgress,
  Grid,
  Pagination,
  Stack,
  Typography
} from '@mui/material';

function CategoryImage({ imageUrl, name }: { imageUrl: string | null; name: string }) {
  const [failed, setFailed] = useState(false);
  if (!imageUrl || failed) {
    return <Box sx={{ height: 200, display: 'grid', placeItems: 'center', bgcolor: 'grey.100' }}>
      <Typography color="text.secondary">Image unavailable</Typography>
    </Box>;
  }
  const source = imageUrl.startsWith('/images/')
    ? new URL(imageUrl, new URL(apiClient.defaults.baseURL || '/', window.location.origin)).toString()
    : imageUrl;
  return <CardMedia component="img" height="200" image={source} alt={name} onError={() => setFailed(true)} />;
}

export function CategoriesPage() {
  const [page, setPage] = useState(1);
  const [data, setData] = useState<Page<Category> | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    fetchPage<Category>('/api/v1/service-categories', page).then(value => {
      if (active) { setData(value); setError(''); }
    }).catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, [page]);
  return <Stack spacing={2}>
    <Typography variant="h4">Service categories</Typography>
    {error && <Alert severity="error">{error}</Alert>}
    {!data && !error && <CircularProgress />}
    {data?.items.length === 0 && <Typography>No categories are available.</Typography>}
    <Grid container spacing={3}>
  {data?.items.map(category => (
    <Grid key={category.id} size={{ xs: 12, sm: 6, md: 4 }}>
      <Card
        component={Link}
        to={`/categories/${category.id}/services`}
        sx={{
          textDecoration: 'none',
          color: 'inherit',
          height: '100%',
          transition: '0.2s',
          '&:hover': {
            transform: 'translateY(-4px)',
            boxShadow: 4
          }
        }}
      >
        <CategoryImage key={category.imageUrl} imageUrl={category.imageUrl} name={category.name} />

        <CardContent>
          <Typography variant="h6" gutterBottom>
            {category.name}
          </Typography>

          {category.description && (
            <Typography variant="body2" color="text.secondary">
              {category.description}
            </Typography>
          )}
        </CardContent>
      </Card>
    </Grid>
  ))}
</Grid>
    {!!data && data.totalRecords > data.pageSize && <Pagination count={Math.ceil(data.totalRecords / data.pageSize)} page={page} onChange={(_, value) => setPage(value)} />}
  </Stack>;
}

export function ServicesPage() {
  const { categoryId } = useParams();
  const [page, setPage] = useState(1);
  const [data, setData] = useState<Page<Service> | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    fetchPage<Service>('/api/v1/services', page, categoryId).then(value => {
      if (active) { setData(value); setError(''); }
    }).catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, [page, categoryId]);
  return <Stack spacing={2}>
    <Typography variant="h4">Services</Typography>
    <Button component={Link} to="/categories">Categories</Button>
    {error && <Alert severity="error">{error}</Alert>}
    {!data && !error && <CircularProgress />}
    {data?.items.length === 0 && <Typography>No services are available.</Typography>}
    {data?.items.map(service => <Stack key={service.id} spacing={1}>
      <Button component={Link} to={`/services/${service.id}`}>{service.name}</Button>
      {service.description && <Typography>{service.description}</Typography>}
    </Stack>)}
    {!!data && data.totalRecords > data.pageSize && <Pagination count={Math.ceil(data.totalRecords / data.pageSize)} page={page} onChange={(_, value) => setPage(value)} />}
  </Stack>;
}

export function ServiceDetailsPage() {
  const { id } = useParams();
  const [service, setService] = useState<Service | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    apiClient.get<Service>(`/api/v1/services/${id}`).then(({ data }) => {
      if (active) { setService(data); setError(''); }
    }).catch(reason => { if (active) setError(apiError(reason)); });
    return () => { active = false; };
  }, [id]);
  return <Stack spacing={2}>
    {error && <Alert severity="error">{error}</Alert>}
    {!service && !error && <CircularProgress />}
    {service && <><Typography variant="h4">{service.name}</Typography>
      {service.description && <Typography>{service.description}</Typography>}
      <Button component={Link} to={`/categories/${service.categoryId}/services`}>Back to services</Button>
    </>}
  </Stack>;
}
