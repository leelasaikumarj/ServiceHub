import { apiClient } from '../../services/api';
import type { Page } from '../catalogue/catalogueApi';

export interface ProfessionalRequestInfo {
  id: string;
  serviceId: string;
  serviceName: string;
  categoryId: string;
  categoryName: string;
  description: string;
  requestType: 'KnownProblem' | 'NeedsInspection';
  requiresInspection: boolean;
  city: string | null;
  locality: string | null;
  state: string | null;
  postalCode: string | null;
  latitude: number;
  longitude: number;
  status: 'Open';
  createdAt: string;
  expiresAt: string;
  hasSubmittedQuotation: boolean;
  submittedQuotation: {
    id: string;
    status: 'Submitted' | 'Expired' | 'Cancelled' | 'Rejected';
    originalAmount: number;
    submittedAt: string;
    expiresAt: string;
  } | null;
}

export interface QuotationInfo {
  id: string;
  serviceRequestId: string;
  serviceName: string;
  requestDescription: string;
  city: string | null;
  locality: string | null;
  state: string | null;
  postalCode: string | null;
  latitude: number;
  longitude: number;
  requestCreatedAt: string;
  requestExpiresAt: string;
  categoryId: string;
  categoryName: string;
  professionalProfileId: string;
  originalAmount: number;
  description: string | null;
  status: 'Submitted' | 'Expired' | 'Cancelled' | 'Rejected';
  submittedAt: string;
  expiresAt: string;
  createdAt: string;
  updatedAt: string;
}

export interface ProfessionalQuotationSummary {
  availableRequests: number;
  quotedRequests: number;
  activeQuotations: number;
  expiredQuotations: number;
}

export function locationLabel(location: Pick<ProfessionalRequestInfo, 'locality' | 'city' | 'state' | 'postalCode'>) {
  return [location.locality, location.city, location.state, location.postalCode].filter(Boolean).join(', ') || 'Not provided';
}

export async function getProfessionalSummary(): Promise<ProfessionalQuotationSummary> {
  const { data } = await apiClient.get<ProfessionalQuotationSummary>(
    '/api/v1/professional/quotations/summary');
  return data;
}

export async function listProfessionalRequests(
  pageNumber: number,
  pageSize = 10,
  params: Record<string, string | number | boolean | undefined> = {},
): Promise<Page<ProfessionalRequestInfo>> {
  const { data } = await apiClient.get<Page<ProfessionalRequestInfo>>(
    '/api/v1/professional/requests',
    { params: { pageNumber, pageSize, ...params } },
  );
  return data;
}

export async function getProfessionalRequest(id: string): Promise<ProfessionalRequestInfo> {
  const { data } = await apiClient.get<ProfessionalRequestInfo>(
    `/api/v1/professional/requests/${id}`);
  return data;
}

export async function submitQuotation(
  serviceRequestId: string,
  amount: number,
  description?: string,
): Promise<QuotationInfo> {
  const { data } = await apiClient.post<QuotationInfo>(
    '/api/v1/professional/quotations',
    { serviceRequestId, amount, description: description?.trim() || null });
  return data;
}

export async function listMyQuotations(
  pageNumber: number,
  pageSize = 10,
): Promise<Page<QuotationInfo>> {
  const { data } = await apiClient.get<Page<QuotationInfo>>(
    '/api/v1/professional/quotations',
    { params: { pageNumber, pageSize } });
  return data;
}

export async function getMyQuotation(id: string): Promise<QuotationInfo> {
  const { data } = await apiClient.get<QuotationInfo>(
    `/api/v1/professional/quotations/${id}`);
  return data;
}
