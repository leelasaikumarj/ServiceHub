import { apiClient } from '../../services/api';
import type { Page } from '../catalogue/catalogueApi';
import type { QuotationSettlementInfo } from '../../components/QuotationDisplay';

export interface CustomerQuotationActions {
  canAccept: boolean;
  canReject: boolean;
  canDecideLater: boolean;
  canMarkInspectionPaid: boolean;
  acceptBlockedReason: string | null;
  creditIfAcceptedNow: number;
}

export type CustomerQuotationAction = 'accept' | 'reject' | 'decide-later' | 'inspection-payment/mark-paid';

export interface CustomerQuotation {
  id: string;
  serviceRequestId: string;
  serviceName: string;
  requestDescription: string;
  requiresInspection: boolean;
  professionalName: string;
  professionalProfileId: string;
  professionalExperienceYears: number | null;
  originalAmount: number;
  description: string | null;
  status: string;
  submittedAt: string;
  expiresAt: string;
  inspectionIsPaid: boolean | null;
  inspectionFeeSnapshot: number | null;
  settlement: QuotationSettlementInfo;
  actions: CustomerQuotationActions;
}

export async function changeQuotation(id: string, action: CustomerQuotationAction): Promise<CustomerQuotation> {
  const { data } = await apiClient.post<CustomerQuotation>(`/api/v1/customer/quotations/${id}/${action}`);
  return data;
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
