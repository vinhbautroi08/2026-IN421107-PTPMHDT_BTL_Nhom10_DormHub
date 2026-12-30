import { api } from './axiosClient';
import type { Bill, Paged, Reading, Tariff } from '../types';
export const utilityApi = {
  tariffs: () => api.get<Tariff[]>('/tariffs').then((r) => r.data),
  saveTariff: (body: object) => api.put('/tariffs', body),
  readings: (page: number) => api.get<Paged<Reading>>('/utility-readings', { params: { page, pageSize: 10 } }).then((r) => r.data),
  record: (body: object) => api.post('/utility-readings', body),
  bills: (page: number, mine: boolean, status?: string) =>
    api.get<Paged<Bill>>(mine ? '/utility-bills/my' : '/utility-bills', { params: { page, pageSize: 10, status } }).then((r) => r.data),
  generate: (body: object) => api.post<number>('/utility-bills/generate', body).then((r) => r.data),
  pay: (id: string, body: object) => api.post(`/utility-bills/${id}/payments`, body),
  async receipt(id: string) {
    const { data } = await api.get<Blob>(`/utility-bills/${id}/receipt-pdf`, { responseType: 'blob' });
    const url = URL.createObjectURL(data);
    Object.assign(document.createElement('a'), { href: url, download: `bien-lai-${id.slice(0, 8)}.pdf` }).click();
    URL.revokeObjectURL(url);
  },
};
