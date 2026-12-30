import { z } from 'zod';

const date = z.string({ message: 'Chọn ngày' }).regex(/^\d{4}-\d{2}-\d{2}$/, 'Chọn ngày');
const id = z.string({ message: 'Vui lòng chọn' }).min(1, 'Vui lòng chọn');
/** Today as yyyy-MM-dd in the browser's time zone, the same format the date pickers produce. */
const todayIso = () => new Date(Date.now() - new Date().getTimezoneOffset() * 60_000).toISOString().slice(0, 10);

export const contractSchema = z.object({
  studentId: id,
  roomId: id,
  startDate: date,
  endDate: date,
  depositAmount: z.coerce.number({ invalid_type_error: 'Tiền cọc phải là số' }).min(0, 'Tiền cọc không được âm'),
})
  .refine((v) => v.endDate > v.startDate, { path: ['endDate'], message: 'Ngày kết thúc phải sau ngày bắt đầu' })
  .refine((v) => v.endDate > todayIso(), { path: ['endDate'], message: 'Ngày kết thúc phải sau hôm nay' });

export const transferSchema = z.object({ targetRoomId: id });
export const renewSchema = z.object({ newEndDate: date.refine((d) => d > todayIso(), 'Ngày kết thúc mới phải sau hôm nay') });
export const terminateSchema = z.object({
  reason: z.string({ message: 'Nhập lý do' }).trim().min(1, 'Nhập lý do').max(500, 'Lý do tối đa 500 ký tự'),
  force: z.enum(['no', 'yes']).transform((v) => v === 'yes'),
});
