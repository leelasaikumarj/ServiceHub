import { Stack, Typography } from '@mui/material';
import { HealthStatus } from '../../components/HealthStatus';

export function HomePage() {
  return (
    <Stack spacing={3}>
      <Typography variant="h4">ServiceHub Foundation</Typography>
      <HealthStatus />
    </Stack>
  );
}
