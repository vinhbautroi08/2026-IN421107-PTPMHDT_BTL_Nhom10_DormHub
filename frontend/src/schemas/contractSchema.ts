import { z } from 'zod';
const date = z.string({ message: 'Chọn ngày' }).regex(/^\d{4}-\d{2}-\d{2}$/, 'Chọn ngày');
const id = z.string({ message: 'Vui lòng chọn' }).min(1, 'Vui lòng chọn');
export const contractSchema = z.object({
  studentId: id, roomId: id, startDate: date, endDate: date, depositAmount: z.coerce.number().min(0),
}).refine((v) => v.endDate > v.startDate, { path: ['endDate'], message: 'Ngày kết thúc phải sau ngày bắt đầu' });
export const transferSchema = z.object({ targetRoomId: id });
export const renewSchema = z.object({ newEndDate: date });
export const terminateSchema = z.object({ reason: z.string().trim().min(1, 'Nhập lý do'), force: z.enum(['no', 'yes']).transform((v) => v === 'yes') });
