import { z } from 'zod';
const required = (label: string) => z.string({ message: `Nhập ${label}` }).trim().min(1, `Nhập ${label}`);
const gender = z.enum(['Male', 'Female'], { message: 'Chọn giới tính' });
export const buildingSchema = z.object({
  code: required('mã tòa').max(10), name: required('tên tòa'), genderPolicy: z.enum(['Male', 'Female', 'Mixed'], { message: 'Chọn đối tượng' }),
  curfewTime: z.string().regex(/^\d{2}:\d{2}(:\d{2})?$/, 'Định dạng HH:mm'),
});
export const buildingUpdateSchema = buildingSchema.pick({ name: true, curfewTime: true });
export const roomSchema = z.object({
  buildingId: required('tòa nhà'), roomNumber: required('số phòng'), genderType: gender,
  maxCapacity: z.coerce.number().int().min(1).max(20), monthlyRentFee: z.coerce.number().min(0),
});
export const roomUpdateSchema = roomSchema.pick({ maxCapacity: true, monthlyRentFee: true });
export const studentUpdateSchema = z.object({
  fullName: required('họ tên'), faculty: required('khoa'),
  phone: z.string().regex(/^0\d{9}$/, 'Số điện thoại gồm 10 số, bắt đầu bằng 0'),
  citizenId: z.string().regex(/^\d{12}$/, 'CCCD gồm 12 số'),
});
export const studentSchema = studentUpdateSchema.extend({
  studentCode: required('MSSV'), gender, password: z.string().min(8, 'Ít nhất 8 ký tự'),
});
