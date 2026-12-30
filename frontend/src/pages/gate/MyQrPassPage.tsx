import { Button } from 'rsuite';
import { gatePassApi } from '../../api/gatePassApi';
import { PageHead } from '../../components/common/DataPage';
import QrCard from '../../components/common/QrCard';
import { useAction, useLoad } from '../../components/common/hooks';

export default function MyQrPassPage() {
  const run = useAction();
  const { data, loading, reload } = useLoad(gatePassApi.myQr, []);
  return (
    <>
      <PageHead title="Thẻ QR ra vào cổng" />
      {data ? <>
        <QrCard qr={data} />
        <p><Button onClick={async () => { if (confirm('Mã cũ sẽ không dùng được nữa. Cấp mã mới?') && await run(gatePassApi.regenerate, 'Đã cấp mã mới')) reload(); }}>Cấp mã mới</Button></p>
      </> : <p>{loading ? 'Đang tải…' : 'Chưa có thẻ hợp lệ. Thẻ được cấp khi bạn có hợp đồng hiệu lực.'}</p>}
    </>
  );
}
