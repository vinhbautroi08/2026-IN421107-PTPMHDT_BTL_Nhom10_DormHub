import { useState } from 'react';
import { authApi } from '../../api/authApi';
import { DataTable, PageHead, Pager } from '../../components/common/DataPage';
import { useLoad } from '../../components/common/hooks';
import { dateTime } from '../../components/common/StatusTag';

export default function AuditLogPage() {
  const [page, setPage] = useState(1);
  const { data, loading } = useLoad(() => authApi.auditLogs(page), [page]);
  return (
    <>
      <PageHead title="Audit log" />
      <div className="sheet">
        <DataTable rows={data?.items ?? []} loading={loading} columns={[
          { title: 'Thời điểm', width: 180, render: (a) => dateTime(a.createdAt) },
          { title: 'Người thực hiện', width: 140, render: (a) => a.username },
          { title: 'Command', width: 240, render: (a) => a.action },
          { title: 'Dữ liệu', render: (a) => <code>{a.data}</code> },
        ]} />
        <Pager total={data?.total ?? 0} page={page} size={20} onChange={setPage} />
      </div>
    </>
  );
}
