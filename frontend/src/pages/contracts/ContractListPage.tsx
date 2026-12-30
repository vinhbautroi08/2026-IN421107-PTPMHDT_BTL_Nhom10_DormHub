import { useState } from 'react';
import { Button, SelectPicker } from 'rsuite';
import { contractApi } from '../../api/contractApi';
import { roomApi } from '../../api/roomApi';
import { DataTable, PageHead, Pager } from '../../components/common/DataPage';
import FormDialog, { Field } from '../../components/common/FormDialog';
import { useLoad } from '../../components/common/hooks';
import StatusTag, { day } from '../../components/common/StatusTag';
import { contractSchema, renewSchema, terminateSchema } from '../../schemas/contractSchema';
import { useAuthStore } from '../../stores/useAuthStore';
import { useContractStore } from '../../stores/useContractStore';
import type { Contract } from '../../types';
import TransferRoomModal from './TransferRoomModal';

type Dialog = { kind: 'create' } | { kind: 'renew' | 'terminate' | 'transfer'; contract: Contract };

const roomNote: Record<string, string> = { Full: ', đầy', Maintenance: ', bảo trì' };

function CreateContractModal({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const students = useLoad(() => roomApi.students({ pageSize: 100 }), []);
  const rooms = useLoad(() => roomApi.rooms({ pageSize: 100, includeAll: true }), []);
  const fields: Field[] = [
    { name: 'studentId', label: 'Sinh viên', type: 'select', options: students.data?.items.map((s) => ({ value: s.id, label: `${s.studentCode} ${s.fullName}` })) },
    { name: 'roomId', label: 'Phòng', type: 'select', options: rooms.data?.items.map((r) => ({ value: r.id, label: `${r.buildingName}, ${r.roomNumber} (${r.currentOccupancy}/${r.maxCapacity}${roomNote[r.status] ?? ''})` })) },
    { name: 'startDate', label: 'Ngày bắt đầu', type: 'date' }, { name: 'endDate', label: 'Ngày kết thúc', type: 'date' },
    { name: 'depositAmount', label: 'Tiền cọc', type: 'number' },
  ];
  return <FormDialog title="Xếp phòng và lập hợp đồng" fields={fields} initial={{ depositAmount: 500000 }} schema={contractSchema} onSubmit={contractApi.create} onClose={onClose} onDone={onDone} />;
}


export default function ContractListPage() {
  const admin = useAuthStore((s) => s.user?.role === 'Admin');
  const { status, setStatus } = useContractStore();
  const [page, setPage] = useState(1);
  const [dialog, setDialog] = useState<Dialog | null>(null);
  const { data, loading, reload } = useLoad(() => contractApi.list({ page, pageSize: 10, status: status ?? undefined }), [page, status]);
  const close = () => setDialog(null);
  return (
    <>
      <PageHead title="Hợp đồng">
        <SelectPicker placeholder="Mọi trạng thái" searchable={false} value={status} onChange={(v) => { setStatus(v); setPage(1); }}
          data={[{ value: 'Active', label: 'Hiệu lực' }, { value: 'Expired', label: 'Hết hạn' }, { value: 'Terminated', label: 'Đã thanh lý' }]} />
        <Button appearance="primary" onClick={() => setDialog({ kind: 'create' })}>Xếp phòng</Button>
      </PageHead>
      <div className="sheet">
        <DataTable rows={data?.items ?? []} loading={loading} columns={[
          { title: 'Mã hợp đồng', render: (c) => c.contractCode },
          { title: 'Sinh viên', render: (c) => `${c.studentCode} ${c.studentName}` },
          { title: 'Phòng', width: 90, render: (c) => c.roomName },
          { title: 'Thời hạn', render: (c) => `${day(c.startDate)} đến ${day(c.endDate)}` },
          { title: 'Trạng thái', width: 130, render: (c) => <StatusTag value={c.status} /> },
          { title: 'Thao tác', width: 270, render: (c) => c.status === 'Active' && <div className="toolbar">
            <Button size="xs" onClick={() => setDialog({ kind: 'transfer', contract: c })}>Chuyển phòng</Button>
            <Button size="xs" onClick={() => setDialog({ kind: 'renew', contract: c })}>Gia hạn</Button>
            <Button size="xs" color="red" appearance="ghost" onClick={() => setDialog({ kind: 'terminate', contract: c })}>Thanh lý</Button>
          </div> },
        ]} />
        <Pager total={data?.total ?? 0} page={page} onChange={setPage} />
      </div>
      {dialog?.kind === 'create' && <CreateContractModal onClose={close} onDone={reload} />}
      {dialog?.kind === 'transfer' && <TransferRoomModal contract={dialog.contract} onClose={close} onDone={reload} />}
      {dialog?.kind === 'renew' && <FormDialog title={`Gia hạn ${dialog.contract.contractCode}`} schema={renewSchema} onClose={close} onDone={reload}
        onSubmit={(v) => contractApi.renew(dialog.contract.id, v)} fields={[{ name: 'newEndDate', label: 'Ngày kết thúc mới', type: 'date' }]} />}
      {dialog?.kind === 'terminate' && <FormDialog title={`Thanh lý ${dialog.contract.contractCode}`} schema={terminateSchema} initial={{ force: 'no' }} onClose={close} onDone={reload}
        onSubmit={(v) => contractApi.terminate(dialog.contract.id, v)}
        fields={[{ name: 'reason', label: 'Lý do' }, ...(admin ? [{ name: 'force', label: 'Cưỡng chế khi còn nợ', type: 'select' as const, options: [{ value: 'no', label: 'Không' }, { value: 'yes', label: 'Có, ghi vào audit log' }] }] : [])]} />}
    </>
  );
}
