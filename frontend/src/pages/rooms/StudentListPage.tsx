import { useState } from 'react';
import { Button, Input } from 'rsuite';
import { roomApi } from '../../api/roomApi';
import { DataTable, PageHead, Pager } from '../../components/common/DataPage';
import FormDialog from '../../components/common/FormDialog';
import { useAction, useLoad } from '../../components/common/hooks';
import { genderOptions, genderText } from '../../components/common/StatusTag';
import { studentSchema, studentUpdateSchema } from '../../schemas/roomSchema';
import type { Student } from '../../types';

export default function StudentListPage() {
  const [query, setQuery] = useState({ page: 1, search: '' });
  const [editing, setEditing] = useState<Partial<Student> | null>(null);
  const run = useAction();
  const { data, loading, reload } = useLoad(() => roomApi.students({ page: query.page, search: query.search || undefined, pageSize: 10 }), [query]);
  return (
    <>
      <PageHead title="Sinh viên">
        <Input placeholder="Tìm theo MSSV hoặc họ tên" onChange={(search) => setQuery({ page: 1, search })} />
        <Button appearance="primary" onClick={() => setEditing({})}>Thêm sinh viên</Button>
      </PageHead>
      <div className="sheet">
        <DataTable rows={data?.items ?? []} loading={loading} columns={[
          { title: 'MSSV', render: (s) => s.studentCode }, { title: 'Họ tên', render: (s) => s.fullName },
          { title: 'Giới tính', render: (s) => genderText[s.gender] }, { title: 'Khoa', render: (s) => s.faculty },
          { title: 'Điện thoại', render: (s) => s.phone }, { title: 'CCCD', render: (s) => s.citizenId },
          { title: 'Thao tác', render: (s) => <div className="toolbar">
            <Button size="xs" onClick={() => setEditing(s)}>Sửa</Button>
            <Button size="xs" color="red" appearance="ghost" onClick={async () => { if (confirm(`Xóa ${s.fullName}?`) && await run(() => roomApi.deleteStudent(s.id))) reload(); }}>Xóa</Button>
          </div> },
        ]} />
        <Pager total={data?.total ?? 0} page={query.page} onChange={(page) => setQuery({ ...query, page })} />
      </div>
      {editing && <FormDialog title={editing.id ? 'Sửa hồ sơ' : 'Thêm sinh viên'} initial={editing} onClose={() => setEditing(null)} onDone={reload}
        schema={editing.id ? studentUpdateSchema : studentSchema} onSubmit={(v) => roomApi.saveStudent(v, editing.id)}
        fields={[
          ...(editing.id ? [] : [{ name: 'studentCode', label: 'MSSV (cũng là tên đăng nhập)' }, { name: 'gender', label: 'Giới tính', type: 'select' as const, options: genderOptions }, { name: 'password', label: 'Mật khẩu ban đầu', type: 'password' as const }]),
          { name: 'fullName', label: 'Họ tên' }, { name: 'faculty', label: 'Khoa' }, { name: 'phone', label: 'Số điện thoại' }, { name: 'citizenId', label: 'CCCD' },
        ]} />}
    </>
  );
}
