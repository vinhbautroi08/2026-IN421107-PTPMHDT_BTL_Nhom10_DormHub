import { Tag } from 'rsuite';
const map: Record<string, [string, 'green' | 'red' | 'orange' | 'blue']> = {
  Available: ['Còn chỗ', 'green'], Full: ['Đầy', 'orange'], Maintenance: ['Bảo trì', 'red'],
  Active: ['Hiệu lực', 'green'], Expired: ['Hết hạn', 'orange'], Terminated: ['Đã thanh lý', 'red'],
  Unpaid: ['Chưa thu', 'blue'], Paid: ['Đã thu', 'green'], Overdue: ['Quá hạn', 'red'],
};
export default function StatusTag({ value }: { value: string }) {
  const [text, color] = map[value] ?? [value, 'blue'];
  return <Tag color={color}>{text}</Tag>;
}
export const money = (n: number) => `${n.toLocaleString('vi-VN')} đ`;
export const day = (s: string) => new Date(s).toLocaleDateString('vi-VN');
export const dateTime = (s: string) => new Date(s).toLocaleString('vi-VN');
export const genderText: Record<string, string> = { Male: 'Nam', Female: 'Nữ', Mixed: 'Nam và nữ' };
export const genderOptions = ['Male', 'Female'].map((value) => ({ value, label: genderText[value] }));
