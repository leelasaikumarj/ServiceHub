import { apiClient } from '../../services/api';

export interface Page<T> { items: T[]; pageNumber: number; pageSize: number; totalRecords: number }
export interface Category { id: string; name: string; description: string | null; imageUrl: string | null; isActive: boolean; displayOrder: number }
export interface Service { id: string; categoryId: string; name: string; description: string | null; imageUrl: string | null; isActive: boolean; displayOrder: number }
export interface OfferedService { id: string; serviceId: string; categoryId: string; serviceName: string; categoryName: string; experienceYears: number; description: string | null; isActive: boolean; catalogueAvailable: boolean; inspectionFee: number | null }

export async function fetchPage<T>(path: string, pageNumber: number, categoryId?: string): Promise<Page<T>> {
  const { data } = await apiClient.get<Page<T>>(path, { params: { pageNumber, pageSize: 10, categoryId: categoryId || undefined } });
  return data;
}

