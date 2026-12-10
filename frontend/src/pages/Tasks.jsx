import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDate, toHumanDateTime } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const STATUS = {
  ToDo: { cls: 'gray', en: 'To Do', ar: 'للقيام' },
  InProgress: { cls: 'blue', en: 'In Progress', ar: 'قيد التنفيذ' },
  Blocked: { cls: 'red', en: 'Blocked', ar: 'محظورة' },
  Completed: { cls: 'green', en: 'Completed', ar: 'تمت' },
  Cancelled: { cls: 'gray', en: 'Cancelled', ar: 'ملغاة' },
};

const PRIORITY = {
  Low: { cls: 'blue', en: 'Low', ar: 'منخفضة' },
  Medium: { cls: 'amber', en: 'Medium', ar: 'متوسطة' },
  High: { cls: 'red', en: 'High', ar: 'عالية' },
  Urgent: { cls: 'red', en: 'Urgent', ar: 'عاجلة' },
  Critical: { cls: 'red', en: 'Critical', ar: 'حرجة' },
};

export default function Tasks({ labels }) {
  const t = labels.get;
  const [view, setView] = useState('list'); // list | board | workload
  const [statusFilter, setStatusFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | task
  const [form, setForm] = useState({});
  const [historyTask, setHistoryTask] = useState(null);

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: view === 'board' ? 50 : 12 };
      if (view === 'list' && statusFilter !== 'All') params.Status = statusFilter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/tasks', { params });
    },
    [page, view, statusFilter, search],
  );
  const assignments = useAsync(() => api.get('/assignments', { params: { PageSize: 100 } }), []);
  const employees = useAsync(() => api.get('/employees', { params: { PageSize: 100, IsActive: true } }), []);
  const workload = useAsync(() => api.get('/workload'), []);
  const history = useAsync(
    () => (historyTask ? api.get(`/tasks/${historyTask.id}/status-history`) : Promise.resolve([])),
    [historyTask?.id],
  );

  const employeeOptions = (normalizePage(employees.data).items ?? []).map((e) => ({
    value: e.id,
    label: `${e.fullName}${e.departmentName ? ` · ${e.departmentName}` : ''}`,
  }));
  const meta = normalizePage(list.data);

  const assignmentOptions = (normalizePage(assignments.data).items ?? []).map((a) => ({
    value: a.id,
    label: `${a.name} (${a.status})`,
  }));

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/tasks', body);
    return api.put(`/tasks/${form.id}`, {
      title: body.title,
      description: body.description,
      priority: body.priority,
      deadline: body.deadline,
      version: form.version,
    });
  });

  async function submit(values) {
    const { assigneeId, ...rest } = values;
    const body = {
      ...(modal === 'create' ? { assignmentId: rest.assignmentId } : {}),
      title: rest.title?.trim(),
      description: rest.description?.trim() || null,
      priority: rest.priority || 'Medium',
      deadline: rest.deadline,
    };
    try {
      const saved = await save.mutate(body);
      const changedAssignee = assigneeId && assigneeId !== form.assigneeEmployeeId;
      if (saved?.id && changedAssignee) {
        await api.post(`/tasks/${saved.id}/assign`, { employeeId: assigneeId });
      }
      setModal(null);
      list.reload();
      workload.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function changeStatus(task, status) {
    try {
      await api.post(`/tasks/${task.id}/status`, { status });
      list.reload();
      workload.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const schema = [
    ...(modal === 'create'
      ? [{ name: 'assignmentId', label: t('Assignment', 'التكليف'), type: 'select', options: assignmentOptions, required: true }]
      : []),
    { name: 'title', label: t('Title', 'العنوان'), required: true },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea' },
    {
      name: 'priority',
      label: t('Priority', 'الأولوية'),
      type: 'select',
      required: true,
      options: Object.keys(PRIORITY).map((p) => ({ value: p, en: PRIORITY[p].en, ar: PRIORITY[p].ar })),
    },
    { name: 'deadline', label: t('Deadline', 'الموعد النهائي'), type: 'date', required: true },
    {
      name: 'assigneeId',
      label: t('Assignee (optional)', 'المسؤول (اختياري)'),
      type: 'select',
      options: employeeOptions,
      note: t(
        'Assignment is applied through the task assign endpoint after saving.',
        'يتم الإسناد عبر مسار تخصيص المهمة بعد الحفظ.',
      ),
    },
  ];

  const columns = [
    { key: 'title', header: t('Title', 'العنوان') },
    { key: 'assignmentName', header: t('Assignment', 'التكليف'), render: (r) => r.assignmentName ?? '—' },
    { key: 'assigneeName', header: t('Assignee', 'المسؤول'), render: (r) => r.assigneeName ?? '—' },
    { key: 'deadline', header: t('Deadline', 'الموعد النهائي'), render: (r) => toHumanDate(r.deadline) },
    {
      key: 'priority',
      header: t('Priority', 'الأولوية'),
      render: (r) => (
        <span className={`pill ${PRIORITY[r.priority]?.cls ?? 'gray'}`}>
          {t(PRIORITY[r.priority]?.en ?? r.priority, PRIORITY[r.priority]?.ar ?? r.priority)}
        </span>
      ),
    },
    {
      key: 'status',
      header: t('Status', 'الحالة'),
      render: (r) => (
        <select
          className="mini-select"
          value={r.status}
          disabled={r.status === 'Completed' || r.status === 'Cancelled'}
          onChange={(e) => changeStatus(r, e.target.value)}
          aria-label={t('Change status', 'تغيير الحالة')}
        >
          {Object.keys(STATUS).map((s) => (
            <option key={s} value={s}>
              {t(STATUS[s].en, STATUS[s].ar)}
            </option>
          ))}
        </select>
      ),
    },
    {
      key: 'actions',
      header: '',
      align: 'end',
      render: (r) => (
        <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
          {!['Completed', 'Cancelled'].includes(r.status) && (
            <button className="btn sm" onClick={() => changeStatus(r, 'Completed')} title={t('Complete', 'إكمال')}>
              ✓
            </button>
          )}
          {!['Completed', 'Cancelled'].includes(r.status) && (
            <button
              className="btn sm"
              onClick={() => {
                save.reset();
                setForm({ ...r, assigneeId: r.assigneeEmployeeId ?? '', deadline: r.deadline ?? '' });
                setModal(r);
              }}
            >
              {t('Edit', 'تعديل')}
            </button>
          )}
          <button className="btn sm ghost" onClick={() => setHistoryTask(r)}>
            {t('History', 'السجل')}
          </button>
        </div>
      ),
    },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Tasks', 'المهام')}</h1>
          <div className="page-sub">{t('Assignments and their progress.', 'المهام المسندة وتقدمها.')}</div>
        </div>
        <div className="head-actions">
          <button className="btn primary" onClick={() => { save.reset(); setForm({ priority: 'Medium' }); setModal('create'); }}>
            + {t('New Task', 'مهمة جديدة')}
          </button>
        </div>
      </div>

      <div className="filters">
        <div className="tabs">
          {['list', 'board', 'workload'].map((v) => (
            <button
              key={v}
              className={`tab ${view === v ? 'on' : ''}`}
              onClick={() => { setView(v); setPage(1); }}
            >
              {v === 'list' ? t('List', 'قائمة') : v === 'board' ? t('Board', 'لوحة') : t('Workload', 'العبء')}
            </button>
          ))}
        </div>
        {view !== 'workload' && (
          <input
            type="search"
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1); }}
            placeholder={t('Search tasks…', 'ابحث في المهام…')}
            aria-label={t('Search tasks', 'بحث المهام')}
          />
        )}
        {view === 'list' && (
          <select
            value={statusFilter}
            onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}
            aria-label={t('Filter by status', 'تصفية حسب الحالة')}
          >
            <option value="All">{t('All statuses', 'كل الحالات')}</option>
            {Object.keys(STATUS).map((s) => (
              <option key={s} value={s}>{t(STATUS[s].en, STATUS[s].ar)}</option>
            ))}
          </select>
        )}
      </div>

      {view === 'list' && (
        <div className="card">
          <DataTable
            columns={columns}
            rows={meta.items}
            loading={list.loading}
            error={list.error}
            emptyText={t('No tasks found.', 'لا توجد مهام.')}
          />
          <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
        </div>
      )}

      {view === 'board' && (
        list.loading ? (
          <div className="skeleton" style={{ height: 220 }} />
        ) : list.error ? (
          <div className="err-box">{list.error}</div>
        ) : (
          <div className="kanban">
            {Object.keys(STATUS)
              .filter((s) => s !== 'Cancelled')
              .map((status) => {
                const items = (meta.items ?? []).filter((t2) => t2.status === status);
                return (
                  <div className="kcol" key={status}>
                    <h4>
                      {t(STATUS[status].en, STATUS[status].ar)}
                      <span className="pill gray">{items.length}</span>
                    </h4>
                    {items.map((t2) => (
                      <div className="task-card" key={t2.id}>
                        <div className="tt">{t2.title}</div>
                        <div className="tm">
                          <span
                            className="prio"
                            style={{
                              background: PRIORITY[t2.priority]?.cls === 'red'
                                ? 'var(--danger)'
                                : PRIORITY[t2.priority]?.cls === 'amber'
                                  ? 'var(--accent)'
                                  : 'var(--brand-primary)',
                            }}
                          />
                          {t(PRIORITY[t2.priority]?.en ?? t2.priority, PRIORITY[t2.priority]?.ar ?? t2.priority)}
                        </div>
                        <div className="tm">
                          {t2.assigneeName ?? '—'} · {toHumanDate(t2.deadline)}
                        </div>
                        <div className="tm" style={{ gap: 5, marginTop: 4 }}>
                          {t2.status !== 'Completed' && (
                            <button className="btn sm" onClick={() => changeStatus(t2, 'Completed')}>
                              {t('Complete', 'إكمال')}
                            </button>
                          )}
                          <button className="btn sm ghost" onClick={() => setHistoryTask(t2)}>
                            {t('History', 'السجل')}
                          </button>
                        </div>
                      </div>
                    ))}
                    {items.length === 0 && (
                      <div className="muted" style={{ fontSize: 11, padding: '14px 4px' }}>—</div>
                    )}
                  </div>
                );
              })}
          </div>
        )
      )}

      {view === 'workload' && (
        <div className="card">
          <DataTable
            columns={[
              { key: 'employeeName', header: t('Employee', 'الموظف') },
              { key: 'totalTasks', header: t('Total', 'الإجمالي'), align: 'end' },
              { key: 'toDoTasks', header: t('To Do', 'للقيام'), align: 'end' },
              { key: 'inProgressTasks', header: t('In Progress', 'قيد التنفيذ'), align: 'end' },
              { key: 'blockedTasks', header: t('Blocked', 'محظورة'), align: 'end' },
              { key: 'completedTasks', header: t('Completed', 'مكتملة'), align: 'end' },
              { key: 'overdueTasks', header: t('Overdue', 'متأخرة'), align: 'end' },
            ]}
            rows={Array.isArray(workload.data) ? workload.data : []}
            loading={workload.loading}
            error={workload.error}
            emptyText={t('No workload data.', 'لا توجد بيانات عبء عمل.')}
          />
        </div>
      )}

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Task', 'مهمة جديدة') : t('Edit Task', 'تعديل مهمة')}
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
          submitLabel={modal === 'create' ? t('Create', 'إنشاء') : t('Save', 'حفظ')}
          labels={labels}
        />
      </Modal>

      <Modal
        open={!!historyTask}
        title={`${t('Task Status History', 'سجل حالة المهمة')} · ${historyTask?.title ?? ''}`}
        onClose={() => setHistoryTask(null)}
        size="md"
        footer={<CancelButton onClose={() => setHistoryTask(null)} labels={labels} />}
      >
        <DataTable
          columns={[
            { key: 'changedAt', header: t('Date', 'التاريخ'), render: (r) => toHumanDateTime(r.changedAt) },
            { key: 'previousStatus', header: t('From', 'من'), render: (r) => r.previousStatus ?? '—' },
            { key: 'newStatus', header: t('To', 'إلى'), render: (r) => <span className="pill blue">{r.newStatus}</span> },
            { key: 'changedByEmployeeName', header: t('By', 'بواسطة'), render: (r) => r.changedByEmployeeName ?? '—' },
            { key: 'comment', header: t('Comment', 'ملاحظة'), render: (r) => r.comment ?? '—' },
          ]}
          rows={Array.isArray(history.data) ? history.data : []}
          loading={history.loading}
          error={history.error}
          emptyText={t('No status changes recorded.', 'لا توجد تغييرات مسجلة.')}
        />
      </Modal>
    </>
  );
}
