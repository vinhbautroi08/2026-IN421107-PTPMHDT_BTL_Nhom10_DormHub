import { NavLink, Outlet } from 'react-router-dom';
import { Button } from 'rsuite';
import { authApi } from '../../api/authApi';
import { useAuthStore } from '../../stores/useAuthStore';
import { menu } from '../../menu';

export default function AppShell() {
  const { user, refreshToken, clear } = useAuthStore();
  const logout = () => { if (refreshToken) authApi.logout(refreshToken).catch(() => {}); clear(); };
  return (
    <div className="shell">
      <nav className="side">
        <h1>DormHub</h1>
        {menu.filter((m) => m.roles.includes(user!.role)).map((m) => <NavLink key={m.path} to={m.path}>{m.label}</NavLink>)}
      </nav>
      <main className="main">
        <div className="topbar"><span>{user!.fullName} ({user!.role})</span><Button size="sm" onClick={logout}>Đăng xuất</Button></div>
        <Outlet />
      </main>
    </div>
  );
}
