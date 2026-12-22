import { useState } from 'react';
import type { FormEvent } from 'react';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { useAuth } from './authState';
import { apiError } from './authUtils';

export function ProfilePage() {
  const { user, updateProfile, createProfessional } = useAuth();
  const [fullName, setFullName] = useState(user?.fullName ?? '');
  const [phoneNumber, setPhoneNumber] = useState(user?.phoneNumber ?? '');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  async function save(event: FormEvent) {
    event.preventDefault();
    if (!user) return;
    setError('');
    setMessage('');
    setLoading(true);
    try {
      await updateProfile(user.customerProfile ? 'customer' : 'professional', fullName, phoneNumber);
      setMessage('Profile updated.');
    } catch (failure) {
      setError(apiError(failure));
    } finally {
      setLoading(false);
    }
  }

  async function addProfessional() {
    setError('');
    setMessage('');
    setLoading(true);
    try {
      await createProfessional();
      setMessage('Professional profile created. Verification is not yet available.');
    } catch (failure) {
      setError(apiError(failure));
    } finally {
      setLoading(false);
    }
  }

  return (
    <Stack component="form" onSubmit={save} spacing={2} sx={{ maxWidth: 480 }}>
      <Typography variant="h4">Profile</Typography>
      {error && <Alert severity="error">{error}</Alert>}
      {message && <Alert severity="success">{message}</Alert>}
      <TextField label="Email" value={user?.email ?? ''} disabled />
      <TextField label="Full name" required value={fullName} onChange={(event) => setFullName(event.target.value)} />
      <TextField label="Phone number" required value={phoneNumber} onChange={(event) => setPhoneNumber(event.target.value)} />
      <Typography>Roles: {user?.roles.join(', ')}</Typography>
      {user?.professionalProfile && <Typography>Professional verification: {user.professionalProfile.isVerified ? 'Verified' : 'Not verified'}</Typography>}
      {(user?.customerProfile || user?.professionalProfile) && <Button type="submit" variant="contained" disabled={loading}>Save</Button>}
      {user?.customerProfile && !user.professionalProfile && <Button type="button" onClick={addProfessional} disabled={loading}>Create professional profile</Button>}
    </Stack>
  );
}
