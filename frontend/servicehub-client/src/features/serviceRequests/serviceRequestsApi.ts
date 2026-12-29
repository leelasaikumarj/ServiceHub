import { apiClient } from '../../services/api';
import type { Page } from '../catalogue/catalogueApi';

export type RequestStatus = 'Open' | 'Closed' | 'Cancelled';
export type RequestType = 'KnownProblem' | 'NeedsInspection';

export interface ServiceRequest {
  id: string;
  serviceId: string;
  serviceName: string;
  categoryId: string;
  categoryName: string;
  description: string;
  requestType: RequestType;
  requiresInspection: boolean;
  addressLine: string;
  city: string | null;
  locality: string | null;
  state: string | null;
  postalCode: string | null;
  landmark: string | null;
  latitude: number;
  longitude: number;
  status: RequestStatus;
  createdAt: string;
  updatedAt: string;
  expiresAt: string;
  closedAt: string | null;
  cancelledAt: string | null;
}

export interface CreateServiceRequest {
  serviceId: string;
  description: string;
  requestType: RequestType;
  requiresInspection: boolean;
  addressLine: string;
  city: string;
  locality: string | null;
  state: string | null;
  postalCode: string | null;
  landmark: string | null;
  latitude: number;
  longitude: number;
}

export async function listServiceRequests(
  pageNumber: number,
  status?: RequestStatus,
  pageSize = 10,
): Promise<Page<ServiceRequest>> {
  const { data } = await apiClient.get<Page<ServiceRequest>>('/api/v1/customer/service-requests', {
    params: { pageNumber, pageSize, status },
  });
  return data;
}

export async function getServiceRequest(id: string): Promise<ServiceRequest> {
  const { data } = await apiClient.get<ServiceRequest>(`/api/v1/customer/service-requests/${id}`);
  return data;
}

export async function createServiceRequest(request: CreateServiceRequest): Promise<ServiceRequest> {
  const { data } = await apiClient.post<ServiceRequest>('/api/v1/customer/service-requests', request);
  return data;
}

export async function cancelServiceRequest(id: string): Promise<ServiceRequest> {
  const { data } = await apiClient.patch<ServiceRequest>(`/api/v1/customer/service-requests/${id}/cancel`);
  return data;
}
