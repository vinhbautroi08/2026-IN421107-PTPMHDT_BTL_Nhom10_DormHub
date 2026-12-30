import { useState } from 'react';
import { Button } from 'rsuite';
import { roomApi } from '../../api/roomApi';
import { DataTable, PageHead } from '../../components/common/DataPage';
import FormDialog from '../../components/common/FormDialog';
import { useAction, useLoad } from '../../components/common/hooks';
import { genderText } from '../../components/common/StatusTag';
import { buildingSchema, buildingUpdateSchema } from '../../schemas/roomSchema';
import { useAuthStore } from '../../stores/useAuthStore';
import { useRoomStore } from '../../stores/useRoomStore';
import type { Building } from '../../types';

export default function BuildingListPage() {
  const admin = useAuthStore((s) => s.user?.role === 'Admin');
  const { buildings, loadBuildings } = useRoomStore();
  const [editing, setEditing] = useState<Partial<Building> | null>(null);
  const run = useAction();
  const { loading, reload } = useLoad(loadBuildings, []);
  return (
    <>
      <PageHead title="Tòa nhà">{admin && <Button appearance="primary" onClick={() => setEditing({ curfewTime: '22:30' })}>Thêm tòa nhà</Button>}</PageHead>
      <div className="sheet">
        <DataTable rows={buildings} loading={loading} columns={[
          { title: 'Mã', render: (b) => b.code },
          { title: 'Tên', render: (b) => b.name },
          { title: 'Đối tượng', render: (b) => genderText[b.genderPolicy] },
          { title: 'Giờ giới nghiêm', render: (b) => b.curfewTime.slice(0, 5) },
          { title: 'Thao tác', render: (b) => <div className="toolbar">
            <Button size="xs" onClick={() => setEditing({ ...b, curfewTime: b.curfewTime.slice(0, 5) })}>Sửa</Button>
            {admin && <Button size="xs" color="red" appearance="ghost" onClick={async () => { if (confirm(`Xóa ${b.name}?`) && await run(() => roomApi.deleteBuilding(b.id))) reload(); }}>Xóa</Button>}
          </div> },
        ]} />
      </div>
      {editing && <FormDialog title={editing.id ? 'Sửa tòa nhà' : 'Thêm tòa nhà'} initial={editing} onClose={() => setEditing(null)} onDone={reload}
        schema={editing.id ? buildingUpdateSchema : buildingSchema}
        onSubmit={(v) => roomApi.saveBuilding({ ...v, curfewTime: v.curfewTime.slice(0, 5) + ':00' }, editing.id)}
        fields={[
          ...(editing.id ? [] : [{ name: 'code', label: 'Mã tòa' }, { name: 'genderPolicy', label: 'Đối tượng', type: 'select' as const, options: Object.entries(genderText).map(([value, label]) => ({ value, label })) }]),
          { name: 'name', label: 'Tên tòa' }, { name: 'curfewTime', label: 'Giờ giới nghiêm (HH:mm)' },
        ]} />}
    </>
  );
}
