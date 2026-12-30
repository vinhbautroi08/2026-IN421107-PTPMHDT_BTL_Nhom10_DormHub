import { Navigate, Route, Routes } from 'react-router-dom';
import AppShell from './components/layout/AppShell';
import ProtectedRoute from './components/auth/ProtectedRoute';
import LoginPage from './pages/auth/LoginPage';
import { menu } from './menu';
import { useAuthStore } from './stores/useAuthStore';

export default function App() {
  const role = useAuthStore((s) => s.user?.role);
  const home = menu.find((m) => role && m.roles.includes(role))?.path ?? '/login';
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<ProtectedRoute><AppShell /></ProtectedRoute>}>
        {menu.map((m) => <Route key={m.path} path={m.path} element={<ProtectedRoute roles={m.roles}>{m.element}</ProtectedRoute>} />)}
      </Route>
      <Route path="*" element={<Navigate to={home} replace />} />
    </Routes>
  );
}
