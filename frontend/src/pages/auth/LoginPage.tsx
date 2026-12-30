import { FormEvent, useState } from 'react';
import { Navigate } from 'react-router-dom';
import { Button, Input } from 'rsuite';
import { authApi } from '../../api/authApi';
import { useAction } from '../../components/common/hooks';
import { loginSchema } from '../../schemas/authSchema';
import { useAuthStore } from '../../stores/useAuthStore';

export default function LoginPage() {
  const { user, setSession } = useAuthStore();
  const [form, setForm] = useState({ username: '', password: '' });
  const [error, setError] = useState('');
  const run = useAction();
  if (user) return <Navigate to="/" replace />;
  const submit = (e: FormEvent) => {
    e.preventDefault();
    const parsed = loginSchema.safeParse(form);
    if (!parsed.success) return setError(parsed.error.issues[0].message);
    setError('');
    void run(async () => setSession(await authApi.login(parsed.data)));
  };
  return (
    <div className="login">
      <form className="sheet" onSubmit={submit}>
        <h2>DormHub</h2>
        <p>Quản lý ký túc xá, Đại học Đồng Tháp</p>
        <div className="field"><label htmlFor="u">Tên đăng nhập</label>
          <Input id="u" autoComplete="username" value={form.username} onChange={(username) => setForm({ ...form, username })} /></div>
        <div className="field"><label htmlFor="p">Mật khẩu</label>
          <Input id="p" type="password" autoComplete="current-password" value={form.password} onChange={(password) => setForm({ ...form, password })} /></div>
        {error && <div className="error field" role="alert">{error}</div>}
        <Button type="submit" appearance="primary" block>Đăng nhập</Button>
      </form>
    </div>
  );
}
