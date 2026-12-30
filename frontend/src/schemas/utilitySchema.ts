import { z } from 'zod';
const month = z.string().regex(/^\d{4}-(0[1-9]|1[0-2])$/, 'Định dạng yyyy-MM');
const index = z.coerce.number().int().min(0, 'Không âm');
const optionalIndex = z.preprocess((v) => (v === '' || v == null ? null : Number(v)), z.number().int().min(0).nullable());
export const readingSchema = z.object({
  roomId: z.string({ message: 'Chọn phòng' }).min(1, 'Chọn phòng'), billingMonth: month,
  electricOld: optionalIndex, electricNew: index, waterOld: optionalIndex, waterNew: index,
})
  .refine((v) => v.electricOld == null || v.electricNew >= v.electricOld, { path: ['electricNew'], message: 'Phải ≥ chỉ số cũ' })
  .refine((v) => v.waterOld == null || v.waterNew >= v.waterOld, { path: ['waterNew'], message: 'Phải ≥ chỉ số cũ' });
export const generateSchema = z.object({ billingMonth: month, dueDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Chọn hạn nộp') });
export const paymentSchema = z.object({
  studentId: z.string().nullish(), amount: z.coerce.number().positive('Số tiền phải lớn hơn 0'),
  method: z.enum(['Cash', 'BankTransfer'], { message: 'Chọn hình thức' }),
});
// Tiers typed as "50:1900, 100:2000, :2900" (upper bound:price, last bound empty).
export const tariffSchema = z.object({
  type: z.enum(['Electric', 'Water'], { message: 'Chọn loại' }),
  effectiveFrom: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Chọn ngày'),
  tiers: z.string().regex(/^(\s*\d+\s*:\s*\d+\s*,)*\s*:\s*\d+\s*$/, 'Ví dụ: 50:1900, 100:2000, :2900')
    .transform((s) => s.split(',').map((t) => { const [u, p] = t.split(':').map((x) => x.trim()); return { upTo: u ? Number(u) : null, unitPrice: Number(p) }; })),
});
