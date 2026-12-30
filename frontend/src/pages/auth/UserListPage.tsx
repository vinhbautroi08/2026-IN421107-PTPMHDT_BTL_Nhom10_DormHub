import { useState } from 'react';
import { Button, Tag } from 'rsuite';
import { authApi } from '../../api/authApi';
import { DataTable, PageHead, Pager } from '../../components/common/DataPage';
import FormDialog from '../../components/common/FormDialog';
import { useAction, useLoad } from '../../components/common/hooks';
import { userSchema } from '../../schemas/authSchema';

export default function UserListPage() {
  const [page, setPage] = useState(1);
  const [creating, setCreating] = useState(false);
  const run = useAction();
  const { data, loading, reload } = useLoad(() => authApi.users(page), [page]);
  return (
    <>
      <PageHead title="Tài khoản"><Button appearance="primary" onClick={() => setCreating(true)}>Thêm tài khoản</Button></PageHead>
      <div className="sheet">
        <DataTable rows={data?.items ?? []} loading={loading} columns={[
          { title: 'Tên đăng nhập', render: (u) => u.username },
          { title: 'Họ tên', render: (u) => u.fullName },
          { title: 'Vai trò', render: (u) => u.role },
          { title: 'Trạng thái', render: (u) => <Tag color={u.isLocked ? 'red' : 'green'}>{u.isLocked ? 'Đã khóa' : 'Hoạt động'}</Tag> },
          { title: 'Thao tác', render: (u) => <Button size="xs" onClick={async () => { if (await run(() => authApi.toggleLock(u.id))) reload(); }}>{u.isLocked ? 'Mở khóa' : 'Khóa'}</Button> },
        ]} />
        <Pager total={data?.total ?? 0} page={page} onChange={setPage} />
      </div>
      {creating && <FormDialog drawer title="Thêm tài khoản" schema={userSchema} onSubmit={authApi.createUser} onClose={() => setCreating(false)} onDone={reload}
        fields={[{ name: 'username', label: 'Tên đăng nhập' }, { name: 'fullName', label: 'Họ tên' }, { name: 'password', label: 'Mật khẩu', type: 'password' },
          { name: 'role', label: 'Vai trò', type: 'select', options: ['Admin', 'Manager', 'Guard'].map((r) => ({ label: r, value: r })) }]} />}
    </>
  );
}
