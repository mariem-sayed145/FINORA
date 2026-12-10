import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import StatusPill from '../components/StatusPill.jsx';
import ConfirmDialog from '../components/ConfirmDialog.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDate } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const STATUS = {
  Planned: { cls: 'gray', en: 'Planned', ar: 'مخطط' },
  InProgress: { cls: 'blue', en: 'In progress', ar: 'قيد التنفيذ' },
  OnHold: { cls: 'amber', en: 'On hold', ar: 'متوقف مؤقتًا' },
  Completed: { cls: 'green', en: 'Completed', ar: 'مكتمل' },
  Cancelled: { cls: 'gray', en: 'Cancelled', ar: 'ملغي' },
};

const FILTERS = ['All', 'Planned', 'InProgress', 'OnHold', 'Completed', 'Cancelled'];

export default function Assignments({ labels }) {
  const t = labels.get;
  const [filter, setFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(false);
  const [form, setForm] = useState({});
  const [confirm, setConfirm] = useState(null);
  const [managerTarget, setManagerTarget] = useState(null);
  const [managerId, setManagerId] = useState('');
  const [progressTarget, setProgressTarget] = useState(null);

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 12 };
      if (filter !== 'All') params.Status = filter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/assignments', { params });
    },
    [page, filter, search],
  );
  const contracts = useAsync(() => api.get('/contracts', { params: { PageNumber: 1, PageSize: 100, Status: 'Active' } }), []);
  const employees = useAsync(() => api.get('/employees', { params: { PageNumber: 1, PageSize: 100, IsActive: true } }), []);
  const services = useAsync(
    () => (form.contractId ? api.get(`/contracts/${form.contractId}/services`) : Promise.resolve([])),
    [form.contractId],
  );
  const progress = useAsync(
    () => (progressTarget ? api.get(`/assignments/${progressTarget.id}/progress`) : Promise.resolve(null)),
    [progressTarget?.id],
  );

  const meta = normalizePage(list.data);
  const contractOptions = (normalizePage(contracts.data).items ?? []).map((contract) => ({
    value: contract.id,
    label: `${contract.contractNumber} · ${contract.title}`,
  }));
  const employeeOptions = (normalizePage(employees.data).items ?? []).map((employee) => ({
    value: employee.id,
    label: employee.fullName ?? employee.email,
  }));
  const serviceOptions = (Array.isArray(services.data) ? services.data : [])
    .filter((service) => service.status === 'Pending' || service.status === 'InProgress')
    .map((service) => ({ value: service.id, label: service.serviceName }));

  const create = useMutation((body) => api.post('/assignments', body));
  const transition = useMutation(({ assignment, action }) =>
    api.post(`/assignments/${assignment.id}/${action}`, { version: assignment.version }),
  );
  const assignManager = useMutation(() =>
    api.post(`/assignments/${managerTarget.id}/assign-manager`, {
      managerId,
      version: managerTarget.version,
    }),
  );

  async function submit(values) {
    try {
      await create.mutate({
        name: values.name?.trim(),
        contractId: values.contractId,
        contractServiceId: values.contractServiceId,
        managerId: values.managerId || null,
        startDate: values.startDate || null,
        dueDate: values.dueDate || null,
        description: values.description?.trim() || null,
      });
      setModal(false);
      setForm({});
      list.reload();
    } catch {
      // The modal displays the mutation error.
    }
  }

  async function runTransition() {
    try {
      await transition.mutate(confirm);
      setConfirm(null);
      list.reload();
    } catch (error) {
      notifyError(error.message);
    }
  }

  async function submitManager(e) {
    e.preventDefault();
    if (!managerId) return;
    try {
      await assignManager.mutate();
      setManagerTarget(null);
      list.reload();
    } catch {
      // Displayed inside modal.
    }
  }

  const schema = [
    { name: 'name', label: t('Assignment name', 'اسم التكليف'), required: true },
    { name: 'contractId', label: t('Active contract', 'العقد النشط'), type: 'select', options: contractOptions, required: true },
    {
      name: 'contractServiceId',
      label: t('Contracted service', 'الخدمة المتعاقد عليها'),
      type: 'select',
      options: serviceOptions,
      required: true,
      note: t('Choose a contract first to load its services.', 'اختر العقد أولًا لعرض خدماته.'),
    },
    { name: 'managerId', label: t('Manager', 'المسؤول'), type: 'select', options: employeeOptions },
    { name: 'startDate', label: t('Start date', 'تاريخ البداية'), type: 'date' },
    { name: 'dueDate', label: t('Due date', 'تاريخ الاستحقاق'), type: 'date' },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea' },
  ];

  const actionLabel = {
    hold: t('Hold assignment?', 'إيقاف التكليف مؤقتًا؟'),
    resume: t('Resume assignment?', 'استئناف التكليف؟'),
    cancel: t('Cancel assignment?', 'إلغاء التكليف؟'),
    complete: t('Complete assignment?', 'إكمال التكليف؟'),
  };

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Assignments', 'التكليفات')}</h1>
          <div className="page-sub">{t('Connect contracted services to delivery teams and track execution.', 'اربط الخدمات المتعاقد عليها بفرق التنفيذ وتابع تقدمها.')}</div>
        </div>
        <div className="head-actions">
          <button className="btn primary" onClick={() => { create.reset(); setForm({}); setModal(true); }}>
            + {t('New Assignment', 'تكليف جديد')}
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
          placeholder={t('Search assignments…', 'ابحث في التكليفات…')}
          aria-label={t('Search assignments', 'بحث التكليفات')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'name', header: t('Assignment', 'التكليف') },
            { key: 'contractNumber', header: t('Contract', 'العقد'), render: (row) => row.contractNumber ?? row.contractTitle ?? '—' },
            { key: 'managerName', header: t('Manager', 'المسؤول'), render: (row) => row.managerName ?? '—' },
            {
              key: 'progress',
              header: t('Tasks', 'المهام'),
              align: 'end',
              render: (row) => (
                <button className="btn sm ghost" onClick={() => setProgressTarget(row)}>
                  {row.completedTasks ?? 0} / {row.totalTasks ?? 0}
                </button>
              ),
            },
            { key: 'startDate', header: t('Start', 'البداية'), render: (row) => toHumanDate(row.startDate) },
            { key: 'dueDate', header: t('Due', 'الاستحقاق'), render: (row) => toHumanDate(row.dueDate) },
            { key: 'status', header: t('Status', 'الحالة'), render: (row) => <StatusPill value={row.status} map={STATUS} labels={labels} /> },
            {
              key: 'actions',
              header: '',
              align: 'end',
              render: (row) => (
                <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                  {['Planned', 'InProgress', 'OnHold'].includes(row.status) && (
                    <button
                      className="btn sm"
                      onClick={() => {
                        assignManager.reset();
                        setManagerId(row.managerId ?? '');
                        setManagerTarget(row);
                      }}
                    >
                      {t('Manager', 'المسؤول')}
                    </button>
                  )}
                  {row.status === 'InProgress' && (
                    <button className="btn sm" onClick={() => setConfirm({ assignment: row, action: 'hold' })}>{t('Hold', 'إيقاف')}</button>
                  )}
                  {row.status === 'OnHold' && (
                    <button className="btn sm" onClick={() => setConfirm({ assignment: row, action: 'resume' })}>{t('Resume', 'استئناف')}</button>
                  )}
                  {['Planned', 'InProgress', 'OnHold'].includes(row.status) && (
                    <button className="btn sm" onClick={() => setConfirm({ assignment: row, action: 'complete' })}>{t('Complete', 'إكمال')}</button>
                  )}
                  {['Planned', 'InProgress', 'OnHold'].includes(row.status) && (
                    <button className="btn sm danger" onClick={() => setConfirm({ assignment: row, action: 'cancel' })}>{t('Cancel', 'إلغاء')}</button>
                  )}
                </div>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No assignments found.', 'لا توجد تكليفات.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={modal}
        title={t('Create Assignment', 'إنشاء تكليف')}
        onClose={() => setModal(false)}
        loading={create.loading}
        footer={<CancelButton onClose={() => setModal(false)} labels={labels} />}
      >
        {create.error && <div className="err-box" style={{ marginBottom: 12 }}>{create.error}</div>}
        {contracts.error && <div className="err-box" style={{ marginBottom: 12 }}>{contracts.error}</div>}
        <Form
          schema={schema}
          values={form}
          onChange={(key, value) =>
            setForm((current) => ({
              ...current,
              [key]: value,
              ...(key === 'contractId' ? { contractServiceId: '' } : {}),
            }))
          }
          onSubmit={submit}
          submitLabel={t('Create Assignment', 'إنشاء التكليف')}
          labels={labels}
        />
      </Modal>

      <Modal
        open={!!managerTarget}
        title={`${t('Assign Manager', 'تعيين المسؤول')} · ${managerTarget?.name ?? ''}`}
        onClose={() => setManagerTarget(null)}
        size="sm"
        loading={assignManager.loading}
        footer={
          <>
            <CancelButton onClose={() => setManagerTarget(null)} labels={labels} />
            <button
              className="btn primary"
              type="button"
              disabled={!managerId || assignManager.loading}
              onClick={submitManager}
            >
              {t('Assign', 'تعيين')}
            </button>
          </>
        }
      >
        {assignManager.error && <div className="err-box" style={{ marginBottom: 12 }}>{assignManager.error}</div>}
        <div className="field" style={{ marginBottom: 0 }}>
          <label htmlFor="assign-manager-select">{t('Manager', 'المسؤول')} *</label>
          <select id="assign-manager-select" value={managerId} onChange={(e) => setManagerId(e.target.value)}>
            <option value="">{t('Select…', 'اختر…')}</option>
            {employeeOptions.map((o) => (
              <option key={o.value} value={o.value}>{o.label}</option>
            ))}
          </select>
        </div>
      </Modal>

      <Modal
        open={!!progressTarget}
        title={`${t('Assignment Progress', 'تقدم التكليف')} · ${progressTarget?.name ?? ''}`}
        onClose={() => setProgressTarget(null)}
        size="sm"
        footer={<CancelButton onClose={() => setProgressTarget(null)} labels={labels} />}
      >
        {progress.loading && <div className="skeleton" style={{ height: 100 }} />}
        {progress.error && <div className="err-box">{progress.error}</div>}
        {progress.data && (
          <div className="drawer">
            <div className="total-row"><span>{t('Status', 'الحالة')}</span><b>{progress.data.status}</b></div>
            <div className="total-row"><span>{t('Total Tasks', 'إجمالي المهام')}</span><b>{progress.data.totalTasks}</b></div>
            <div className="total-row"><span>{t('Completed Tasks', 'المهام المكتملة')}</span><b>{progress.data.completedTasks}</b></div>
            <div className="total-row"><span>{t('Remaining Tasks', 'المهام المتبقية')}</span><b>{progress.data.remainingTasks}</b></div>
            <div className="total-row big"><span>{t('Progress', 'نسبة الإنجاز')}</span><b>{Number(progress.data.progressPercentage ?? 0).toFixed(0)}%</b></div>
          </div>
        )}
      </Modal>

      <ConfirmDialog
        open={!!confirm}
        title={confirm ? actionLabel[confirm.action] : ''}
        message={t('This change follows the assignment lifecycle rules and will be recorded with the current version.', 'سيخضع التغيير لقواعد دورة حياة التكليف وسيُحفظ بالإصدار الحالي.')}
        confirmLabel={
          confirm
            ? confirm.action === 'cancel'
              ? t('Cancel assignment', 'إلغاء التكليف')
              : confirm.action === 'complete'
                ? t('Complete', 'إكمال')
                : confirm.action === 'hold'
                  ? t('Hold', 'إيقاف')
                  : t('Resume', 'استئناف')
            : ''
        }
        danger={confirm?.action === 'cancel'}
        labels={labels}
        loading={transition.loading}
        onClose={() => setConfirm(null)}
        onConfirm={runTransition}
      />
    </>
  );
}
