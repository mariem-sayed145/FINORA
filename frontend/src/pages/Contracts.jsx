import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import StatusPill from '../components/StatusPill.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDate, toHumanDateTime, toCurrency } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const STATUS = {
  Draft: { cls: 'gray', en: 'Draft', ar: 'مسودة' },
  Active: { cls: 'green', en: 'Active', ar: 'ساري' },
  Suspended: { cls: 'amber', en: 'Suspended', ar: 'معلّق' },
  Completed: { cls: 'blue', en: 'Completed', ar: 'مكتمل' },
  Terminated: { cls: 'red', en: 'Terminated', ar: 'منتهي' },
  Cancelled: { cls: 'gray', en: 'Cancelled', ar: 'ملغي' },
  Expired: { cls: 'gray', en: 'Expired', ar: 'منتهي الصلاحية' },
};

const FILTERS = ['All', 'Draft', 'Active', 'Suspended', 'Completed', 'Terminated'];

export default function Contracts({ labels }) {
  const t = labels.get;
  const navigate = useNavigate();
  const [filter, setFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | contract
  const [form, setForm] = useState({});
  const [action, setAction] = useState(null); // { contract, kind }
  const [reason, setReason] = useState('');
  const [historyTarget, setHistoryTarget] = useState(null);

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter !== 'All') params.Status = filter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/contracts', { params });
    },
    [filter, search, page],
  );
  const clients = useAsync(() => api.get('/clients', { params: { PageSize: 100 } }), []);
  const history = useAsync(
    () => (historyTarget ? api.get(`/contracts/${historyTarget.id}/history`, { params: { PageSize: 50 } }) : Promise.resolve(null)),
    [historyTarget?.id],
  );
  const meta = normalizePage(list.data);

  const clientOptions = (normalizePage(clients.data).items ?? []).map((c) => ({
    value: c.id,
    label: c.name ?? c.identifier,
  }));

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/contracts', body);
    return api.put(`/contracts/${form.id}`, { ...body, version: form.version });
  });

  const transition = useMutation(async ({ contract, kind }) => {
    if (kind === 'activate') {
      return api.post(`/contracts/${contract.id}/activate`, { version: contract.version });
    }
    if (kind === 'terminate') {
      return api.post(`/contracts/${contract.id}/terminate`, {
        reason: reason.trim(),
        version: contract.version,
      });
    }
    return api.post(`/contracts/${contract.id}/${kind}`, {
      version: contract.version,
      reason: reason.trim() || null,
    });
  });

  async function submit(values) {
    const val = values.value === '' || values.value === null || values.value === undefined
      ? null
      : Number(values.value);
    try {
      if (modal === 'create') {
        await save.mutate({
          clientId: values.clientId,
          title: values.title?.trim(),
          startDate: values.startDate,
          endDate: values.endDate || null,
          value: val,
          terms: values.terms?.trim() || null,
        });
      } else {
        await save.mutate({
          title: values.title?.trim(),
          startDate: values.startDate,
          endDate: values.endDate || null,
          value: val,
          terms: values.terms?.trim() || null,
        });
      }
      setModal(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function runAction() {
    if (!action) return;
    if (action.kind === 'terminate' && !reason.trim()) {
      notifyError(t('A termination reason is required.', 'يلزم سبب الإنهاء.'));
      return;
    }
    try {
      await transition.mutate(action);
      setAction(null);
      setReason('');
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const schema = [
    ...(modal === 'create'
      ? [{ name: 'clientId', label: t('Client', 'العميل'), type: 'select', options: clientOptions, required: true }]
      : []),
    { name: 'title', label: t('Title', 'العنوان'), required: true, maxLength: 200 },
    { name: 'startDate', label: t('Start Date', 'تاريخ البداية'), type: 'date', required: true },
    { name: 'endDate', label: t('End Date', 'تاريخ النهاية'), type: 'date' },
    { name: 'value', label: t('Value', 'القيمة'), type: 'number', min: 0, step: 0.01 },
    { name: 'terms', label: t('Terms', 'الشروط'), type: 'textarea', maxLength: 4000 },
  ];

  const actionMeta = {
    activate: {
      title: t('Activate Contract', 'تفعيل العقد'),
      msg: t('The contract becomes billable to the client. At least one service must be attached.', 'يصبح العقد قابلاً للفوترة. يجب ربط خدمة واحدة على الأقل قبل التفعيل.'),
      label: t('Activate', 'تفعيل'),
    },
    suspend: {
      title: t('Suspend Contract', 'تعليق العقد'),
      msg: t('Services are paused until resumed.', 'تتوقف الخدمات حتى الاستئناف.'),
      label: t('Suspend', 'تعليق'),
    },
    resume: {
      title: t('Resume Contract', 'استئناف العقد'),
      msg: t('Suspended services continue.', 'تستأنف الخدمات المعلقة.'),
      label: t('Resume', 'استئناف'),
    },
    complete: {
      title: t('Complete Contract', 'إكمال العقد'),
      msg: t('Marks the contract finished; no further billing.', 'يُعلَّم العقد منتهياً؛ لا فوترة إضافية.'),
      label: t('Complete', 'إكمال'),
    },
    terminate: {
      title: t('Terminate Contract', 'إنهاء العقد'),
      msg: t('A termination reason is required.', 'يلزم سبب الإنهاء.'),
      label: t('Terminate', 'إنهاء'),
    },
  };

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Contracts', 'العقود')}</h1>
          <div className="page-sub">{t('Client contracts and lifecycle.', 'عقود العملاء ودورة الحياة.')}</div>
        </div>
        <div className="head-actions">
          <button className="btn primary" onClick={() => { save.reset(); setForm({}); setModal('create'); }}>
            + {t('New Contract', 'عقد جديد')}
          </button>
        </div>
      </div>

      <div className="filters">
        <div className="chips" style={{ marginBottom: 0 }}>
          {FILTERS.map((f) => (
            <button
              key={f}
              className={`chip ${filter === f ? 'on' : ''}`}
              onClick={() => { setFilter(f); setPage(1); }}
            >
              {f === 'All' ? t('All', 'الكل') : t(STATUS[f].en, STATUS[f].ar)}
            </button>
          ))}
        </div>
        <input
          type="search"
          value={search}
          onChange={(e) => { setSearch(e.target.value); setPage(1); }}
          placeholder={t('Search contract # or title…', 'ابحث برقم العقد أو العنوان…')}
          aria-label={t('Search contracts', 'بحث العقود')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'contractNumber', header: t('Contract #', 'رقم العقد'), className: 'mono' },
            { key: 'title', header: t('Title', 'العنوان') },
            {
              key: 'clientId',
              header: t('Client', 'العميل'),
              render: (r) => clientOptions.find((c) => c.value === r.clientId)?.label ?? r.clientId,
            },
            { key: 'startDate', header: t('Start', 'البداية'), render: (r) => toHumanDate(r.startDate) },
            { key: 'endDate', header: t('End', 'النهاية'), render: (r) => toHumanDate(r.endDate) },
            { key: 'value', header: t('Value', 'القيمة'), align: 'end', render: (r) => toCurrency(r.value) },
            {
              key: 'services',
              header: t('Services', 'الخدمات'),
              align: 'end',
              render: (r) => (
                <button
                  className="btn sm ghost"
                  onClick={() => navigate(`/contracted-services?contractId=${r.id}`)}
                  title={t('Manage contracted services', 'إدارة الخدمات المتعاقد عليها')}
                >
                  {r.services?.length ?? 0}
                </button>
              ),
            },
            {
              key: 'status',
              header: t('Status', 'الحالة'),
              render: (r) => <StatusPill value={r.status} map={STATUS} labels={labels} />,
            },
            {
              key: 'actions',
              header: '',
              align: 'end',
              render: (r) => (
                <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                  {r.status === 'Draft' && (
                    <button className="btn sm" onClick={() => { setReason(''); setAction({ contract: r, kind: 'activate' }); }}>
                      {t('Activate', 'تفعيل')}
                    </button>
                  )}
                  {r.status === 'Active' && (
                    <>
                      <button className="btn sm" onClick={() => { setReason(''); setAction({ contract: r, kind: 'suspend' }); }}>
                        {t('Suspend', 'تعليق')}
                      </button>
                      <button className="btn sm" onClick={() => { setReason(''); setAction({ contract: r, kind: 'complete' }); }}>
                        {t('Complete', 'إكمال')}
                      </button>
                    </>
                  )}
                  {r.status === 'Suspended' && (
                    <button className="btn sm" onClick={() => { setReason(''); setAction({ contract: r, kind: 'resume' }); }}>
                      {t('Resume', 'استئناف')}
                    </button>
                  )}
                  {(r.status === 'Active' || r.status === 'Suspended') && (
                    <button className="btn sm danger" onClick={() => { setReason(''); setAction({ contract: r, kind: 'terminate' }); }}>
                      {t('Terminate', 'إنهاء')}
                    </button>
                  )}
                  {r.status === 'Draft' && (
                    <button className="btn sm" onClick={() => { save.reset(); setForm({ ...r, endDate: r.endDate ?? '' }); setModal(r); }}>
                      {t('Edit', 'تعديل')}
                    </button>
                  )}
                  <button className="btn sm ghost" onClick={() => setHistoryTarget(r)}>
                    {t('History', 'السجل')}
                  </button>
                </div>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No contracts found.', 'لا توجد عقود.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Contract', 'عقد جديد') : t('Edit Contract', 'تعديل عقد')}
        onClose={() => setModal(null)}
        size="md"
        loading={save.loading}
        footer={<CancelButton onClose={() => setModal(null)} labels={labels} />}
      >
        {save.error && <div className="err-box" style={{ marginBottom: 12 }}>{save.error}</div>}
        <Form
          schema={schema}
          values={form}
          onChange={(k, v) => setForm((f) => ({ ...f, [k]: v }))}
          onSubmit={submit}
          submitLabel={modal === 'create' ? t('Create Draft', 'إنشاء كمسودة') : t('Save', 'حفظ')}
          labels={labels}
        />
      </Modal>

      <Modal
        open={!!action}
        title={action ? actionMeta[action.kind].title : ''}
        onClose={() => setAction(null)}
        size="sm"
        loading={transition.loading}
        footer={
          <>
            <CancelButton onClose={() => setAction(null)} labels={labels} />
            <button
              className={action?.kind === 'terminate' ? 'btn danger' : 'btn primary'}
              onClick={runAction}
              disabled={transition.loading}
              type="button"
            >
              {action ? actionMeta[action.kind].label : ''}
            </button>
          </>
        }
      >
        {action && (
          <>
            <div className="note" style={{ marginBottom: action.kind !== 'activate' ? 12 : 0 }}>
              {actionMeta[action.kind].msg}
            </div>
            {action.kind !== 'activate' && (
              <div className="field" style={{ marginBottom: 0 }}>
                <label htmlFor="contract-action-reason">
                  {action.kind === 'terminate'
                    ? `${t('Termination reason', 'سبب الإنهاء')} *`
                    : t('Reason (optional)', 'السبب (اختياري)')}
                </label>
                <textarea
                  id="contract-action-reason"
                  value={reason}
                  maxLength={1000}
                  onChange={(e) => setReason(e.target.value)}
                />
              </div>
            )}
          </>
        )}
      </Modal>

      <Modal
        open={!!historyTarget}
        title={`${t('Contract History', 'سجل العقد')} · ${historyTarget?.contractNumber ?? ''}`}
        onClose={() => setHistoryTarget(null)}
        size="lg"
        footer={<CancelButton onClose={() => setHistoryTarget(null)} labels={labels} />}
      >
        <DataTable
          columns={[
            { key: 'occurredAt', header: t('Date', 'التاريخ'), render: (r) => toHumanDateTime(r.occurredAt) },
            { key: 'action', header: t('Action', 'الإجراء'), render: (r) => <span className="pill blue">{r.action}</span> },
            { key: 'oldValues', header: t('Old Values', 'القيم السابقة'), render: (r) => r.oldValues ?? '—' },
            { key: 'newValues', header: t('New Values', 'القيم الجديدة'), render: (r) => r.newValues ?? '—' },
          ]}
          rows={normalizePage(history.data).items}
          loading={history.loading}
          error={history.error}
          emptyText={t('No history recorded.', 'لا يوجد سجل تغييرات.')}
        />
      </Modal>
    </>
  );
}
