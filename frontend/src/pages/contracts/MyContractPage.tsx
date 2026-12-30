import { contractApi } from '../../api/contractApi';
import { PageHead } from '../../components/common/DataPage';
import { useLoad } from '../../components/common/hooks';
import StatusTag, { day, money } from '../../components/common/StatusTag';

export default function MyContractPage() {
  const { data, loading } = useLoad(contractApi.mine, []);
  return (
    <>
      <PageHead title="Hợp đồng của tôi" />
      <div className="sheet">
        {data?.id ? <>
          <p><b>{data.contractCode}</b> <StatusTag value={data.status} /></p>
          <p>Phòng {data.roomName}, từ {day(data.startDate)} đến {day(data.endDate)}. Tiền cọc {money(data.depositAmount)}.</p>
        </> : <p>{loading ? 'Đang tải…' : 'Bạn chưa có hợp đồng hiệu lực. Liên hệ cán bộ ký túc xá để được xếp phòng.'}</p>}
      </div>
    </>
  );
}
