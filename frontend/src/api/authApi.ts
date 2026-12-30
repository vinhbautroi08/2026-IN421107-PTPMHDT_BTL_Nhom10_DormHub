import { api } from './axiosClient';
import type { AuditLog, AuthResult, Paged, User } from '../types';
export const authApi = {
  login: (body: object) => api.post<AuthResult>('/auth/login', body).then((r) => r.data),
  logout: (refreshToken: string) => api.post('/auth/logout', { refreshToken }),
  users: (page: number) => api.get<Paged<User>>('/users', { params: { page, pageSize: 10 } }).then((r) => r.data),
  createUser: (body: object) => api.post('/users', body),
  toggleLock: (id: string) => api.patch(`/users/${id}/toggle-lock`),
  auditLogs: (page: number) => api.get<Paged<AuditLog>>('/audit-logs', { params: { page, pageSize: 20 } }).then((r) => r.data),
};
