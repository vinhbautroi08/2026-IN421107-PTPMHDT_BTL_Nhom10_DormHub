import { ReactNode } from 'react';
import { Pagination, Table } from 'rsuite';
const { Column, HeaderCell, Cell } = Table;

export interface Col<T> { title: string; render: (row: T) => ReactNode; width?: number }

export function DataTable<T>({ rows, columns, loading }: { rows: T[]; columns: Col<T>[]; loading?: boolean }) {
  return (
    <Table data={rows as any[]} loading={loading} autoHeight wordWrap="break-word">
      {columns.map((c) => (
        <Column key={c.title} width={c.width} flexGrow={c.width ? 0 : 1} minWidth={110} verticalAlign="middle">
          <HeaderCell>{c.title}</HeaderCell>
          <Cell>{(row: any) => c.render(row as T)}</Cell>
        </Column>
      ))}
    </Table>
  );
}

export function Pager({ total, page, size = 10, onChange }: { total: number; page: number; size?: number; onChange: (p: number) => void }) {
  return total > size ? <Pagination prev next total={total} limit={size} activePage={page} onChangePage={onChange} maxButtons={5} /> : null;
}

export function PageHead({ title, children }: { title: string; children?: ReactNode }) {
  return <div className="page-head"><h2>{title}</h2><div className="toolbar">{children}</div></div>;
}
