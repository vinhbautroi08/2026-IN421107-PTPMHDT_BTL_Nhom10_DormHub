import { useState } from 'react';
import { Tag } from 'rsuite';
import { gatePassApi } from '../../api/gatePassApi';
import { DataTable, PageHead, Pager } from '../../components/common/DataPage';
import { useLoad } from '../../components/common/hooks';
import { dateTime } from '../../components/common/StatusTag';

export default function GateLogPage() {
  const [page, setPage] = useState(1);
  const { data, loading } = useLoad(() => gatePassApi.logs(page), [page]);
  return (
    <>
      <PageHead title="Nhật ký cổng" />
      <div className="sheet">
        <DataTable rows={data?.items ?? []} loading={loading} columns={[
          { title: 'Thời điểm', render: (l) => dateTime(l.scannedAt) },
          { title: 'Sinh viên', render: (l) => `${l.studentCode} ${l.studentName}` },
          { title: 'Hướng', render: (l) => (l.direction === 'In' ? 'Vào' : 'Ra') },
          { title: 'Giới nghiêm', render: (l) => l.isLateCurfew && <Tag color="orange">Về trễ</Tag> },
        ]} />
        <Pager total={data?.total ?? 0} page={page} onChange={setPage} />
      </div>
    </>
  );
}
