import { useState } from 'react';
import { Button } from 'rsuite';
import type { MyQr } from '../../types';
import { day } from './StatusTag';

export default function QrCard({ qr }: { qr: MyQr }) {
  const [copied, setCopied] = useState(false);
  const daysLeft = Math.max(0, Math.ceil((new Date(qr.expiresAt).getTime() - Date.now()) / 86_400_000));
  return (
    <section className="pass">
      <header><h4>{qr.studentName}</h4>{qr.studentCode}, phòng {qr.roomName}</header>
      <img src={`data:image/png;base64,${qr.pngBase64}`} alt="Mã QR ra vào cổng" />
      <Button size="xs" onClick={() => navigator.clipboard?.writeText(qr.token).then(() => setCopied(true))}>{copied ? 'Đã sao chép' : 'Sao chép mã (để demo quét)'}</Button>
      <footer><b>{daysLeft} ngày</b>còn lại, hết hạn {day(qr.expiresAt)}</footer>
    </section>
  );
}
