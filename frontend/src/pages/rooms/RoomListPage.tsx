import { useState } from 'react';
import { Button, InputNumber, SelectPicker } from 'rsuite';
import { roomApi } from '../../api/roomApi';
import { DataTable, PageHead, Pager } from '../../components/common/DataPage';
import FormDialog from '../../components/common/FormDialog';
import { useAction, useLoad } from '../../components/common/hooks';
import StatusTag, { genderOptions, genderText, money } from '../../components/common/StatusTag';
import { roomSchema, roomUpdateSchema } from '../../schemas/roomSchema';
import { useAuthStore } from '../../stores/useAuthStore';
import { useRoomStore } from '../../stores/useRoomStore';
import type { Room } from '../../types';

export default function RoomListPage() {
  const role = useAuthStore((s) => s.user!.role);
  const staff = role !== 'Student';
  const { buildings, loadBuildings } = useRoomStore();
  const [filter, setFilter] = useState<Record<string, unknown>>({ page: 1 });
  const [editing, setEditing] = useState<Partial<Room> | null>(null);
  const run = useAction();
  useLoad(loadBuildings, []);
  const { data, loading, reload } = useLoad(() => roomApi.rooms({ ...filter, includeAll: staff, pageSize: 10 }), [filter]);
  const set = (key: string, value: unknown) => setFilter({ ...filter, [key]: value || undefined, page: 1 });
  const buildingOptions = buildings.map((b) => ({ value: b.id, label: b.name }));
  return (
    <>
      <PageHead title={staff ? 'Phòng ở' : 'Phòng còn trống'}>
        <SelectPicker placeholder="Tòa nhà" searchable={false} data={buildingOptions} onChange={(v) => set('buildingId', v)} />
        <SelectPicker placeholder="Giới tính" searchable={false} data={genderOptions} onChange={(v) => set('gender', v)} />
        <InputNumber placeholder="Sức chứa từ" min={1} style={{ width: 130 }} onChange={(v) => set('minCapacity', v)} />
        <InputNumber placeholder="Giá từ" min={0} step={50000} style={{ width: 130 }} onChange={(v) => set('minFee', v)} />
        <InputNumber placeholder="Giá đến" min={0} step={50000} style={{ width: 130 }} onChange={(v) => set('maxFee', v)} />
        {role === 'Admin' && <Button appearance="primary" onClick={() => setEditing({})}>Thêm phòng</Button>}
      </PageHead>
      <div className="sheet">
        <DataTable rows={data?.items ?? []} loading={loading} columns={[
          { title: 'Phòng', render: (r) => `${r.buildingName}, ${r.roomNumber}` },
          { title: 'Giới tính', render: (r) => genderText[r.genderType] },
          { title: 'Sĩ số', render: (r) => `${r.currentOccupancy}/${r.maxCapacity}` },
          { title: 'Giá/tháng', render: (r) => money(r.monthlyRentFee) },
          { title: 'Trạng thái', render: (r) => <StatusTag value={r.status} /> },
          ...(staff ? [{ title: 'Thao tác', width: 260, render: (r: Room) => <div className="toolbar">
            <Button size="xs" onClick={() => setEditing(r)}>Sửa</Button>
            <Button size="xs" onClick={async () => { if (await run(() => roomApi.setMaintenance(r.id, r.status !== 'Maintenance'))) reload(); }}>{r.status === 'Maintenance' ? 'Mở lại' : 'Bảo trì'}</Button>
            {role === 'Admin' && <Button size="xs" color="red" appearance="ghost" onClick={async () => { if (confirm(`Xóa phòng ${r.roomNumber}?`) && await run(() => roomApi.deleteRoom(r.id))) reload(); }}>Xóa</Button>}
          </div> }] : []),
        ]} />
        <Pager total={data?.total ?? 0} page={filter.page as number} onChange={(page) => setFilter({ ...filter, page })} />
      </div>
      {editing && <FormDialog title={editing.id ? 'Sửa phòng' : 'Thêm phòng'} initial={editing} onClose={() => setEditing(null)} onDone={reload}
        schema={editing.id ? roomUpdateSchema : roomSchema} onSubmit={(v) => roomApi.saveRoom(v, editing.id)}
        fields={[
          ...(editing.id ? [] : [{ name: 'buildingId', label: 'Tòa nhà', type: 'select' as const, options: buildingOptions }, { name: 'roomNumber', label: 'Số phòng' }, { name: 'genderType', label: 'Giới tính', type: 'select' as const, options: genderOptions }]),
          { name: 'maxCapacity', label: 'Sức chứa', type: 'number' }, { name: 'monthlyRentFee', label: 'Giá phòng mỗi tháng', type: 'number' },
        ]} />}
    </>
  );
}
