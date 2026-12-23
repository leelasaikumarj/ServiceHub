import axios from 'axios';
import type { Account } from './types';

export function dashboardFor(user: Account): string {
  if (user.roles.includes('Admin')) return '/admin';
  if (user.roles.includes('Professional')) return '/professional';
  return '/customer';
}

export function apiError(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const data: unknown = error.response?.data;
    if (typeof data === 'object' && data !== null) {
      if ('message' in data && typeof data.message === 'string') return data.message;
      if ('title' in data && typeof data.title === 'string') return data.title;
      if ('errors' in data) {
        if (Array.isArray(data.errors)) return data.errors.join(' ');
        if (typeof data.errors === 'object' && data.errors !== null) {
          return Object.values(data.errors).flat().join(' ');
        }
      }
    }
  }
  return 'The request could not be completed. Please try again.';
}
