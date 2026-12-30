import type { ReactElement } from 'react';
import type { Role } from './types';
import DashboardOverviewPage from './pages/dashboard/DashboardOverviewPage';
import UserListPage from './pages/auth/UserListPage';
import AuditLogPage from './pages/auth/AuditLogPage';
import BuildingListPage from './pages/rooms/BuildingListPage';
import RoomListPage from './pages/rooms/RoomListPage';
import StudentListPage from './pages/rooms/StudentListPage';
import ContractListPage from './pages/contracts/ContractListPage';
import MyContractPage from './pages/contracts/MyContractPage';
import MeterReadingPage from './pages/utilities/MeterReadingPage';
import UtilityBillPage from './pages/utilities/UtilityBillPage';
import MyQrPassPage from './pages/gate/MyQrPassPage';
import GuardScannerPage from './pages/gate/GuardScannerPage';
import GateLogPage from './pages/gate/GateLogPage';

const staff: Role[] = ['Admin', 'Manager'];
export const menu: { path: string; label: string; roles: Role[]; element: ReactElement }[] = [
  { path: '/dashboard', label: 'Tổng quan', roles: staff, element: <DashboardOverviewPage /> },
  { path: '/scanner', label: 'Quét cổng', roles: ['Guard'], element: <GuardScannerPage /> },
  { path: '/my-qr', label: 'Thẻ QR của tôi', roles: ['Student'], element: <MyQrPassPage /> },
  { path: '/my-contract', label: 'Hợp đồng của tôi', roles: ['Student'], element: <MyContractPage /> },
  { path: '/rooms', label: 'Phòng ở', roles: ['Admin', 'Manager', 'Student'], element: <RoomListPage /> },
  { path: '/buildings', label: 'Tòa nhà', roles: staff, element: <BuildingListPage /> },
  { path: '/students', label: 'Sinh viên', roles: staff, element: <StudentListPage /> },
  { path: '/contracts', label: 'Hợp đồng', roles: staff, element: <ContractListPage /> },
  { path: '/readings', label: 'Chỉ số & biểu giá', roles: staff, element: <MeterReadingPage /> },
  { path: '/bills', label: 'Hóa đơn điện nước', roles: ['Admin', 'Manager', 'Student'], element: <UtilityBillPage /> },
  { path: '/gate-logs', label: 'Nhật ký cổng', roles: ['Admin', 'Manager', 'Guard', 'Student'], element: <GateLogPage /> },
  { path: '/users', label: 'Tài khoản', roles: ['Admin'], element: <UserListPage /> },
  { path: '/audit-logs', label: 'Audit log', roles: ['Admin'], element: <AuditLogPage /> },
];
