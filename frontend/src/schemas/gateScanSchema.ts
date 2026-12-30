import { z } from 'zod';
export const gateScanSchema = z.object({ token: z.string().trim().regex(/^[\w-]+\.[\w-]+$/, 'Mã QR không đúng định dạng') });
