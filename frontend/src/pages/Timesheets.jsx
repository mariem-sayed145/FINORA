import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import StatusPill from '../components/StatusPill.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDate } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const STATUS = {
  Draft: { cls: 'gray', en: 'Draft', ar: 'مسودة' },
  Submitted: { cls: 'amber', en: 'Submitted', ar: 'مُقدّم' },
  Approved: { cls: 'green', en: 'Approved', ar: 'معتمد' },
  Rejected: { cls: 'red', en: 'Rejected', ar: 'مرفوض' },
};

const FILTERS = ['All', 'Draft', 'Submitted', 'Approved', 'Rejected'];

function currentEmployeeId() {
  try {
    return JSON.parse(localStorage.getItem('finora_user') ?? 'null')?.employeeId ?? '';
  } catch {
    return '';
  }
}

export default function Timesheets({ labels }) {
  const t = labels.get;
  const [filter, setFilter] = useState('All');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | timesheet
  const [form, setForm] = useState({});

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter !== 'All') params.Status = filter;
      return api.get('/timesheets', { params });
    },
    [page, filter],
  );
  const meta = normalizePage(list.data);

  const employees = useAsync(() => api.get('/employees', { params: { PageNumber: 1, PageSize: 100, IsActive: true } }), []);
  const tasks = useAsync(() => api.get('/tasks', { params: { PageNumber: 1, PageSize: 100 } }), []);

  const employeeOptions = (normalizePage(employees.data).items ?? []).map((e) => ({
    value: e.id,
    label: `${e.employeeNumber} · ${e.fullName}`,
  }));

  const allTasks = normalizePage(tasks.data).items ?? [];
  const filteredTasks = form.employeeId
    ? allTasks.filter((task) => task.assigneeEmployeeId === form.employeeId)
    : allTasks;
  const taskOptions = filteredTasks.map((x) => ({
    value: x.id,
    label: `${x.title}${x.assignmentName ? ` · ${x.assignmentName}` : ''}`,
  }));

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/timesheets', body);
    return api.put(`/timesheets/${form.id}`, {
      workDate: body.workDate,
      hours: Number(body.hours),
      description: body.description?.trim() || null,
      version: form.version,
    });
  });

  async function submit(values) {
    try {
      await save.mutate({
        ...(modal === 'create'
          ? { employeeId: values.employeeId, taskItemId: values.taskItemId }
          : {}),
        workDate: values.workDate,
        hours: Number(values.hours),
        description: values.description?.trim() || null,
      });
      setModal(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function transition(item, action) {
    try {
      await api.post(`/timesheets/${item.id}/${action}`);
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const schema = [
    ...(modal === 'create'
      ? [
          { name: 'employeeId', label: t('Employee', 'الموظف'), type: 'select', options: employeeOptions, required: true },
          {
            name: 'taskItemId',
            label: t('Assigned Task', 'المهمة المسندة'),
            type: 'select',
            options: taskOptions,
            required: true,
            note: t(
              'Only tasks assigned to the selected employee can be logged.',
              'يمكن تسجيل الساعات للمهام المسندة إلى الموظف المحدد فقط.',
            ),
          },
        ]
      : []),
    { name: 'workDate', label: t('Work Date', 'تاريخ العمل'), type: 'date', required: true },
    { name: 'hours', label: t('Hours', 'الساعات'), type: 'number', min: 0.5, max: 24, step: 0.5, required: true },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea' },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Timesheets', 'سجلات الساعات')}</h1>
          <div className="page-sub">
            {t('Hours logged per task and approval workflow.', 'الساعات المسجلة لكل مهمة ودورة اعتمادها.')}
          </div>
        </div>
        <div className="head-actions">
          <button
            className="btn primary"
            onClick={() => {
              save.reset();
              setForm({ employeeId: currentEmployeeId() });
              setModal('create');
            }}
          >
            + {t('Log Hours', 'تسجيل ساعات')}
          </button>
        </div>
      </div>

      <div className="chips">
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

      <div className="card">
        <DataTable
          columns={[
            { key: 'taskTitle', header: t('Task', 'المهمة') },
            { key: 'assignmentName', header: t('Assignment', 'التكليف'), render: (r) => r.assignmentName ?? '—' },
            { key: 'employeeName', header: t('Employee', 'الموظف') },
            { key: 'workDate', header: t('Date', 'التاريخ'), render: (r) => toHumanDate(r.workDate) },
            { key: 'hours', header: t('Hours', 'الساعات'), align: 'end' },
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
                    <>
                      <button className="btn sm" onClick={() => { save.reset(); setForm(r); setModal(r); }}>
                        {t('Edit', 'تعديل')}
                      </button>
                      <button className="btn sm" onClick={() => transition(r, 'submit')}>
                        {t('Submit', 'تقديم')}
                      </button>
                    </>
                  )}
                  {r.status === 'Submitted' && (
                    <>
                      <button className="btn sm" onClick={() => transition(r, 'approve')}>
                        ✓ {t('Approve', 'اعتماد')}
                      </button>
                      <button className="btn sm danger" onClick={() => transition(r, 'reject')}>
                        ✗ {t('Reject', 'رفض')}
                      </button>
                    </>
                  )}
                </div>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No timesheet entries found.', 'لا توجد سجلات ساعات.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('Log Hours', 'تسجيل ساعات') : t('Edit Timesheet', 'تعديل سجل الساعات')}
        onClose={() => setModal(null)}
        size="sm"
        loading={save.loading}
        footer={<CancelButton onClose={() => setModal(null)} labels={labels} />}
      >
        {save.error && <div className="err-box" style={{ marginBottom: 12 }}>{save.error}</div>}
        <Form
          schema={schema}
          values={form}
          onChange={(k, v) =>
            setForm((f) => ({
              ...f,
              [k]: v,
              ...(k === 'employeeId' ? { taskItemId: '' } : {}),
            }))
          }
          onSubmit={submit}
          submitLabel={t('Save', 'حفظ')}
          labels={labels}
        />
      </Modal>
    </>
  );
}
