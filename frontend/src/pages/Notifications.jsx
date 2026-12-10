import { useEffect } from 'react';
import { useSearchParams } from 'react-router-dom';
import api from '../api.js';
import { useAsync, useMutation, useRealtimeStatus } from '../hooks.js';
import Pagination from '../components/Pagination.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDateTime } from '../lib/http.js';
import { notifyError, notifySuccess } from '../lib/toast.js';

const TYPE_COLOR = {
  Invoice: '#2563EB',
  Payment: '#22C1D6',
  Task: '#3B82F6',
  Assignment: '#102D69',
  Contract: '#2EC4C9',
  Timesheet: '#0EA5E9',
  Expense: '#D97706',
  Report: '#059669',
  Ai: '#2563EB',
  System: '#718096',
  Document: '#22C1D6',
  default: '#718096',
};

const FILTER_OPTIONS = [
  'all',
  'unread',
  'Invoice',
  'Payment',
  'Task',
  'Assignment',
  'Expense',
  'System',
];

function statusTone(status) {
  if (status === 'connected') return { color: 'var(--green)', labelEn: 'Live connected', labelAr: 'متصل مباشرة' };
  if (status === 'connecting' || status === 'reconnecting') {
    return { color: 'var(--amber)', labelEn: 'Reconnecting…', labelAr: 'جارٍ إعادة الاتصال…' };
  }
  if (status === 'error') return { color: 'var(--danger)', labelEn: 'Connection error', labelAr: 'خطأ في الاتصال' };
  return { color: 'var(--muted)', labelEn: 'Disconnected', labelAr: 'غير متصل' };
}

export default function Notifications({ labels }) {
  const t = labels.get;
  const [searchParams, setSearchParams] = useSearchParams();
  const page = Math.max(1, Number(searchParams.get('page') ?? 1) || 1);
  const filter = searchParams.get('filter') ?? 'all';
  const realtime = useRealtimeStatus();

  const updateParams = (next) => {
    const merged = new URLSearchParams(searchParams);
    for (const [k, v] of Object.entries(next)) {
      if (v === null || v === undefined || v === '' || (k === 'page' && Number(v) <= 1) || (k === 'filter' && v === 'all')) {
        merged.delete(k);
      } else {
        merged.set(k, String(v));
      }
    }
    setSearchParams(merged, { replace: true });
  };

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter === 'unread') params.IsRead = false;
      else if (filter !== 'all') params.Type = filter;
      return api.get('/notifications', { params });
    },
    [page, filter],
  );
  const unread = useAsync(() => api.get('/notifications/unread-count'), []);
  const meta = normalizePage(list.data);

  const markAll = useMutation(() => api.post('/notifications/read-all', {}));

  const broadcastChange = () =>
    window.dispatchEvent(new CustomEvent('notifications:changed'));

  const reloadList = list.reload;
  const reloadUnread = unread.reload;

  useEffect(() => {
    const onLive = () => {
      reloadList();
      reloadUnread();
    };
    window.addEventListener('notifications:received', onLive);
    return () => window.removeEventListener('notifications:received', onLive);
  }, [reloadList, reloadUnread]);

  async function markRead(item) {
    if (item.isRead) return;
    try {
      await api.post(`/notifications/${item.id}/read`);
      list.reload();
      unread.reload();
      broadcastChange();
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function readAll() {
    try {
      await markAll.mutate();
      notifySuccess(t('All notifications marked as read.', 'تم تعليم جميع الإشعارات كمقروءة.'));
      list.reload();
      unread.reload();
      broadcastChange();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const conn = statusTone(realtime.status);

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Notifications', 'الإشعارات')}</h1>
          <div className="page-sub">
            {t('Business events delivered in real time via SignalR and persisted in your inbox.', 'أحداث العمل التي تصل مباشرة وتُحفظ في صندوقك.')}
          </div>
        </div>
        <div className="head-actions">
          <button
            className="btn ghost"
            onClick={() => {
              list.reload();
              unread.reload();
            }}
          >
            {t('Refresh', 'تحديث')}
          </button>
          <button
            className="btn primary"
            disabled={markAll.loading || (unread.data?.unreadCount ?? 0) === 0}
            onClick={readAll}
          >
            {t('Mark all as read', 'تعليم الكل كمقروء')}
          </button>
        </div>
      </div>

      <div className="grid g43">
        <div className="card">
          <div className="chips" role="tablist" aria-label={t('Notification filters', 'فلاتر الإشعارات')}>
            {FILTER_OPTIONS.map((f) => (
              <button
                key={f}
                role="tab"
                aria-selected={filter === f}
                className={`chip ${filter === f ? 'on' : ''}`}
                onClick={() => updateParams({ filter: f, page: 1 })}
              >
                {f === 'all' ? t('All', 'الكل') : f === 'unread' ? t('Unread', 'غير مقروء') : f}
              </button>
            ))}
          </div>

          {list.loading && <div className="skeleton" style={{ height: 180 }} />}
          {list.error && (
            <div className="err-box">
              {list.error}
              <button className="btn ghost" style={{ marginInlineStart: 10 }} onClick={list.reload}>
                {t('Retry', 'إعادة المحاولة')}
              </button>
            </div>
          )}

          {!list.loading && !list.error && (
            <div className="list" style={{ gap: 0 }}>
              {meta.items.length === 0 && (
                <div className="empty">{t('No notifications match this filter.', 'لا توجد إشعارات مطابقة لهذا الفلتر.')}</div>
              )}
              {meta.items.map((n) => (
                <div
                  key={n.id}
                  className="list-item"
                  style={{
                    padding: '13px 0',
                    borderBottom: '1px solid var(--border-subtle)',
                    opacity: n.isRead ? 0.72 : 1,
                    alignItems: 'flex-start',
                  }}
                >
                  <span
                    className="dotc"
                    style={{
                      marginTop: 5,
                      background: TYPE_COLOR[n.type] ?? TYPE_COLOR.default,
                    }}
                  />
                  <div style={{ flex: 1, minWidth: 0 }}>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                      <b>{n.title}</b>
                      <span className="tag muted">{n.type}</span>
                      {!n.isRead && (
                        <span className="pill amber">
                          {t('New', 'جديد')}
                        </span>
                      )}
                    </div>
                    <span className="meta" style={{ display: 'block', marginTop: 3 }}>
                      {n.message}
                    </span>
                    <div className="muted" style={{ fontSize: 10, marginTop: 5, display: 'flex', gap: 12, flexWrap: 'wrap' }}>
                      <span>{toHumanDateTime(n.createdAt)}</span>
                      {n.relatedEntityType && (
                        <span>
                          {n.relatedEntityType}
                          {n.relatedEntityId ? ` · ${String(n.relatedEntityId).slice(0, 8)}` : ''}
                        </span>
                      )}
                      {n.readAt && <span>{t('Read', 'قُرئ')}: {toHumanDateTime(n.readAt)}</span>}
                    </div>
                  </div>
                  {!n.isRead && (
                    <button
                      type="button"
                      className="btn ghost"
                      style={{ padding: '4px 10px', fontSize: 11, flexShrink: 0 }}
                      onClick={() => markRead(n)}
                    >
                      {t('Mark read', 'تحديد كمقروء')}
                    </button>
                  )}
                </div>
              ))}
            </div>
          )}

          <Pagination
            meta={meta}
            page={page}
            onPage={(nextPage) => updateParams({ page: nextPage })}
            labels={labels}
          />
        </div>

        <div>
          <div className="card mb">
            <div className="card-h">
              <div className="card-t">{t('Live Connection', 'الاتصال المباشر')}</div>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: 11, color: conn.color }}>
                <span style={{ width: 8, height: 8, borderRadius: '50%', background: conn.color }} />
                {t(conn.labelEn, conn.labelAr)}
              </span>
            </div>
            <p className="muted" style={{ fontSize: 11, lineHeight: 1.7, margin: '0 0 12px' }}>
              {t(
                'Notifications are stored on commit and pushed over SignalR (/hubs/notifications). Reconnecting automatically syncs missed unread items.',
                'تُحفظ الإشعارات عند إتمام المعاملة وتُرسل مباشرة عبر SignalR، وتُستعاد الإشعارات الفائتة تلقائياً عند إعادة الاتصال.',
              )}
            </p>
            {realtime.lastError && (
              <div className="err-box" style={{ marginBottom: 10, fontSize: 11 }}>
                {realtime.lastError}
              </div>
            )}
            <button
              type="button"
              className="btn ghost"
              onClick={() => realtime.reconnect()}
              disabled={realtime.status === 'connecting' || realtime.status === 'reconnecting'}
            >
              {t('Reconnect hub', 'إعادة الاتصال')}
            </button>
          </div>
          <div className="card">
            <div className="card-h">
              <div className="card-t">{t('Unread count', 'عدد غير المقروء')}</div>
            </div>
            <div className="kpi-val" style={{ color: 'var(--accent2)' }}>
              {unread.data?.unreadCount ?? '—'}
            </div>
          </div>
        </div>
      </div>
    </>
  );
}
