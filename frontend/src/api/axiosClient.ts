import axios, { AxiosError, InternalAxiosRequestConfig } from 'axios';
import { useAuthStore } from '../stores/useAuthStore';
import type { AuthResult } from '../types';

export const api = axios.create({ baseURL: '/api/v1' });
let refreshing: Promise<string> | null = null; // single flight: rotation forbids parallel refreshes

api.interceptors.request.use((config) => {
  const token = useAuthStore.getState().accessToken;
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(undefined, async (error: AxiosError) => {
  const config = error.config as (InternalAxiosRequestConfig & { retried?: boolean }) | undefined;
  const { refreshToken, setSession, clear } = useAuthStore.getState();
  if (error.response?.status !== 401 || !config || config.retried || !refreshToken || config.url?.startsWith('/auth/'))
    throw error;
  config.retried = true;
  refreshing ??= axios
    .post<AuthResult>('/api/v1/auth/refresh', { refreshToken })
    .then(({ data }) => { setSession(data); return data.accessToken; })
    .catch((e) => { clear(); throw e; })
    .finally(() => { refreshing = null; });
  await refreshing;
  return api(config);
});

const messages: Record<string, string> = {
  INVALID_CREDENTIALS: 'Sai tên đăng nhập hoặc mật khẩu.', ACCOUNT_LOCKED: 'Tài khoản đã bị khóa.',
  ROOM_CAPACITY_EXCEEDED: 'Phòng đã đầy hoặc đang bảo trì.', STUDENT_ALREADY_HAS_ACTIVE_CONTRACT: 'Sinh viên đang có hợp đồng hiệu lực.',
  QR_EXPIRED_OR_REVOKED: 'Mã QR đã hết hạn hoặc bị thu hồi.', QR_INVALID_SIGNATURE: 'Mã QR không hợp lệ (sai chữ ký).',
  ROOM_GENDER_MISMATCH: 'Giới tính không phù hợp với phòng.', INVALID_METER_READING: 'Chỉ số mới không được nhỏ hơn chỉ số cũ.',
  DUPLICATE_BILL_PERIOD: 'Kỳ này (hoặc kỳ sau) đã được ghi chỉ số.', UNPAID_BILLS_EXIST: 'Sinh viên còn hóa đơn chưa thanh toán.',
  QR_PASSBACK_VIOLATION: 'Mã vừa được quét cùng hướng, hãy đợi 60 giây.', TARIFF_NOT_CONFIGURED: 'Chưa cấu hình biểu giá.',
  CONCURRENCY_CONFLICT: 'Dữ liệu vừa bị người khác thay đổi, hãy tải lại.',
};

export function errorText(e: unknown): string {
  const data = (e as AxiosError<{ errorCode?: string; detail?: string; errors?: Record<string, string[]> }>).response?.data;
  if (data?.errors) return Object.values(data.errors).flat().join(' ');
  return (data?.errorCode && messages[data.errorCode]) || data?.detail || 'Không thực hiện được. Kiểm tra kết nối tới máy chủ.';
}
