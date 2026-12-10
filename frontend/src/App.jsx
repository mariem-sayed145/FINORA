import { lazy, Suspense, useEffect, useState } from 'react';
import { BrowserRouter, Link, Routes, Route, useLocation, useNavigate } from 'react-router-dom';
import api, { clearSession } from './api.js';
import Sidebar from './components/Sidebar.jsx';
import Topbar from './components/Topbar.jsx';
import FinoraLogo from './components/FinoraLogo.jsx';
import ToastHost from './components/Toast.jsx';
import { useCurrentUser, useLabels, useTheme, useUnreadCount } from './hooks.js';
import { canAccessRoute, storeUser } from './lib/auth.js';
import { startRealtime, stopRealtime } from './lib/realtime.js';
import { notifySuccess } from './lib/toast.js';
const Dashboard = lazy(() => import('./pages/Dashboard.jsx'));
const Invoices = lazy(() => import('./pages/Invoices.jsx'));
const Payments = lazy(() => import('./pages/Payments.jsx'));
const Expenses = lazy(() => import('./pages/Expenses.jsx'));
const ExpenseCategories = lazy(() => import('./pages/ExpenseCategories.jsx'));
const Clients = lazy(() => import('./pages/Clients.jsx'));
const Leads = lazy(() => import('./pages/Leads.jsx'));
const Opportunities = lazy(() => import('./pages/Opportunities.jsx'));
const Contracts = lazy(() => import('./pages/Contracts.jsx'));
const Tasks = lazy(() => import('./pages/Tasks.jsx'));
const Documents = lazy(() => import('./pages/Documents.jsx'));
const Accounting = lazy(() => import('./pages/Accounting.jsx'));
const Reports = lazy(() => import('./pages/Reports.jsx'));
const Jobs = lazy(() => import('./pages/Jobs.jsx'));
const AuditLogs = lazy(() => import('./pages/AuditLogs.jsx'));
const Employees = lazy(() => import('./pages/Employees.jsx'));
const Users = lazy(() => import('./pages/Users.jsx'));
const Notifications = lazy(() => import('./pages/Notifications.jsx'));
const AiAnalysis = lazy(() => import('./pages/AiAnalysis.jsx'));
const Timesheets = lazy(() => import('./pages/Timesheets.jsx'));
const Services = lazy(() => import('./pages/Services.jsx'));
const ContractedServices = lazy(() => import('./pages/ContractedServices.jsx'));
const CrmActivities = lazy(() => import('./pages/CrmActivities.jsx'));
const Assignments = lazy(() => import('./pages/Assignments.jsx'));
const Departments = lazy(() => import('./pages/Departments.jsx'));
const Login = lazy(() => import('./pages/Login.jsx'));

function ProtectedRoute({ children }) {
  const navigate = useNavigate();
  const token = localStorage.getItem('finora_token');
  useEffect(() => {
    if (!token) navigate('/login', { replace: true });
  }, [token, navigate]);
  if (!token) return null;
  return children;
}

function NotFound({ labels }) {
  const t = labels.get;
  return (
    <div className="card" style={{ textAlign: 'center', padding: '48px 24px' }}>
      <h1 className="page-title" style={{ marginBottom: 8 }}>404</h1>
      <p className="muted" style={{ marginBottom: 18 }}>
        {t('The requested page was not found.', 'الصفحة المطلوبة غير موجودة.')}
      </p>
      <Link className="btn primary" to="/">
        {t('Back to Dashboard', 'العودة إلى لوحة التحكم')}
      </Link>
    </div>
  );
}

function AccessDenied({ labels }) {
  const t = labels.get;
  return (
    <div className="card" style={{ textAlign: 'center', padding: '48px 24px' }}>
      <h1 className="page-title" style={{ marginBottom: 8 }}>{t('Access Restricted', 'الوصول مقيد')}</h1>
      <p className="muted" style={{ marginBottom: 18 }}>
        {t(
          'Your current role does not have permission to view this module.',
          'دورك الحالي لا يملك صلاحية الوصول إلى هذه الوحدة.',
        )}
      </p>
      <Link className="btn primary" to="/">
        {t('Back to Dashboard', 'العودة إلى لوحة التحكم')}
      </Link>
    </div>
  );
}

function MandatoryPasswordChange({ labels, user, onSignOut }) {
  const t = labels.get;
  const navigate = useNavigate();
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState(null);

  async function submit(e) {
    e.preventDefault();
    setError(null);
    if (!currentPassword || !newPassword || !confirmPassword) {
      setError(t('Please complete all password fields.', 'يرجى إكمال جميع حقول كلمة المرور.'));
      return;
    }
    if (newPassword !== confirmPassword) {
      setError(t('New password and confirmation do not match.', 'كلمة المرور الجديدة وتأكيدها غير متطابقين.'));
      return;
    }
    setSaving(true);
    try {
      await api.post('/auth/change-password', { currentPassword, newPassword });
      await stopRealtime();
      clearSession();
      notifySuccess(
        t(
          'Password updated. Please sign in with your new password.',
          'تم تحديث كلمة المرور. يرجى تسجيل الدخول بكلمة المرور الجديدة.',
        ),
      );
      navigate('/login', { replace: true });
    } catch (err) {
      setError(err.message);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', padding: 20 }}>
      <div className="card" style={{ width: 'min(440px, 100%)', padding: '26px' }}>
        <div style={{ display: 'flex', justifyContent: 'center', marginBottom: 12 }}>
          <FinoraLogo variant="mark" height={44} />
        </div>
        <h2 style={{ margin: '0 0 8px', textAlign: 'center', color: 'var(--text-strong)' }}>{t('Password Change Required', 'يجب تغيير كلمة المرور')}</h2>
        <p className="muted" style={{ margin: '0 0 18px', fontSize: 13 }}>
          {t(
            `Account (${user?.email ?? ''}) requires a password update before accessing FINORA.`,
            `يتطلب الحساب (${user?.email ?? ''}) تحديث كلمة المرور قبل استخدام FINORA.`,
          )}
        </p>
        {error && <div className="err-box mb" role="alert">{error}</div>}
        <form onSubmit={submit} noValidate>
          <div className="field">
            <label htmlFor="req-cur-pw">{t('Current Password', 'كلمة المرور الحالية')}</label>
            <input
              id="req-cur-pw"
              type="password"
              autoComplete="current-password"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
            />
          </div>
          <div className="field">
            <label htmlFor="req-new-pw">{t('New Password', 'كلمة المرور الجديدة')}</label>
            <input
              id="req-new-pw"
              type="password"
              autoComplete="new-password"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
            />
          </div>
          <div className="field">
            <label htmlFor="req-conf-pw">{t('Confirm New Password', 'تأكيد كلمة المرور')}</label>
            <input
              id="req-conf-pw"
              type="password"
              autoComplete="new-password"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
            />
          </div>
          <div style={{ display: 'flex', gap: 10, justifyContent: 'space-between', marginTop: 14 }}>
            <button type="button" className="btn ghost" onClick={onSignOut} disabled={saving}>
              {t('Sign out', 'تسجيل الخروج')}
            </button>
            <button type="submit" className="btn primary" disabled={saving}>
              {saving ? t('Updating…', 'جارٍ التحديث…') : t('Update Password', 'تحديث كلمة المرور')}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

function Shell({ labels, onToggleLang, children }) {
  const navigate = useNavigate();
  const location = useLocation();
  const user = useCurrentUser();
  const { count: unreadCount } = useUnreadCount();
  const [mobileNavOpen, setMobileNavOpen] = useState(false);

  useEffect(() => {
    const handler = async () => {
      await stopRealtime();
      navigate('/login', { replace: true });
    };
    window.addEventListener('finora-unauthorized', handler);
    return () => window.removeEventListener('finora-unauthorized', handler);
  }, [navigate]);

  useEffect(() => {
    if (!localStorage.getItem('finora_token')) return;
    let active = true;
    api
      .get('/auth/me')
      .then((me) => {
        if (!active || !me) return;
        storeUser(me);
      })
      .catch(() => {
        // Handled by api interceptor if 401/403 PASSWORD_CHANGE_REQUIRED.
      });
    return () => {
      active = false;
    };
  }, []);

  const userId = user?.id ?? null;
  const mustChangePassword = Boolean(user?.mustChangePassword);

  useEffect(() => {
    if (!userId || mustChangePassword) {
      stopRealtime();
      return;
    }
    startRealtime();
    return () => {
      stopRealtime();
    };
  }, [userId, mustChangePassword]);

  useEffect(() => {
    const onLiveNotification = (e) => {
      const item = e.detail;
      if (!item || location.pathname === '/notifications') return;
      if (item.title) notifySuccess(item.title);
    };
    window.addEventListener('notifications:received', onLiveNotification);
    return () => window.removeEventListener('notifications:received', onLiveNotification);
  }, [location.pathname]);

  async function signOutFromPasswordWall() {
    await stopRealtime();
    try {
      const refreshToken = localStorage.getItem('finora_refresh_token');
      if (refreshToken) await api.post('/auth/logout', { refreshToken });
    } catch {
      // Ignore logout error
    }
    clearSession();
    navigate('/login', { replace: true });
  }

  if (user?.mustChangePassword) {
    return <MandatoryPasswordChange labels={labels} user={user} onSignOut={signOutFromPasswordWall} />;
  }

  return (
    <div className="app">
      <Sidebar
        labels={labels}
        mobileOpen={mobileNavOpen}
        onCloseMobile={() => setMobileNavOpen(false)}
        unreadCount={unreadCount}
      />
      <div className="main">
        <Topbar
          labels={labels}
          onToggleLang={onToggleLang}
          onOpenMenu={() => setMobileNavOpen(true)}
          unreadCount={unreadCount}
        />
        <main className="content">{children}</main>
      </div>
    </div>
  );
}

const PAGE_PATHS = [
  ['invoices', Invoices],
  ['payments', Payments],
  ['expenses', Expenses],
  ['expense-categories', ExpenseCategories],
  ['leads', Leads],
  ['opportunities', Opportunities],
  ['clients', Clients],
  ['contracts', Contracts],
  ['services', Services],
  ['contracted-services', ContractedServices],
  ['crm-activities', CrmActivities],
  ['assignments', Assignments],
  ['tasks', Tasks],
  ['documents', Documents],
  ['accounting', Accounting],
  ['reports', Reports],
  ['ai', AiAnalysis],
  ['jobs', Jobs],
  ['audit-logs', AuditLogs],
  ['employees', Employees],
  ['departments', Departments],
  ['users', Users],
  ['notifications', Notifications],
  ['timesheets', Timesheets],
];

export default function App() {
  useTheme();
  const labels = useLabels();
  const user = useCurrentUser();
  const toggleLang = () => labels.setLang(labels.lang === 'ar' ? 'en' : 'ar');

  return (
    <BrowserRouter>
      <ToastHost />
      <Suspense
        fallback={(
          <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', padding: 24 }} role="status">
            <div className="card" style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 14, padding: '28px 36px' }}>
              <FinoraLogo variant="full" height={64} />
              <span className="muted" style={{ fontSize: 12.5 }}>{labels.get('Loading FINORA workspace…', 'جارٍ تحميل مساحة العمل…')}</span>
            </div>
          </div>
        )}
      >
        <Routes>
          <Route path="/login" element={<Login />} />

        <Route
          path="/*"
          element={
            <ProtectedRoute>
              <Shell labels={labels} onToggleLang={toggleLang}>
                <Routes>
                  <Route index element={<Dashboard labels={labels} />} />
                  {PAGE_PATHS.map(([path, Component]) => (
                    <Route
                      key={path}
                      path={path}
                      element={
                        canAccessRoute(path, user) ? (
                          <Component labels={labels} />
                        ) : (
                          <AccessDenied labels={labels} />
                        )
                      }
                    />
                  ))}
                  <Route path="*" element={<NotFound labels={labels} />} />
                </Routes>
              </Shell>
            </ProtectedRoute>
          }
        />
        </Routes>
      </Suspense>
    </BrowserRouter>
  );
}
