import { Alert, Stack, Typography } from '@mui/material';

export function NotFoundPage() {
  return (
    <Stack spacing={2}>
      <Typography variant="h4">Page not found</Typography>
      <Alert severity="warning">The requested route does not exist.</Alert>
    </Stack>
  );
}
