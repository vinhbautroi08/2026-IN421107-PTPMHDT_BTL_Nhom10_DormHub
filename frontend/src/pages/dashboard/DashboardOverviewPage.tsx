import { Progress } from 'rsuite';
import { gatePassApi } from '../../api/gatePassApi';
import { DataTable, PageHead } from '../../components/common/DataPage';
import { useLoad } from '../../components/common/hooks';
import { money } from '../../components/common/StatusTag';

export default function DashboardOverviewPage() {
  const { data, loading } = useLoad(gatePassApi.dashboard, []);
  return (
    <>
      <PageHead title="Tổng quan" />
      <div className="sheet">
        <h5>Tỷ lệ lấp đầy</h5>
        {data?.occupancy.map((o) => (
          <div className="kpi" key={o.building}>{o.building}: {o.occupied}/{o.capacity} chỗ
            <Progress.Line percent={o.capacity ? Math.round((o.occupied * 100) / o.capacity) : 0} strokeColor="#0f5c63" />
          </div>
        ))}
      </div>
      <div className="sheet">
        <h5>Điện nước theo tháng</h5>
        {data?.money.length === 0 && <p>Chưa có hóa đơn. Ghi chỉ số rồi sinh hóa đơn để thấy số liệu.</p>}
        {data?.money.map((m) => (
          <div className="kpi" key={m.month}>{m.month}: đã thu {money(m.collected)}, còn nợ {money(m.outstanding)}
            <Progress.Line percent={Math.round((m.collected * 100) / (m.collected + m.outstanding || 1))} strokeColor="#f2b233" />
          </div>
        ))}
      </div>
      <div className="sheet">
        <h5>Vi phạm giới nghiêm nhiều nhất</h5>
        <DataTable rows={data?.topLate ?? []} loading={loading} columns={[
          { title: 'MSSV', render: (s) => s.studentCode }, { title: 'Họ tên', render: (s) => s.studentName }, { title: 'Số lần', render: (s) => s.count },
        ]} />
      </div>
    </>
  );
}
