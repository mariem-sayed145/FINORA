import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import api from '../api.js';
import { useAsync, useCurrentUser, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import PermissionMatrix from '../components/PermissionMatrix.jsx';
import { PERMS, hasPermission } from '../lib/auth.js';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDateTime } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

export default function Users({ labels }) {
  const t = labels.get;
  const currentUser = useCurrentUser();
  const [searchParams, setSearchParams] = useSearchParams();
  const canReadUsers = hasPermission(PERMS.UsersRead, currentUser);
  const canCreateUsers = hasPermission(PERMS.UsersCreate, currentUser);
  const canUpdateUsers = hasPermission(PERMS.UsersUpdate, currentUser);
  const canDeactivateUsers = hasPermission(PERMS.UsersDeactivate, currentUser);
  const canReadRoles = hasPermission(PERMS.RolesRead, currentUser);
  const canManageRoles = hasPermission(PERMS.RolesManage, currentUser);
  const canReadPermissions = hasPermission(PERMS.PermissionsRead, currentUser);
  const canAssignPerms = hasPermission(PERMS.PermissionsAssign, currentUser);
  const canReadEmployees = hasPermission(PERMS.EmployeesRead, currentUser);

  const defaultTab = canReadUsers ? 'users' : 'roles';
  const tab = searchParams.get('tab') === 'roles' && canReadRoles ? 'roles' : (canReadUsers ? 'users' : defaultTab);
  const page = Math.max(1, Number(searchParams.get('page') ?? 1) || 1);
  const search = searchParams.get('q') ?? '';
  const statusFilter = searchParams.get('status') ?? '';
  const roleFilter = searchParams.get('role') ?? '';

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

  const [modal, setModal] = useState(null); // null | 'create-user' | 'edit-user' | 'create-role' | 'edit-role' | 'perms:<id>'
  const [form, setForm] = useState({});

  const users = useAsync(
    () => {
      if (!canReadUsers) return Promise.resolve({ items: [], totalCount: 0, pageNumber: 1, pageSize: 10, totalPages: 1 });
      const params = { PageNumber: page, PageSize: 10 };
      if (search.trim()) params.Search = search.trim();
      if (statusFilter) params.Status = statusFilter;
      if (roleFilter) params.Role = roleFilter;
      return api.get('/users', { params });
    },
    [canReadUsers, page, search, statusFilter, roleFilter],
  );
  const roles = useAsync(() => (canReadRoles ? api.get('/roles') : Promise.resolve([])), [canReadRoles]);
  const employees = useAsync(
    () => (canReadEmployees ? api.get('/employees', { params: { PageNumber: 1, PageSize: 100 } }) : Promise.resolve(null)),
    [canReadEmployees],
  );
  const userMeta = normalizePage(users.data);

  const roleList = Array.isArray(roles.data) ? roles.data : [];
  const roleOptions = roleList.map((r) => ({ value: r.name, label: r.name }));
  const employeeOptions = (normalizePage(employees.data).items ?? [])
    .filter((e) => e.isActive || e.id === form.employeeId)
    .map((e) => ({ value: e.id, label: `${e.employeeNumber} · ${e.fullName}` }));

  const saveUser = useMutation(async (values) => {
    const selectedRoles = values.role ? [values.role] : [];
    const employeeId = values.employeeId || null;
    if (modal === 'create-user') {
      return api.post('/users', {
        email: values.email?.trim(),
        password: values.password,
        employeeId,
        roles: selectedRoles,
      });
    }
    const updated = await api.put(`/users/${form.id}`, {
      email: values.email?.trim(),
      employeeId,
      status: values.status || null,
    });
    if (canUpdateUsers && selectedRoles.length === 1) {
      await api.put(`/users/${form.id}/roles`, { roles: selectedRoles });
    }
    return updated;
  });

  const saveRole = useMutation((values) => {
    if (modal === 'create-role') {
      return api.post('/roles', {
        name: values.name?.trim(),
        description: values.description?.trim() || null,
      });
    }
    return api.put(`/roles/${form.id}`, {
      name: form.isSystemRole ? null : values.name?.trim(),
      description: values.description?.trim() || null,
    });
  });

  async function submit(values) {
    try {
      if (modal === 'create-role' || modal === 'edit-role') {
        await saveRole.mutate(values);
      } else {
        await saveUser.mutate(values);
      }
      setModal(null);
      users.reload();
      roles.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function toggleUser(user) {
    const isActive = user.status === 'Active';
    const action = isActive ? 'deactivate' : 'activate';
    try {
      await api.post(`/users/${user.id}/${action}`);
      users.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const userSchema = [
    { name: 'email', label: t('Email', 'البريد'), type: 'email', required: true },
    ...(modal === 'create-user'
      ? [{ name: 'password', label: t('Initial Password', 'كلمة المرور الأولية'), type: 'password', required: true }]
      : []),
    { name: 'employeeId', label: t('Link to employee (optional)', 'ربط بموظف (اختياري)'), type: 'select', options: employeeOptions, disabled: !canReadEmployees },
    {
      name: 'role',
      label: t('Assigned Role (single role policy)', 'الدور المعيّن (دور واحد لكل مستخدم)'),
      type: 'select',
      required: true,
      options: roleOptions,
      note: t(
        'Each user holds exactly one role under backend security policy. The last active Admin cannot be deactivated.',
        'يحمل كل مستخدم دوراً واحداً فقط وفق سياسة النظام. لا يمكن تعطيل آخر مدير نشط.',
      ),
    },
  ];

  const roleSchema = [
    { name: 'name', label: t('Name', 'الاسم'), required: true, disabled: modal === 'edit-role' && form.isSystemRole },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea' },
  ];

  const permRoleId = typeof modal === 'string' && modal.startsWith('perms:') ? modal.slice(6) : '';

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Users, Roles & Permissions', 'المستخدمون والأدوار والصلاحيات')}</h1>
          <div className="page-sub">{t('Who can sign in, and what each role may do.', 'من يستطيع الدخول، وماذا يستطيع كل دور فعله.')}</div>
        </div>
        <div className="head-actions">
          {canManageRoles && (
            <button className="btn ghost" onClick={() => { saveRole.reset(); setForm({}); setModal('create-role'); }}>
              + {t('Role', 'دور')}
            </button>
          )}
          {canCreateUsers && (
            <button className="btn primary" onClick={() => { saveUser.reset(); setForm({ role: roleOptions[0]?.value ?? '' }); setModal('create-user'); }}>
              + {t('User', 'مستخدم')}
            </button>
          )}
        </div>
      </div>

      <div className="filters">
        <div className="tabs">
          {canReadUsers && (
            <button className={`tab ${tab === 'users' ? 'on' : ''}`} onClick={() => updateParams({ tab: 'users' })}>
              {t('Users', 'المستخدمون')}
            </button>
          )}
          {canReadRoles && (
            <button className={`tab ${tab === 'roles' ? 'on' : ''}`} onClick={() => updateParams({ tab: 'roles' })}>
              {t('Roles', 'الأدوار')}
            </button>
          )}
        </div>
        {tab === 'users' && canReadUsers && (
          <>
            <input
              type="search"
              value={search}
              onChange={(e) => updateParams({ q: e.target.value, page: 1 })}
              placeholder={t('Search email or employee…', 'ابحث بالبريد أو الموظف…')}
              aria-label={t('Search users', 'بحث المستخدمين')}
            />
            <select
              value={statusFilter}
              onChange={(e) => updateParams({ status: e.target.value, page: 1 })}
              aria-label={t('Filter by status', 'تصفية حسب الحالة')}
            >
              <option value="">{t('All statuses', 'كل الحالات')}</option>
              <option value="Active">{t('Active', 'نشط')}</option>
              <option value="Inactive">{t('Inactive', 'غير نشط')}</option>
            </select>
            <select
              value={roleFilter}
              onChange={(e) => updateParams({ role: e.target.value, page: 1 })}
              aria-label={t('Filter by role', 'تصفية حسب الدور')}
            >
              <option value="">{t('All roles', 'كل الأدوار')}</option>
              {roleOptions.map((r) => (
                <option key={r.value} value={r.value}>{r.label}</option>
              ))}
            </select>
          </>
        )}
      </div>

      {tab === 'users' && (
        <div className="card">
          <DataTable
            columns={[
              { key: 'email', header: t('Email', 'البريد'), className: 'mono' },
              { key: 'employeeName', header: t('Employee', 'الموظف'), render: (r) => r.employeeName ?? '—' },
              {
                key: 'roles',
                header: t('Roles', 'الأدوار'),
                render: (r) => (
                  <span className="pill purple">{(r.roles ?? []).join(', ') || '—'}</span>
                ),
              },
              {
                key: 'status',
                header: t('Status', 'الحالة'),
                render: (r) => (
                  <span className={`pill ${r.status === 'Active' ? 'green' : 'gray'}`}>{r.status}</span>
                ),
              },
              {
                key: 'lastLoginAt',
                header: t('Last login', 'آخر دخول'),
                render: (r) => (r.lastLoginAt ? toHumanDateTime(r.lastLoginAt) : '—'),
              },
              {
                key: 'actions',
                header: '',
                align: 'end',
                render: (r) => (
                  <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                    {canUpdateUsers && (
                      <button
                        className="btn sm"
                        onClick={() => {
                          saveUser.reset();
                          setForm({ ...r, employeeId: r.employeeId ?? '', role: r.roles?.[0] ?? '' });
                          setModal('edit-user');
                        }}
                      >
                        {t('Edit', 'تعديل')}
                      </button>
                    )}
                    {canDeactivateUsers && (
                      <button
                        className={`btn sm ${r.status === 'Active' ? 'danger' : ''}`}
                        onClick={() => toggleUser(r)}
                      >
                        {r.status === 'Active' ? t('Deactivate', 'تعطيل') : t('Activate', 'تفعيل')}
                      </button>
                    )}
                  </div>
                ),
              },
            ]}
            rows={userMeta.items}
            loading={users.loading}
            error={users.error}
            emptyText={t('No users found.', 'لا يوجد مستخدمون.')}
          />
          <Pagination meta={userMeta} page={page} onPage={(p) => updateParams({ page: p })} labels={labels} />
        </div>
      )}

      {tab === 'roles' && (
        <div className="grid g4">
          {roleList.map((r) => (
            <div className="card" key={r.id}>
              <div className="card-t" style={{ color: 'var(--accent)' }}>{r.name}</div>
              {r.description && (
                <div className="muted" style={{ marginTop: 4, fontSize: 11 }}>{r.description}</div>
              )}
              <div className="muted" style={{ marginTop: 6, fontSize: 11 }}>
                {(r.permissions ?? []).length} {t('permissions', 'صلاحية')}
              </div>
              <div style={{ display: 'flex', gap: 6, marginTop: 12 }}>
                {(canReadPermissions || canAssignPerms) && (
                  <button className="btn sm" onClick={() => setModal(`perms:${r.id}`)}>
                    {t('Permissions', 'الصلاحيات')}
                  </button>
                )}
                {canManageRoles && (
                  <button
                    className="btn sm ghost"
                    onClick={() => {
                      saveRole.reset();
                      setForm(r);
                      setModal('edit-role');
                    }}
                  >
                    {t('Edit', 'تعديل')}
                  </button>
                )}
              </div>
            </div>
          ))}
          {roles.error && <div className="err-box" role="alert">{roles.error}</div>}
          {!roles.loading && !roles.error && roleList.length === 0 && (
            <div className="empty">{t('No roles are available.', 'لا توجد أدوار متاحة.')}</div>
          )}
          {roles.loading && <div className="skeleton" style={{ height: 120 }} />}
        </div>
      )}

      <Modal
        open={modal === 'create-user' || modal === 'edit-user'}
        title={modal === 'create-user' ? t('New User', 'مستخدم جديد') : t('Edit User', 'تعديل مستخدم')}
        onClose={() => setModal(null)}
        loading={saveUser.loading}
        footer={<CancelButton onClose={() => setModal(null)} labels={labels} />}
      >
        {saveUser.error && <div className="err-box" style={{ marginBottom: 12 }}>{saveUser.error}</div>}
        <Form
          schema={userSchema}
          values={form}
          onChange={(k, v) => setForm((f) => ({ ...f, [k]: v }))}
          onSubmit={submit}
          submitLabel={modal === 'create-user' ? t('Create', 'إنشاء') : t('Save', 'حفظ')}
          labels={labels}
        />
      </Modal>

      <Modal
        open={modal === 'create-role' || modal === 'edit-role'}
        title={modal === 'create-role' ? t('New Role', 'دور جديد') : t('Edit Role', 'تعديل دور')}
        onClose={() => setModal(null)}
        size="sm"
        loading={saveRole.loading}
        footer={<CancelButton onClose={() => setModal(null)} labels={labels} />}
      >
        {saveRole.error && <div className="err-box" style={{ marginBottom: 12 }}>{saveRole.error}</div>}
        <Form
          schema={roleSchema}
          values={form}
          onChange={(k, v) => setForm((f) => ({ ...f, [k]: v }))}
          onSubmit={submit}
          submitLabel={modal === 'create-role' ? t('Create', 'إنشاء') : t('Save', 'حفظ')}
          labels={labels}
        />
      </Modal>

      <Modal
        open={Boolean(permRoleId)}
        title={`${t('Role Permissions', 'صلاحيات الدور')} — ${
          roleList.find((r) => r.id === permRoleId)?.name ?? ''
        }`}
        onClose={() => setModal(null)}
        size="lg"
        footer={<CancelButton onClose={() => setModal(null)} labels={labels} />}
      >
        <PermissionMatrix
          key={permRoleId}
          roleId={permRoleId}
          labels={labels}
          canEdit={canAssignPerms}
          onSaved={() => {
            roles.reload();
            setModal(null);
          }}
        />
      </Modal>
    </>
  );
}
