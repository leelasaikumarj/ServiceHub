import { apiClient } from '../../services/api';
import type { Page } from '../catalogue/catalogueApi';

export interface CustomerQuotation {
  id: string;
  serviceRequestId: string;
  serviceName: string;
  requestDescription: string;
  professionalName: string;
  originalAmount: number;
  description: string | null;
  status: string;
  submittedAt: string;
  expiresAt: string;
}

export interface CustomerDashboard {
  totalRequests: number;
  openRequests: number;
  requestsWithQuotations: number;
  totalQuotations: number;
}

export async function listReceivedQuotations(pageNumber: number): Promise<Page<CustomerQuotation>> {
  const { data } = await apiClient.get<Page<CustomerQuotation>>('/api/v1/customer/quotations', {
    params: { pageNumber, pageSize: 20 },
  });
  return data;
}

export async function getReceivedQuotation(id: string): Promise<CustomerQuotation> {
  const { data } = await apiClient.get<CustomerQuotation>(`/api/v1/customer/quotations/${id}`);
  return data;
}

export async function getCustomerDashboard(): Promise<CustomerDashboard> {
  const { data } = await apiClient.get<CustomerDashboard>('/api/v1/customer/quotations/summary');
  return data;
}
