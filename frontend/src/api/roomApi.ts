import { api } from './axiosClient';
import type { Building, Paged, Room, Student } from '../types';
export const roomApi = {
  buildings: () => api.get<Building[]>('/buildings').then((r) => r.data),
  saveBuilding: (body: object, id?: string) => (id ? api.put(`/buildings/${id}`, body) : api.post('/buildings', body)),
  deleteBuilding: (id: string) => api.delete(`/buildings/${id}`),
  rooms: (params: object) => api.get<Paged<Room>>('/rooms/available', { params }).then((r) => r.data),
  saveRoom: (body: object, id?: string) => (id ? api.put(`/rooms/${id}`, body) : api.post('/rooms', body)),
  setMaintenance: (id: string, maintenance: boolean) => api.patch(`/rooms/${id}/status`, { maintenance }),
  deleteRoom: (id: string) => api.delete(`/rooms/${id}`),
  students: (params: object) => api.get<Paged<Student>>('/students', { params }).then((r) => r.data),
  saveStudent: (body: object, id?: string) => (id ? api.put(`/students/${id}`, body) : api.post('/students', body)),
  deleteStudent: (id: string) => api.delete(`/students/${id}`),
};
