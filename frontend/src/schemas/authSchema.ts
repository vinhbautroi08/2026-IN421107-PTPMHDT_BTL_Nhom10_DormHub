import { z } from 'zod';
export const loginSchema = z.object({ username: z.string().min(1, 'Nhập tên đăng nhập'), password: z.string().min(1, 'Nhập mật khẩu') });
export const userSchema = z.object({
  username: z.string().min(3, 'Ít nhất 3 ký tự'), fullName: z.string().min(1, 'Nhập họ tên'),
  password: z.string().min(8, 'Ít nhất 8 ký tự'), role: z.enum(['Admin', 'Manager', 'Guard'], { message: 'Chọn vai trò' }),
});
