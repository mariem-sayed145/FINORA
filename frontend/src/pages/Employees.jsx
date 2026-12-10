import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import api from '../api.js';
import { useAsync, useCurrentUser, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { PERMS, hasPermission } from '../lib/auth.js';
import { normalizePage } from '../lib/pagination.js';
import { toDateOnly, toHumanDate } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

export default function Employees({ labels }) {
  const t = labels.get;
  const user = useCurrentUser();
  const [searchParams, setSearchParams] = useSearchParams();
  const page = Math.max(1, Number(searchParams.get('page') ?? 1) || 1);
  const search = searchParams.get('q') ?? '';
  const deptFilter = searchParams.get('departmentId') ?? '';
  const statusFilter = searchParams.get('active') ?? '';

  const updateParams = (next) => {
    const merged = new URLSearchParams(searchParams);
    for (const [k, v] of Object.entries(next)) {
      if (v === '' || v === null || v === undefined || (k === 'page' && Number(v) <= 1)) {
        merged.delete(k);
      } else {
        merged.set(k, String(v));
      }
    }
    setSearchParams(merged, { replace: true });
  };

  const [modal, setModal] = useState(null); // null | 'create' | 'edit'
  const [form, setForm] = useState({});
  const [insightsEmp, setInsightsEmp] = useState(null);

  const canCreate = hasPermission(PERMS.EmployeesCreate, user);
  const canUpdate = hasPermission(PERMS.EmployeesUpdate, user);
  const canActivate = hasPermission(PERMS.EmployeesActivate, user);
  const canDepts = hasPermission(PERMS.DepartmentsRead, user);
  const canTasks = hasPermission(PERMS.TasksRead, user);
  const canPerf = hasPermission(PERMS.PerformanceRead, user);

  const departments = useAsync(
    () => (canDepts ? api.get('/departments/hierarchy') : Promise.resolve([])),
    [canDepts],
  );
  const allEmployees = useAsync(() => api.get('/employees', { params: { PageNumber: 1, PageSize: 100 } }), []);
  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (search.trim()) params.Search = search.trim();
      if (deptFilter) params.DepartmentId = deptFilter;
      if (statusFilter !== '') params.IsActive = statusFilter === 'true';
      return api.get('/employees', { params });
    },
    [page, search, deptFilter, statusFilter],
  );
  const meta = normalizePage(list.data);

  const deptOptions = flatten(departments.data)
    .filter((d) => d.isActive || d.id === form.departmentId)
    .map((d) => ({
      value: d.id,
      label: `${d.code} · ${d.name}`,
    }));

  const managerOptions = (normalizePage(allEmployees.data).items ?? [])
    .filter((e) => (e.isActive || e.id === form.managerId) && e.id !== form.id)
    .map((e) => ({
      value: e.id,
      label: `${e.employeeNumber} · ${e.fullName}`,
    }));

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/employees', body);
    return api.put(`/employees/${form.id}`, body);
  });

  async function submit(values) {
    try {
      if (modal === 'create') {
        await save.mutate({
          employeeNumber: values.employeeNumber?.trim(),
          firstName: values.firstName?.trim(),
          lastName: values.lastName?.trim(),
          email: values.email?.trim(),
          phoneNumber: values.phoneNumber?.trim() || null,
          jobTitle: values.jobTitle?.trim() || null,
          hireDate: values.hireDate,
          departmentId: values.departmentId,
          managerId: values.managerId || null,
        });
      } else {
        await save.mutate({
          firstName: values.firstName?.trim(),
          lastName: values.lastName?.trim(),
          email: values.email?.trim(),
          phoneNumber: values.phoneNumber?.trim() || null,
          jobTitle: values.jobTitle?.trim() || null,
          hireDate: values.hireDate || null,
          departmentId: values.departmentId || null,
          managerId: values.managerId || null,
          clearManager: !values.managerId,
        });
      }
      setModal(null);
      list.reload();
      allEmployees.reload();
    } catch {
      /* error surfaces inside the modal via save.error */
    }
  }

  async function toggle(emp) {
    const action = emp.isActive ? 'deactivate' : 'activate';
    try {
      await api.post(`/employees/${emp.id}/${action}`);
      list.reload();
      allEmployees.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const openTasks = useAsync(
    () =>
      insightsEmp && canTasks
        ? api.get(`/employees/${insightsEmp.id}/open-tasks`, { params: { PageNumber: 1, PageSize: 10 } })
        : Promise.resolve(null),
    [insightsEmp?.id, canTasks],
  );
  const perf = useAsync(
    () => (insightsEmp && canPerf ? api.get(`/performance/employees/${insightsEmp.id}`) : Promise.resolve(null)),
    [insightsEmp?.id, canPerf],
  );

  const schema = [
    { name: 'employeeNumber', label: t('Employee Code', 'كود الموظف'), required: true, disabled: modal === 'edit' },
    { name: 'firstName', label: t('First Name', 'الاسم الأول'), required: true },
    { name: 'lastName', label: t('Last Name', 'اسم العائلة'), required: true },
    { name: 'email', label: t('Work Email', 'بريد العمل'), type: 'email', required: true },
    { name: 'phoneNumber', label: t('Phone', 'الهاتف') },
    { name: 'jobTitle', label: t('Job Title', 'المسمى الوظيفي') },
    { name: 'hireDate', label: t('Hire Date', 'تاريخ التعيين'), type: 'date', required: true },
    { name: 'departmentId', label: t('Department', 'القسم'), type: 'select', options: deptOptions, required: true },
    { name: 'managerId', label: t('Manager (optional)', 'المدير (اختياري)'), type: 'select', options: managerOptions },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Employees', 'الموظفون')}</h1>
          <div className="page-sub">{t('Directory and departments.', 'الدليل والأقسام.')}</div>
        </div>
        <div className="head-actions">
          {canCreate && (
            <button
              className="btn primary"
              onClick={() => {
                save.reset();
                setForm({ hireDate: toDateOnly(new Date()) });
                setModal('create');
              }}
            >
              + {t('New Employee', 'موظف جديد')}
            </button>
          )}
        </div>
      </div>

      <div className="filters">
        <input
          type="search"
          value={search}
          onChange={(e) => updateParams({ q: e.target.value, page: 1 })}
          placeholder={t('Search name, code, email…', 'ابحث بالاسم أو الكود أو البريد…')}
          aria-label={t('Search employees', 'بحث الموظفين')}
        />
        <select
          value={deptFilter}
          onChange={(e) => updateParams({ departmentId: e.target.value, page: 1 })}
          aria-label={t('Filter by department', 'تصفية حسب القسم')}
        >
          <option value="">{t('All departments', 'كل الأقسام')}</option>
          {flatten(departments.data).map((d) => (
            <option key={d.id} value={d.id}>{d.code} · {d.name}</option>
          ))}
        </select>
        <select
          value={statusFilter}
          onChange={(e) => updateParams({ active: e.target.value, page: 1 })}
          aria-label={t('Filter by status', 'تصفية حسب الحالة')}
        >
          <option value="">{t('All statuses', 'كل الحالات')}</option>
          <option value="true">{t('Active', 'نشط')}</option>
          <option value="false">{t('Inactive', 'غير نشط')}</option>
        </select>
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'employeeNumber', header: t('Code', 'الكود'), className: 'mono' },
            { key: 'fullName', header: t('Name', 'الاسم') },
            { key: 'jobTitle', header: t('Job Title', 'المسمى'), render: (r) => r.jobTitle ?? '—' },
            { key: 'departmentName', header: t('Department', 'القسم'), render: (r) => r.departmentName ?? '—' },
            { key: 'managerName', header: t('Manager', 'المدير'), render: (r) => r.managerName ?? '—' },
            {
              key: 'status',
              header: t('Status', 'الحالة'),
              render: (r) => (
                <span className={`pill ${r.isActive ? 'green' : 'gray'}`}>
                  {r.isActive ? t('Active', 'نشط') : t('Inactive', 'غير نشط')}
                </span>
              ),
            },
            {
              key: 'actions',
              header: '',
              align: 'end',
              render: (r) => (
                <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                  {(canTasks || canPerf) && (
                    <button
                      className="btn ghost sm"
                      onClick={() => setInsightsEmp(r)}
                    >
                      {t('Workload', 'الأداء')}
                    </button>
                  )}
                  {canUpdate && (
                    <button
                      className="btn sm"
                      onClick={() => {
                        save.reset();
                        setForm({ ...r, managerId: r.managerId ?? '' });
                        setModal('edit');
                      }}
                    >
                      {t('Edit', 'تعديل')}
                    </button>
                  )}
                  {canActivate && (
                    <button
                      className={`btn sm ${r.isActive ? 'danger' : ''}`}
                      onClick={() => toggle(r)}
                    >
                      {r.isActive ? t('Deactivate', 'تعطيل') : t('Activate', 'تفعيل')}
                    </button>
                  )}
                </div>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No employees found.', 'لا يوجد موظفون.')}
        />
        <Pagination meta={meta} page={page} onPage={(p) => updateParams({ page: p })} labels={labels} />
      </div>

      <Modal
        open={!!insightsEmp}
        title={insightsEmp ? `${insightsEmp.fullName} · ${t('Performance & Open Tasks', 'الأداء والمهام المفتوحة')}` : ''}
        onClose={() => setInsightsEmp(null)}
        size="lg"
        footer={<CancelButton onClose={() => setInsightsEmp(null)} labels={labels} />}
      >
        {canPerf && (
          <div className="mb">
            <h4 style={{ margin: '0 0 8px', fontSize: 13 }}>{t('Performance Summary', 'ملخص الأداء')}</h4>
            {perf.loading ? (
              <div className="skeleton" style={{ height: 64 }} />
            ) : perf.error ? (
              <div className="err-box">{perf.error}</div>
            ) : perf.data ? (
              <div className="grid g4">
                <div className="drawer"><div className="muted" style={{ fontSize: 11 }}>{t('Completed Tasks', 'المهام المنجزة')}</div><b>{perf.data.completedTasks ?? 0}</b></div>
                <div className="drawer"><div className="muted" style={{ fontSize: 11 }}>{t('On-Time Rate', 'الالتزام بالوقت')}</div><b>{perf.data.onTimeRate ?? 0}%</b></div>
                <div className="drawer"><div className="muted" style={{ fontSize: 11 }}>{t('Overdue Tasks', 'المهام المتأخرة')}</div><b>{perf.data.overdueTasks ?? 0}</b></div>
                <div className="drawer"><div className="muted" style={{ fontSize: 11 }}>{t('Logged Hours', 'الساعات المسجلة')}</div><b>{perf.data.loggedHours ?? 0}</b></div>
              </div>
            ) : null}
          </div>
        )}

        {canTasks && (
          <div>
            <h4 style={{ margin: '0 0 8px', fontSize: 13 }}>{t('Open Tasks', 'المهام المفتوحة')}</h4>
            <DataTable
              loading={openTasks.loading}
              error={openTasks.error}
              rows={openTasks.data?.items ?? []}
              emptyText={t('No open tasks assigned.', 'لا توجد مهام مفتوحة.')}
              columns={[
                { key: 'title', header: t('Task', 'المهمة') },
                { key: 'status', header: t('Status', 'الحالة') },
                { key: 'priority', header: t('Priority', 'الأولوية') },
                { key: 'deadline', header: t('Deadline', 'الموعد'), render: (x) => toHumanDate(x.deadline) },
              ]}
            />
          </div>
        )}
      </Modal>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Employee', 'موظف جديد') : t('Edit Employee', 'تعديل موظف')}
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
    </>
  );
}

function flatten(nodes, out = []) {
  for (const n of nodes ?? []) {
    out.push(n);
    flatten(n.children, out);
  }
  return out;
}
