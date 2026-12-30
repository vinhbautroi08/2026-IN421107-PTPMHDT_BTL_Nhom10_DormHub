import { useState } from 'react';
import { Button } from 'rsuite';
import { roomApi } from '../../api/roomApi';
import { utilityApi } from '../../api/utilityApi';
import { DataTable, PageHead, Pager } from '../../components/common/DataPage';
import FormDialog from '../../components/common/FormDialog';
import { useLoad } from '../../components/common/hooks';
import { day, money } from '../../components/common/StatusTag';
import { readingSchema, tariffSchema } from '../../schemas/utilitySchema';

const types = [{ value: 'Electric', label: 'Điện (kWh)' }, { value: 'Water', label: 'Nước (m³)' }];

export default function MeterReadingPage() {
  const [page, setPage] = useState(1);
  const [dialog, setDialog] = useState<'reading' | 'tariff' | null>(null);
  const readings = useLoad(() => utilityApi.readings(page), [page]);
  const tariffs = useLoad(utilityApi.tariffs, []);
  const rooms = useLoad(() => roomApi.rooms({ pageSize: 100, includeAll: true }), []);
  return (
    <>
      <PageHead title="Chỉ số công tơ"><Button appearance="primary" onClick={() => setDialog('reading')}>Ghi chỉ số</Button></PageHead>
      <div className="sheet">
        <DataTable rows={readings.data?.items ?? []} loading={readings.loading} columns={[
          { title: 'Kỳ', render: (r) => r.billingMonth }, { title: 'Phòng', render: (r) => r.roomName },
          { title: 'Điện cũ → mới', render: (r) => `${r.electricOld} → ${r.electricNew}` },
          { title: 'Nước cũ → mới', render: (r) => `${r.waterOld} → ${r.waterNew}` },
        ]} />
        <Pager total={readings.data?.total ?? 0} page={page} onChange={setPage} />
      </div>
      <PageHead title="Biểu giá bậc thang"><Button onClick={() => setDialog('tariff')}>Cập nhật biểu giá</Button></PageHead>
      <div className="sheet">
        <DataTable rows={tariffs.data ?? []} loading={tariffs.loading} columns={[
          { title: 'Hiệu lực từ', render: (t) => day(t.effectiveFrom) }, { title: 'Loại', render: (t) => types.find((x) => x.value === t.type)!.label },
          { title: 'Bậc', render: (t) => t.tierOrder }, { title: 'Đến mức', render: (t) => t.upTo ?? 'Không giới hạn' },
          { title: 'Đơn giá', render: (t) => money(t.unitPrice) },
        ]} />
      </div>
      {dialog === 'reading' && <FormDialog title="Ghi chỉ số" schema={readingSchema} onClose={() => setDialog(null)} onDone={readings.reload}
        onSubmit={utilityApi.record} initial={{ billingMonth: new Date().toISOString().slice(0, 7) }}
        fields={[
          { name: 'roomId', label: 'Phòng', type: 'select', options: rooms.data?.items.map((r) => ({ value: r.id, label: `${r.buildingName}, ${r.roomNumber}` })) },
          { name: 'billingMonth', label: 'Kỳ (yyyy-MM)' },
          { name: 'electricOld', label: 'Điện cũ (chỉ cần ở kỳ đầu)', type: 'number' }, { name: 'electricNew', label: 'Điện mới', type: 'number' },
          { name: 'waterOld', label: 'Nước cũ (chỉ cần ở kỳ đầu)', type: 'number' }, { name: 'waterNew', label: 'Nước mới', type: 'number' },
        ]} />}
      {dialog === 'tariff' && <FormDialog title="Cập nhật biểu giá" schema={tariffSchema} onClose={() => setDialog(null)} onDone={tariffs.reload} onSubmit={utilityApi.saveTariff}
        fields={[{ name: 'type', label: 'Loại', type: 'select', options: types }, { name: 'effectiveFrom', label: 'Hiệu lực từ', type: 'date' },
          { name: 'tiers', label: 'Các bậc (mức trên:đơn giá, bậc cuối để trống mức)' }]} />}
    </>
  );
}
