import { useState } from 'react';
import api from '../api.js';
import { useAsync } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDateTime } from '../lib/http.js';

export default function AuditLogs({ labels }) {
  const t = labels.get;
  const [page, setPage] = useState(1);
  const [entityType, setEntityType] = useState('');
  const [action, setAction] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [detail, setDetail] = useState(null);

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 15 };
      if (entityType.trim()) params.EntityType = entityType.trim();
      if (action.trim()) params.Action = action.trim();
      if (from) params.From = from;
      if (to) params.To = to;
      return api.get('/audit-logs', { params });
    },
    [page, entityType, action, from, to],
  );
  const meta = normalizePage(list.data);

  async function openDetail(item) {
    try {
      const data = await api.get(`/audit-logs/${item.id}`);
      setDetail(data);
    } catch (err) {
      setDetail({ ...item, _error: err.message });
    }
  }

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Audit Logs', 'سجلات التدقيق')}</h1>
          <div className="page-sub">{t('Who changed what, and when.', 'من غيّر ماذا، ومتى.')}</div>
        </div>
      </div>

      <div className="filters">
        <input
          type="search"
          value={entityType}
          onChange={(e) => { setEntityType(e.target.value); setPage(1); }}
          placeholder={t('Entity type (e.g. Invoice)…', 'نوع الكيان (مثل Invoice)…')}
          aria-label={t('Filter by entity type', 'تصفية حسب نوع الكيان')}
        />
        <input
          type="search"
          value={action}
          onChange={(e) => { setAction(e.target.value); setPage(1); }}
          placeholder={t('Action (e.g. Create)…', 'الإجراء (مثل Create)…')}
          aria-label={t('Filter by action', 'تصفية حسب الإجراء')}
        />
        <input
          type="date"
          value={from}
          onChange={(e) => { setFrom(e.target.value); setPage(1); }}
          aria-label={t('From date', 'من تاريخ')}
        />
        <input
          type="date"
          value={to}
          onChange={(e) => { setTo(e.target.value); setPage(1); }}
          aria-label={t('To date', 'إلى تاريخ')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'occurredAt', header: t('Time', 'الوقت'), render: (r) => toHumanDateTime(r.occurredAt), className: 'mono' },
            { key: 'actorId', header: t('User', 'المستخدم'), render: (r) => r.actorId ?? t('System', 'النظام'), className: 'mono' },
            { key: 'entityType', header: t('Entity', 'الكيان'), className: 'mono' },
            {
              key: 'action',
              header: t('Action', 'الإجراء'),
              render: (r) => <span className="pill blue">{r.action}</span>,
            },
            {
              key: 'actions',
              header: '',
              align: 'end',
              render: (r) => (
                <button className="btn sm" onClick={() => openDetail(r)}>
                  {t('Details', 'تفاصيل')}
                </button>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No audit entries found.', 'لا توجد سجلات تدقيق.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={!!detail}
        title={t('Audit Entry', 'سجل التدقيق')}
        onClose={() => setDetail(null)}
        size="md"
        footer={<CancelButton onClose={() => setDetail(null)} labels={labels} />}
      >
        {detail?._error ? (
          <div className="err-box">{detail._error}</div>
        ) : (
          <>
            <div className="drawer">
              <div className="total-row"><span>{t('Action', 'الإجراء')}</span><b>{detail?.action}</b></div>
              <div className="total-row"><span>{t('Entity', 'الكيان')}</span><b className="mono">{detail?.entityType} · {detail?.entityId ?? '—'}</b></div>
              <div className="total-row"><span>{t('Correlation', 'الارتباط')}</span><b className="mono muted">{detail?.correlationId ?? '—'}</b></div>
            </div>
            <div className="section-label">{t('Old Values', 'القيم السابقة')}</div>
            <pre className="mono muted" style={preStyle}>
              {formatJson(detail?.oldValues)}
            </pre>
            <div className="section-label">{t('New Values', 'القيم الجديدة')}</div>
            <pre className="mono" style={preStyle}>
              {formatJson(detail?.newValues)}
            </pre>
          </>
        )}
      </Modal>
    </>
  );
}

const preStyle = {
  whiteSpace: 'pre-wrap',
  wordBreak: 'break-word',
  fontSize: 11,
  background: 'var(--input-bg)',
  border: '1px solid var(--border)',
  borderRadius: 8,
  padding: 10,
  margin: 0,
};

function formatJson(value) {
  if (!value) return '—';
  if (typeof value === 'string') {
    try {
      return JSON.stringify(JSON.parse(value), null, 2);
    } catch {
      return value;
    }
  }
  return JSON.stringify(value, null, 2);
}
