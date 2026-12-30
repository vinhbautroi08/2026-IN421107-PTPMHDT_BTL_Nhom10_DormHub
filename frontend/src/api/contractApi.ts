import { api } from './axiosClient';
import type { Contract, Paged } from '../types';
export const contractApi = {
  list: (params: object) => api.get<Paged<Contract>>('/contracts', { params }).then((r) => r.data),
  mine: () => api.get<Contract>('/contracts/my').then((r) => r.data),
  create: (body: object) => api.post('/contracts', body),
  transfer: (id: string, body: object) => api.post(`/contracts/${id}/transfer`, body),
  renew: (id: string, body: object) => api.patch(`/contracts/${id}/renew`, body),
  terminate: (id: string, body: object) => api.patch(`/contracts/${id}/terminate`, body),
};
