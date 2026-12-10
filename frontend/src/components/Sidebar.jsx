import { useState } from 'react';
import { NavLink, useLocation } from 'react-router-dom';
import { ChevronDown, ChevronRight } from 'lucide-react';
import { Icon } from '../icons.jsx';
import { useCurrentUser, useUnreadCount } from '../hooks.js';
import { NAV_GROUPS, canAccessRoute } from '../lib/auth.js';
import FinoraLogo from './FinoraLogo.jsx';
import Modal, { CancelButton } from './Modal.jsx';

function readOpenGroups() {
  try {
    const raw = localStorage.getItem('finora-nav-groups');
    if (raw) return JSON.parse(raw);
  } catch {
    // Ignore parse error
  }
  return { business: true, operations: true, finance: true, insights: true, admin: true };
}

export default function Sidebar({ labels, mobileOpen = false, onCloseMobile }) {
  const t = labels.get;
  const location = useLocation();
  const user = useCurrentUser();
  const { count: unread } = useUnreadCount();
  const [helpOpen, setHelpOpen] = useState(false);
  const [openGroups, setOpenGroups] = useState(readOpenGroups);

  const activeSegment = location.pathname.replace(/^\//, '').split('/')[0];

  const toggleGroup = (key) => {
    setOpenGroups((prev) => {
      const next = { ...prev, [key]: prev[key] === false };
      try {
        localStorage.setItem('finora-nav-groups', JSON.stringify(next));
      } catch {
        // Ignore storage error
      }
      return next;
    });
  };

  const visibleGroups = NAV_GROUPS.map((group) => ({
    ...group,
    items: group.items.filter((item) => canAccessRoute(item.key, user)),
  })).filter((group) => group.items.length > 0);

  return (
    <>
      {mobileOpen && (
        <div
          className="sidebar-backdrop"
          onClick={onCloseMobile}
          aria-hidden="true"
        />
      )}
      <aside className={`sidebar ${mobileOpen ? 'open' : ''}`} aria-label={t('Main navigation', 'القائمة الرئيسية')}>
        <div className="brand">
          <NavLink to="/" onClick={onCloseMobile} className="brand-logo-wrap" aria-label="FINORA">
            <FinoraLogo variant="full" height={60} />
          </NavLink>
        </div>

        <nav>
          <div className="nav-group">
            <NavLink
              to="/"
              end
              onClick={onCloseMobile}
              className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
            >
              <Icon name="dashboard" />
              <span>{t('Dashboard', 'لوحة التحكم')}</span>
            </NavLink>
          </div>

          {visibleGroups.map((group) => {
            const hasActive = group.items.some((item) => item.key === activeSegment);
            const isOpen = hasActive || openGroups[group.key] !== false;
            return (
              <div className="nav-group" key={group.key}>
                <button
                  type="button"
                  className="nav-group-btn"
                  aria-expanded={isOpen}
                  onClick={() => toggleGroup(group.key)}
                >
                  <span>{t(group.title.en, group.title.ar)}</span>
                  {isOpen ? <ChevronDown size={13} aria-hidden="true" /> : <ChevronRight size={13} aria-hidden="true" />}
                </button>
                {isOpen && (
                  <div className="nav-group-items">
                    {group.items.map((item) => (
                      <NavLink
                        key={item.key}
                        to={`/${item.key}`}
                        onClick={onCloseMobile}
                        className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
                      >
                        <Icon name={item.key} />
                        <span>{t(item.en, item.ar)}</span>
                        {item.key === 'notifications' && unread > 0 && (
                          <span className="nav-badge">{unread > 99 ? '99+' : unread}</span>
                        )}
                      </NavLink>
                    ))}
                  </div>
                )}
              </div>
            );
          })}
        </nav>

        <div className="help-card">
          <div className="hd">{t('Need Help?', 'محتاج مساعدة؟')}</div>
          <div className="sub">
            {t('Quick shortcuts and system guidance.', 'اختصارات سريعة وإرشادات النظام.')}
          </div>
          <button
            className="btn primary sm"
            style={{ width: '100%', justifyContent: 'center' }}
            type="button"
            onClick={() => setHelpOpen(true)}
          >
            {t('Quick Guide', 'دليل سريع')}
          </button>
        </div>

        <div className="version">FINORA ERP · v1.0.0</div>
      </aside>

      <Modal
        open={helpOpen}
        title={t('FINORA Quick Guide', 'دليل FINORA السريع')}
        onClose={() => setHelpOpen(false)}
        size="sm"
        footer={<CancelButton onClose={() => setHelpOpen(false)} labels={labels} />}
      >
        <div className="drawer" style={{ marginBottom: 12 }}>
          <div className="total-row">
            <span>{t('Quick Search', 'البحث السريع')}</span>
            <b className="mono">Ctrl / Cmd + K</b>
          </div>
          <div className="total-row">
            <span>{t('Close Modal', 'إغلاق النافذة')}</span>
            <b className="mono">Esc</b>
          </div>
          <div className="total-row">
            <span>{t('Version', 'الإصدار')}</span>
            <b className="mono">1.0.0</b>
          </div>
        </div>
        <p className="muted" style={{ fontSize: 12, lineHeight: 1.6, margin: 0 }}>
          {t(
            'Use the top search bar to jump to any module, switch Light/Dark theme in the header, or open your profile menu to change password or sign out.',
            'استخدم شريط البحث للانتقال السريع إلى أي قسم، أو بدّل المظهر الفاتح والداكن من الشريط العلوي، أو افتح قائمة الملف الشخصي.',
          )}
        </p>
      </Modal>
    </>
  );
}
