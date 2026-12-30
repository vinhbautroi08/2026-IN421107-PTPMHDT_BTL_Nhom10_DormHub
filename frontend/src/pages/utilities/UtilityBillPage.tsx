import { useState } from 'react';
import { Button, SelectPicker } from 'rsuite';
import { utilityApi } from '../../api/utilityApi';
import { DataTable, PageHead, Pager } from '../../components/common/DataPage';
import FormDialog from '../../components/common/FormDialog';
import { useAction, useLoad } from '../../components/common/hooks';
import StatusTag, { day, money } from '../../components/common/StatusTag';
import { generateSchema } from '../../schemas/utilitySchema';
import { useAuthStore } from '../../stores/useAuthStore';
import { useUtilityStore } from '../../stores/useUtilityStore';
import type { Bill } from '../../types';
import PaymentModal from './PaymentModal';

export default function UtilityBillPage() {
  const mine = useAuthStore((s) => s.user?.role === 'Student');
  const { billStatus, setBillStatus } = useUtilityStore();
  const [page, setPage] = useState(1);
  const [paying, setPaying] = useState<Bill | null>(null);
  const [generating, setGenerating] = useState(false);
  const run = useAction();
  const { data, loading, reload } = useLoad(() => utilityApi.bills(page, mine, billStatus ?? undefined), [page, billStatus, mine]);
  return (
    <>
      <PageHead title="Hóa đơn điện nước">
        {!mine && <>
          <SelectPicker placeholder="Mọi trạng thái" searchable={false} value={billStatus} onChange={(v) => { setBillStatus(v); setPage(1); }}
            data={[{ value: 'Unpaid', label: 'Chưa thu' }, { value: 'Overdue', label: 'Quá hạn' }, { value: 'Paid', label: 'Đã thu' }]} />
          <Button appearance="primary" onClick={() => setGenerating(true)}>Sinh hóa đơn</Button>
        </>}
      </PageHead>
      <div className="sheet">
        <DataTable rows={data?.items ?? []} loading={loading} columns={[
          { title: 'Kỳ / phòng', width: 130, render: (b) => `${b.billingMonth}, ${b.roomName}` },
          { title: 'Điện', render: (b) => money(b.electricAmount) }, { title: 'Nước', render: (b) => money(b.waterAmount) },
          { title: 'Tổng (gồm phạt)', render: (b) => money(b.totalAmount) },
          { title: mine ? 'Phần của tôi' : 'Chia theo người', width: 260, render: (b) => <>{b.shares.map((s) => <div key={s.studentId}>{mine ? '' : `${s.studentName}: `}{money(s.amount)} ({s.days} ngày), đã trả {money(s.paidAmount)}</div>)}</> },
          { title: 'Hạn nộp', width: 110, render: (b) => day(b.dueDate) },
          { title: 'Trạng thái', width: 110, render: (b) => <StatusTag value={b.status} /> },
          { title: 'Thao tác', width: 170, render: (b) => <div className="toolbar">
            {!mine && b.status !== 'Paid' && <Button size="xs" appearance="primary" onClick={() => setPaying(b)}>Thu tiền</Button>}
            <Button size="xs" onClick={() => run(() => utilityApi.receipt(b.id))}>Tải PDF</Button>
          </div> },
        ]} />
        <Pager total={data?.total ?? 0} page={page} onChange={setPage} />
      </div>
      {paying && <PaymentModal bill={paying} onClose={() => setPaying(null)} onDone={reload} />}
      {generating && <FormDialog title="Sinh hóa đơn theo kỳ" schema={generateSchema} onClose={() => setGenerating(false)} onDone={reload}
        onSubmit={utilityApi.generate} fields={[{ name: 'billingMonth', label: 'Kỳ (yyyy-MM)' }, { name: 'dueDate', label: 'Hạn nộp', type: 'date' }]} />}
    </>
  );
}
