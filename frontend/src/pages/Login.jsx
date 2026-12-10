import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Moon, Sun } from 'lucide-react';
import api from '../api.js';
import { storeUser } from '../lib/auth.js';
import { useLabels, useTheme } from '../hooks.js';
import FinoraLogo from '../components/FinoraLogo.jsx';

/**
 * Sign-in screen. Stores access/refresh tokens plus the current user profile in
 * localStorage.
 */
export default function Login() {
  const labels = useLabels();
  const t = labels.get;
  const { theme, toggleTheme } = useTheme();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState(null);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (localStorage.getItem('finora_token')) {
      navigate('/', { replace: true });
    }
  }, [navigate]);

  async function submit(e) {
    e.preventDefault();
    if (!email.trim() || !password) {
      setError(t('Please enter both email and password.', 'يرجى إدخال البريد الإلكتروني وكلمة المرور.'));
      return;
    }
    setLoading(true);
    setError(null);
    try {
      const data = await api.post('/auth/login', { email: email.trim(), password });
      localStorage.setItem('finora_token', data.accessToken);
      localStorage.setItem('finora_refresh_token', data.refreshToken);
      if (data.user) storeUser(data.user);
      navigate('/', { replace: true });
    } catch (err) {
      setError(err?.message ?? t('Login failed', 'فشل تسجيل الدخول'));
    } finally {
      setLoading(false);
    }
  }

  return (
    <div
      style={{
        minHeight: '100vh',
        display: 'grid',
        placeItems: 'center',
        padding: 20,
        position: 'relative',
      }}
    >
      <div style={{ position: 'absolute', top: 18, insetInlineEnd: 18, display: 'flex', gap: 6 }}>
        <button
          className="icon-btn"
          type="button"
          onClick={toggleTheme}
          title={theme === 'light' ? t('Switch to dark mode', 'الوضع الداكن') : t('Switch to light mode', 'الوضع الفاتح')}
          aria-label={theme === 'light' ? t('Switch to dark mode', 'الوضع الداكن') : t('Switch to light mode', 'الوضع الفاتح')}
        >
          {theme === 'light' ? <Moon size={18} aria-hidden="true" /> : <Sun size={18} aria-hidden="true" />}
        </button>
        <button
          className="icon-btn lang-btn"
          type="button"
          onClick={() => labels.setLang(labels.lang === 'ar' ? 'en' : 'ar')}
          title={t('Switch language', 'تغيير اللغة')}
          aria-label={t('Switch language', 'تغيير اللغة')}
        >
          {labels.lang === 'ar' ? 'EN' : 'ع'}
        </button>
      </div>

      <div className="card" style={{ width: 'min(420px, 100%)', padding: '28px 26px' }}>
        <div style={{ display: 'flex', justifyContent: 'center', marginBottom: 14 }}>
          <FinoraLogo variant="full" height={88} />
        </div>
        <h1 style={{ textAlign: 'center', margin: '0 0 6px', fontSize: 19, color: 'var(--text-strong)' }}>
          {t('Sign in to your workspace', 'تسجيل الدخول إلى مساحة العمل')}
        </h1>
        <p className="muted" style={{ textAlign: 'center', margin: '0 0 20px', fontSize: 12 }}>
          {t('Enterprise Financial ERP Platform', 'منصة إدارة الموارد المالية للمؤسسات')}
        </p>

        {error && <div className="err-box" role="alert" style={{ marginBottom: 14 }}>{error}</div>}

        <form onSubmit={submit} noValidate>
          <div className="field">
            <label htmlFor="login-email">{t('Email', 'البريد الإلكتروني')}</label>
            <input
              id="login-email"
              type="email"
              value={email}
              autoComplete="username"
              placeholder="name@company.com"
              onChange={(e) => setEmail(e.target.value)}
            />
          </div>
          <div className="field">
            <label htmlFor="login-password">{t('Password', 'كلمة المرور')}</label>
            <input
              id="login-password"
              type="password"
              value={password}
              autoComplete="current-password"
              placeholder="••••••••"
              onChange={(e) => setPassword(e.target.value)}
            />
          </div>
          <button
            className="btn primary"
            type="submit"
            disabled={loading}
            style={{ width: '100%', justifyContent: 'center', marginTop: 6 }}
          >
            {loading ? t('Signing in…', 'جارٍ الدخول…') : t('Sign in', 'دخول')}
          </button>
        </form>
      </div>
    </div>
  );
}
