import { useState } from 'react';
import type { FormEvent } from 'react';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from './authState';
import { apiError } from './authUtils';
import type { Registration } from './types';

export function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState<Registration>({
    fullName: '', email: '', phoneNumber: '', password: '', confirmPassword: '', accountType: 'Customer',
  });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (form.password !== form.confirmPassword) {
      setError('Passwords do not match.');
      return;
    }
    setError('');
    setLoading(true);
    try {
      await register(form);
      navigate('/login', { replace: true });
    } catch (failure) {
      setError(apiError(failure));
    } finally {
      setLoading(false);
    }
  }

  return (
    <Stack component="form" onSubmit={submit} spacing={2} sx={{ maxWidth: 480 }}>
      <Typography variant="h4">Register</Typography>
      {error && <Alert severity="error">{error}</Alert>}
      <TextField label="Full name" required slotProps={{ htmlInput: { maxLength: 200 } }} value={form.fullName} onChange={(event) => setForm({ ...form, fullName: event.target.value })} />
      <TextField label="Email" type="email" required autoComplete="email" value={form.email} onChange={(event) => setForm({ ...form, email: event.target.value })} />
      <TextField label="Phone number" type="tel" required value={form.phoneNumber} onChange={(event) => setForm({ ...form, phoneNumber: event.target.value })} />
      <TextField label="Password" type="password" required autoComplete="new-password" value={form.password} onChange={(event) => setForm({ ...form, password: event.target.value })} />
      <TextField label="Confirm password" type="password" required autoComplete="new-password" value={form.confirmPassword} onChange={(event) => setForm({ ...form, confirmPassword: event.target.value })} />
      <TextField select label="Account type" value={form.accountType} onChange={(event) => setForm({ ...form, accountType: event.target.value as Registration['accountType'] })}>
        <MenuItem value="Customer">Customer</MenuItem>
        <MenuItem value="Professional">Professional</MenuItem>
      </TextField>
      <Button type="submit" variant="contained" disabled={loading}>{loading ? 'Registering...' : 'Register'}</Button>
      <Button component={Link} to="/login">Already have an account?</Button>
    </Stack>
  );
}
