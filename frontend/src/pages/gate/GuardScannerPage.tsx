import { FormEvent, useEffect, useRef, useState } from 'react';
import { Button, Input, Message, Notification, Radio, RadioGroup, useToaster } from 'rsuite';
import { PageHead } from '../../components/common/DataPage';
import { useAction } from '../../components/common/hooks';
import { dateTime } from '../../components/common/StatusTag';
import { gateScanSchema } from '../../schemas/gateScanSchema';
import { useGateStore } from '../../stores/useGateStore';

/** Accepts typed input, a USB scanner (types then Enter) or the camera where BarcodeDetector exists. */
export default function GuardScannerPage() {
  const { direction, setDirection, scan, last } = useGateStore();
  const [token, setToken] = useState('');
  const [error, setError] = useState('');
  const [camera, setCamera] = useState(false);
  const video = useRef<HTMLVideoElement>(null);
  const toaster = useToaster();
  const run = useAction();
  const hasDetector = 'BarcodeDetector' in window;

  const submit = async (value: string) => {
    const parsed = gateScanSchema.safeParse({ token: value });
    if (!parsed.success) return setError(parsed.error.issues[0].message);
    setError('');
    setToken('');
    await run(async () => {
      const result = await scan(parsed.data.token);
      if (result.isLateCurfew)
        toaster.push(<Notification type="warning" header="Về trễ giờ giới nghiêm" closable>{result.studentName}, phòng {result.roomName}</Notification>, { duration: 10000 });
    });
  };

  useEffect(() => {
    if (!camera) return;
    let stream: MediaStream | undefined;
    let timer = 0;
    let stopped = false;
    let handled = false; // detections can overlap: submit one code only once
    void run(async () => {
      const media = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
      if (stopped) return media.getTracks().forEach((t) => t.stop());
      stream = media;
      video.current!.srcObject = media;
      await video.current!.play();
      const detector = new (window as any).BarcodeDetector({ formats: ['qr_code'] });
      timer = window.setInterval(async () => {
        const [code] = await detector.detect(video.current).catch(() => []);
        if (!code || handled || stopped) return;
        handled = true;
        setCamera(false);
        void submit(code.rawValue);
      }, 400);
    });
    return () => { stopped = true; clearInterval(timer); stream?.getTracks().forEach((t) => t.stop()); };
  }, [camera]);

  return (
    <>
      <PageHead title="Quét cổng" />
      <form className="sheet" style={{ maxWidth: 520 }} onSubmit={(e: FormEvent) => { e.preventDefault(); void submit(token); }}>
        <RadioGroup inline value={direction} onChange={(v) => setDirection(v as 'In' | 'Out')}>
          <Radio value="In">Vào cổng</Radio><Radio value="Out">Ra cổng</Radio>
        </RadioGroup>
        <div className="field"><Input autoFocus placeholder="Quét hoặc dán mã QR" value={token} onChange={setToken} /></div>
        {error && <div className="error field" role="alert">{error}</div>}
        <div className="toolbar">
          <Button type="submit" appearance="primary">Xác thực</Button>
          {hasDetector && <Button onClick={() => setCamera(!camera)}>{camera ? 'Tắt camera' : 'Dùng camera'}</Button>}
        </div>
        {camera && <video ref={video} muted playsInline style={{ width: '100%', marginTop: 12 }} />}
      </form>
      {last && <Message style={{ maxWidth: 520 }} showIcon type={last.isLateCurfew ? 'warning' : 'success'}
        header={`${last.direction === 'In' ? 'Cho vào' : 'Cho ra'}: ${last.studentName}`}>
        {last.studentCode}, phòng {last.roomName}, {dateTime(last.scannedAt)}{last.isLateCurfew && ' (trễ giờ giới nghiêm)'}
      </Message>}
    </>
  );
}
