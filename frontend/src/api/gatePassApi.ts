import { api } from './axiosClient';
import type { Dashboard, GateLog, MyQr, Paged, ScanResult } from '../types';
export const gatePassApi = {
  myQr: () => api.get<MyQr>('/gate-passes/my-qr').then((r) => r.data),
  regenerate: () => api.post('/gate-passes/regenerate'),
  scan: (body: object) => api.post<ScanResult>('/gate-passes/scan', body).then((r) => r.data),
  logs: (page: number) => api.get<Paged<GateLog>>('/gate-passes/logs', { params: { page, pageSize: 10 } }).then((r) => r.data),
  dashboard: () => api.get<Dashboard>('/dashboard/summary').then((r) => r.data),
};
