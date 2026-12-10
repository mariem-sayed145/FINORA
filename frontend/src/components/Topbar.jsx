import { useEffect, useRef, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { Bell, ChevronDown, ChevronRight, KeyRound, LogOut, Menu, Moon, Search, Sun } from 'lucide-react';
import api, { clearSession } from '../api.js';
import { useCurrentUser, useMutation, useRealtimeStatus, useTheme, useUnreadCount } from '../hooks.js';
import { NAV_GROUPS, canAccessRoute } from '../lib/auth.js';
import { stopRealtime } from '../lib/realtime.js';
import FinoraLogo from './FinoraLogo.jsx';
import Modal, { CancelButton } from './Modal.jsx';
import Form from './Form.jsx';
import { notifySuccess } from '../lib/toast.js';

const SEARCH_DESTINATIONS = [
  ['/', 'Dashboard', 'لوحة التحكم'],
  ['/leads', 'Leads', 'العملاء المحتملون'],
  ['/opportunities', 'Opportunities', 'فرص البيع'],
  ['/clients', 'Clients', 'العملاء'],
  ['/crm-activities', 'CRM Activities', 'أنشطة CRM'],
  ['/contracts', 'Contracts', 'العقود'],
  ['/services', 'Service Catalog', 'كتالوج الخدمات'],
  ['/contracted-services', 'Contracted Services', 'الخدمات المتعاقد عليها'],
  ['/assignments', 'Assignments', 'التكليفات'],
  ['/tasks', 'Tasks', 'المهام'],
  ['/timesheets', 'Timesheets', 'سجلات الساعات'],
  ['/documents', 'Documents', 'المستندات'],
  ['/invoices', 'Invoices', 'الفواتير'],
  ['/payments', 'Payments', 'المدفوعات'],
  ['/expenses', 'Expenses', 'المصروفات'],
  ['/expense-categories', 'Expense Categories', 'فئات المصروفات'],
  ['/accounting', 'Accounting', 'المحاسبة'],
  ['/reports', 'Reports', 'التقارير'],
  ['/ai', 'AI Analysis', 'التحليل الذكي'],
  ['/jobs', 'Background Jobs', 'المهام الخلفية'],
  ['/audit-logs', 'Audit Logs', 'سجلات التدقيق'],
  ['/employees', 'Employees', 'الموظفون'],
  ['/departments', 'Departments', 'الأقسام'],
  ['/users', 'Users & Roles', 'المستخدمون والأدوار'],
  ['/notifications', 'Notifications', 'الإشعارات'],
];

function getBreadcrumb(pathname, t) {
  const seg = pathname.replace(/^\//, '').split('/')[0];
  if (!seg) return { group: t('Overview', 'نظرة عامة'), page: t('Dashboard', 'لوحة التحكم') };
  for (const g of NAV_GROUPS) {
    const found = g.items.find((i) => i.key === seg);
    if (found) return { group: t(g.title.en, g.title.ar), page: t(found.en, found.ar) };
  }
  return { group: 'FINORA', page: seg };
}

export default function Topbar({ labels, onToggleLang, onOpenMenu }) {
  const t = labels.get;
  const navigate = useNavigate();
  const location = useLocation();
  const user = useCurrentUser();
  const { theme, toggleTheme } = useTheme();
  const realtime = useRealtimeStatus();
  const { count: unread } = useUnreadCount();
  const [searchOpen, setSearchOpen] = useState(false);
  const [search, setSearch] = useState('');
  const [menuOpen, setMenuOpen] = useState(false);
  const [pwOpen, setPwOpen] = useState(false);
  const [pwForm, setPwForm] = useState({});
  const menuRef = useRef(null);
  const searchRef = useRef(null);

  const changePassword = useMutation((body) => api.post('/auth/change-password', body));
  const crumb = getBreadcrumb(location.pathname, t);

  const results = search.trim()
    ? SEARCH_DESTINATIONS.filter(
        ([path, en, ar]) =>
          canAccessRoute(path, user) &&
          `${en} ${ar}`.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()),
      ).slice(0, 6)
    : [];

  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        document.getElementById('global-search')?.focus();
      }
      if (e.key === 'Escape') {
        setMenuOpen(false);
        setSearch('');
      }
    };
    const onClickOutside = (e) => {
      if (menuRef.current && !menuRef.current.contains(e.target)) setMenuOpen(false);
      if (searchRef.current && !searchRef.current.contains(e.target)) setSearch('');
    };
    window.addEventListener('keydown', onKey);
    document.addEventListener('mousedown', onClickOutside);
    return () => {
      window.removeEventListener('keydown', onKey);
      document.removeEventListener('mousedown', onClickOutside);
    };
  }, []);

  const initials =
    (user?.fullName ?? user?.email)
      ?.split(/[\s@._-]+/)
      .filter(Boolean)
      .map((p) => p[0]?.toUpperCase())
      .slice(0, 2)
      .join('') || 'FI';

  async function logout() {
    setMenuOpen(false);
    await stopRealtime();
    try {
      const refreshToken = localStorage.getItem('finora_refresh_token');
      if (refreshToken) await api.post('/auth/logout', { refreshToken });
    } catch {
      // Clear local session even if the API call fails.
    }
    clearSession();
    navigate('/login', { replace: true });
  }

  async function submitPassword(values) {
    try {
      await changePassword.mutate(values);
      await stopRealtime();
      setPwOpen(false);
      setPwForm({});
      notifySuccess(
        t(
          'Password changed. Please sign in again with your new password.',
          'تم تغيير كلمة المرور. يرجى تسجيل الدخول مجددًا بكلمة المرور الجديدة.',
        ),
      );
      clearSession();
      navigate('/login', { replace: true });
    } catch {
      // Displayed inside modal.
    }
  }

  return (
    <>
      <header className="topbar">
        <div className="top-start">
          <button
            className="icon-btn menu-toggle"
            type="button"
            onClick={onOpenMenu}
            title={t('Open menu', 'فتح القائمة')}
            aria-label={t('Open menu', 'فتح القائمة')}
          >
            <Menu size={19} aria-hidden="true" />
          </button>

          <span className="top-brand-mobile">
            <FinoraLogo variant="mark" height={28} />
          </span>

          <nav className="breadcrumb" aria-label={t('Breadcrumb', 'مسار التنقل')}>
            <span>{crumb.group}</span>
            <ChevronRight size={13} aria-hidden="true" />
            <b>{crumb.page}</b>
          </nav>

          <div ref={searchRef} className={`search ${searchOpen ? 'search--open' : ''}`}>
            <Search size={15} className="search-icon" aria-hidden="true" />
            <input
              id="global-search"
              type="text"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === 'Enter' && results[0]) {
                  navigate(results[0][0]);
                  setSearch('');
                  setSearchOpen(false);
                }
                if (event.key === 'Escape') {
                  setSearch('');
                  setSearchOpen(false);
                }
              }}
              placeholder={t('Search pages…', 'ابحث عن صفحة…')}
              aria-label={t('Search', 'بحث')}
              aria-expanded={results.length > 0}
              aria-controls="global-search-results"
            />
            <kbd className="search-kbd">Ctrl+K</kbd>
            {results.length > 0 && (
              <div className="search-results" id="global-search-results" role="listbox">
                {results.map(([path, en, ar]) => (
                  <button
                    key={path}
                    type="button"
                    role="option"
                    aria-selected={false}
                    onClick={() => {
                      navigate(path);
                      setSearch('');
                      setSearchOpen(false);
                    }}
                  >
                    {t(en, ar)}
                  </button>
                ))}
              </div>
            )}
          </div>
        </div>

        <div className="top-actions">
          <button
            className="icon-btn search-toggle"
            type="button"
            onClick={() => {
              setSearchOpen((v) => !v);
              setTimeout(() => document.getElementById('global-search')?.focus(), 60);
            }}
            title={t('Search', 'بحث')}
            aria-label={t('Search', 'بحث')}
          >
            <Search size={17} aria-hidden="true" />
          </button>

          <button
            className="icon-btn"
            title={
              realtime.status === 'connected'
                ? t('Notifications (Live connected)', 'الإشعارات (متصل مباشرة)')
                : realtime.status === 'reconnecting'
                  ? t('Notifications (Reconnecting…)', 'الإشعارات (جارٍ إعادة الاتصال…)')
                  : t('Notifications', 'الإشعارات')
            }
            aria-label={t('Notifications', 'الإشعارات')}
            type="button"
            onClick={() => navigate('/notifications')}
          >
            <Bell size={17} aria-hidden="true" />
            {unread > 0 && <span className="dot">{unread > 99 ? '99+' : unread}</span>}
          </button>

          <span className="top-divider" aria-hidden="true" />

          <button
            className="icon-btn"
            onClick={toggleTheme}
            title={
              theme === 'light'
                ? t('Switch to dark mode', 'التبديل إلى الوضع الداكن')
                : t('Switch to light mode', 'التبديل إلى الوضع الفاتح')
            }
            aria-label={
              theme === 'light'
                ? t('Switch to dark mode', 'التبديل إلى الوضع الداكن')
                : t('Switch to light mode', 'التبديل إلى الوضع الفاتح')
            }
            type="button"
          >
            {theme === 'light' ? <Moon size={17} aria-hidden="true" /> : <Sun size={17} aria-hidden="true" />}
          </button>

          <button
            className="icon-btn lang-btn"
            onClick={onToggleLang}
            title={t('Switch language', 'تغيير اللغة')}
            aria-label={t('Switch language', 'تغيير اللغة')}
            type="button"
          >
            {labels.lang === 'ar' ? 'EN' : 'ع'}
          </button>

          <div className="user-wrap" ref={menuRef}>
            <button
              className="user"
              type="button"
              onClick={() => setMenuOpen((v) => !v)}
              aria-expanded={menuOpen}
              aria-haspopup="menu"
              title={t('Account menu', 'قائمة الحساب')}
            >
              <span className="avatar">{initials}</span>
              <span className="user-meta">
                <span className="user-name">{user?.fullName ?? user?.email ?? t('Signed-in user', 'مستخدم')}</span>
                <span className="user-role">{user?.roles?.[0] ?? t('User', 'مستخدم')}</span>
              </span>
              <ChevronDown size={14} className="user-chevron" aria-hidden="true" />
            </button>

            {menuOpen && (
              <div className="user-menu" role="menu">
                <div className="user-menu-head">
                  <b>{user?.fullName ?? t('Signed-in user', 'مستخدم')}</b>
                  <span>{user?.email ?? ''}</span>
                </div>
                <button
                  className="user-menu-item"
                  type="button"
                  role="menuitem"
                  onClick={() => {
                    setMenuOpen(false);
                    changePassword.reset();
                    setPwForm({});
                    setPwOpen(true);
                  }}
                >
                  <KeyRound size={14} aria-hidden="true" />
                  {t('Change Password', 'تغيير كلمة المرور')}
                </button>
                <button
                  className="user-menu-item danger"
                  type="button"
                  role="menuitem"
                  onClick={logout}
                >
                  <LogOut size={14} aria-hidden="true" />
                  {t('Sign out', 'تسجيل الخروج')}
                </button>
              </div>
            )}
          </div>
        </div>
      </header>

      <Modal
        open={pwOpen}
        title={t('Change Password', 'تغيير كلمة المرور')}
        onClose={() => setPwOpen(false)}
        size="sm"
        loading={changePassword.loading}
        footer={<CancelButton onClose={() => setPwOpen(false)} labels={labels} />}
      >
        {changePassword.error && (
          <div className="err-box" style={{ marginBottom: 12 }}>{changePassword.error}</div>
        )}
        <Form
          schema={[
            {
              name: 'currentPassword',
              label: t('Current Password', 'كلمة المرور الحالية'),
              type: 'password',
              required: true,
              autoComplete: 'current-password',
            },
            {
              name: 'newPassword',
              label: t('New Password', 'كلمة المرور الجديدة'),
              type: 'password',
              required: true,
              autoComplete: 'new-password',
            },
          ]}
          values={pwForm}
          onChange={(k, v) => setPwForm((prev) => ({ ...prev, [k]: v }))}
          onSubmit={submitPassword}
          submitLabel={t('Update Password', 'تحديث كلمة المرور')}
          labels={labels}
        />
      </Modal>
    </>
  );
}
