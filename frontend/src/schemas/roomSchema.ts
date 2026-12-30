import { z } from 'zod';

const required = (label: string) => z.string({ message: `Nhập ${label}` }).trim().min(1, `Nhập ${label}`);
const gender = z.enum(['Male', 'Female'], { message: 'Chọn giới tính' });
const wholeNumber = (label: string, min: number, max: number) =>
  z.coerce.number({ invalid_type_error: `${label} phải là số` })
    .int(`${label} phải là số nguyên`).min(min, `${label} tối thiểu ${min}`).max(max, `${label} tối đa ${max}`);

export const buildingSchema = z.object({
  code: required('mã tòa').max(10, 'Mã tòa tối đa 10 ký tự'),
  name: required('tên tòa').max(100, 'Tên tòa tối đa 100 ký tự'),
  genderPolicy: z.enum(['Male', 'Female', 'Mixed'], { message: 'Chọn đối tượng' }),
  curfewTime: z.string().regex(/^\d{2}:\d{2}(:\d{2})?$/, 'Định dạng HH:mm, ví dụ 22:30'),
});
export const buildingUpdateSchema = buildingSchema.pick({ name: true, curfewTime: true });

export const roomSchema = z.object({
  buildingId: required('tòa nhà'),
  roomNumber: required('số phòng').max(20, 'Số phòng tối đa 20 ký tự'),
  genderType: gender,
  maxCapacity: wholeNumber('Sức chứa', 1, 20),
  monthlyRentFee: z.coerce.number({ invalid_type_error: 'Giá phòng phải là số' }).min(0, 'Giá phòng không được âm'),
});
export const roomUpdateSchema = roomSchema.pick({ maxCapacity: true, monthlyRentFee: true });

export const studentUpdateSchema = z.object({
  fullName: required('họ tên').max(100, 'Họ tên tối đa 100 ký tự'),
  faculty: required('khoa'),
  phone: z.string().regex(/^0\d{9}$/, 'Số điện thoại gồm 10 số, bắt đầu bằng 0'),
  citizenId: z.string().regex(/^\d{12}$/, 'CCCD gồm đúng 12 số'),
});
export const studentSchema = studentUpdateSchema.extend({
  studentCode: required('MSSV').max(20, 'MSSV tối đa 20 ký tự'),
  gender,
  password: z.string().min(8, 'Mật khẩu ít nhất 8 ký tự'),
});
