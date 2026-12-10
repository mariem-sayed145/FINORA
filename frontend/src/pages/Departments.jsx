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
  true: { cls: 'green', en: 'Active', ar: 'نشط' },
  false: { cls: 'gray', en: 'Inactive', ar: 'غير نشط' },
};

function flatten(nodes = [], output = []) {
  for (const node of nodes) {
    output.push(node);
    flatten(node.children ?? [], output);
  }
  return output;
}

export default function Departments({ labels }) {
  const t = labels.get;
  const [view, setView] = useState('list');
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null);
  const [form, setForm] = useState({});

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 12 };
      if (search.trim()) params.Search = search.trim();
      if (statusFilter !== '') params.IsActive = statusFilter === 'true';
      return api.get('/departments', { params });
    },
    [page, search, statusFilter],
  );
  const hierarchy = useAsync(() => api.get('/departments/hierarchy'), []);
  const meta = normalizePage(list.data);
  const departmentOptions = flatten(hierarchy.data ?? []).map((department) => ({
    value: department.id,
    label: `${department.code} · ${department.name}`,
  }));

  const save = useMutation((body) =>
    modal === 'create'
      ? api.post('/departments', body)
      : api.put(`/departments/${form.id}`, body),
  );

  async function submit(values) {
    try {
      await save.mutate({
        code: values.code?.trim(),
        name: values.name?.trim(),
        parentDepartmentId: values.parentDepartmentId || null,
        description: values.description?.trim() || null,
      });
      setModal(null);
      list.reload();
      hierarchy.reload();
    } catch {
      // The modal displays the mutation error.
    }
  }

  async function toggle(department) {
    const action = department.isActive ? 'deactivate' : 'activate';
    try {
      await api.post(`/departments/${department.id}/${action}`);
      list.reload();
      hierarchy.reload();
    } catch (error) {
      notifyError(error.message);
    }
  }

  const schema = [
    { name: 'code', label: t('Code', 'الكود'), required: true },
    { name: 'name', label: t('Department name', 'اسم القسم'), required: true },
    {
      name: 'parentDepartmentId',
      label: t('Parent department', 'القسم الرئيسي'),
      type: 'select',
      options: departmentOptions.filter((item) => item.value !== form.id),
    },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea' },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Departments', 'الأقسام')}</h1>
          <div className="page-sub">{t('Maintain the company organization hierarchy.', 'إدارة الهيكل التنظيمي للشركة.')}</div>
        </div>
        <div className="head-actions">
          <button className="btn primary" onClick={() => { save.reset(); setForm({}); setModal('create'); }}>
            + {t('New Department', 'قسم جديد')}
          </button>
        </div>
      </div>

      <div className="filters">
        <div className="tabs">
          {['list', 'tree'].map((v) => (
            <button key={v} className={`tab ${view === v ? 'on' : ''}`} onClick={() => setView(v)}>
              {v === 'list' ? t('List', 'قائمة') : t('Hierarchy', 'الهيكل')}
            </button>
          ))}
        </div>
        {view === 'list' && (
          <>
            <input
              type="search"
              value={search}
              onChange={(e) => { setSearch(e.target.value); setPage(1); }}
              placeholder={t('Search code or name…', 'ابحث بالكود أو الاسم…')}
              aria-label={t('Search departments', 'بحث الأقسام')}
            />
            <select
              value={statusFilter}
              onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}
              aria-label={t('Filter by status', 'تصفية حسب الحالة')}
            >
              <option value="">{t('All statuses', 'كل الحالات')}</option>
              <option value="true">{t('Active', 'نشط')}</option>
              <option value="false">{t('Inactive', 'غير نشط')}</option>
            </select>
          </>
        )}
      </div>

      {view === 'list' ? (
        <div className="card">
          <DataTable
            columns={[
              { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
              { key: 'name', header: t('Department', 'القسم') },
              { key: 'parentDepartmentName', header: t('Parent', 'القسم الرئيسي'), render: (row) => row.parentDepartmentName ?? '—' },
              { key: 'createdAt', header: t('Created', 'تاريخ الإضافة'), render: (row) => toHumanDate(row.createdAt) },
              { key: 'isActive', header: t('Status', 'الحالة'), render: (row) => <StatusPill value={String(row.isActive)} map={STATUS} labels={labels} /> },
              {
                key: 'actions',
                header: '',
                align: 'end',
                render: (row) => (
                  <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                    <button
                      className="btn sm"
                      onClick={() => {
                        save.reset();
                        setForm({ ...row, parentDepartmentId: row.parentDepartmentId ?? '' });
                        setModal('edit');
                      }}
                    >
                      {t('Edit', 'تعديل')}
                    </button>
                    <button
                      className={`btn sm ${row.isActive ? 'danger' : ''}`}
                      onClick={() => toggle(row)}
                    >
                      {row.isActive ? t('Deactivate', 'تعطيل') : t('Activate', 'تفعيل')}
                    </button>
                  </div>
                ),
              },
            ]}
            rows={meta.items}
            loading={list.loading}
            error={list.error}
            emptyText={t('No departments found.', 'لا توجد أقسام.')}
          />
          <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
        </div>
      ) : (
        <div className="card">
          {hierarchy.loading && <div className="skeleton" style={{ height: 140 }} />}
          {hierarchy.error && <div className="err-box">{hierarchy.error}</div>}
          {!hierarchy.loading && !hierarchy.error && (hierarchy.data ?? []).length === 0 && (
            <div className="empty">{t('No departments found.', 'لا توجد أقسام.')}</div>
          )}
          {!hierarchy.loading && !hierarchy.error && (hierarchy.data ?? []).map((node) => (
            <TreeNode key={node.id} node={node} depth={0} labels={labels} />
          ))}
        </div>
      )}

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Department', 'قسم جديد') : t('Edit Department', 'تعديل القسم')}
        onClose={() => setModal(null)}
        loading={save.loading}
        footer={<CancelButton onClose={() => setModal(null)} labels={labels} />}
      >
        {save.error && <div className="err-box" style={{ marginBottom: 12 }}>{save.error}</div>}
        <Form
          schema={schema}
          values={form}
          onChange={(key, value) => setForm((current) => ({ ...current, [key]: value }))}
          onSubmit={submit}
          submitLabel={t('Save Department', 'حفظ القسم')}
          labels={labels}
        />
      </Modal>
    </>
  );
}

function TreeNode({ node, depth, labels }) {
  const t = labels.get;
  return (
    <div style={{ marginInlineStart: depth * 22, padding: '8px 0', borderBottom: depth === 0 ? '1px solid var(--border-subtle)' : 'none' }}>
      <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
        <span className="mono muted">{node.code}</span>
        <b>{node.name}</b>
        <span className={`pill ${node.isActive ? 'green' : 'gray'}`}>
          {node.isActive ? t('Active', 'نشط') : t('Inactive', 'غير نشط')}
        </span>
      </div>
      {(node.children ?? []).map((child) => (
        <TreeNode key={child.id} node={child} depth={depth + 1} labels={labels} />
      ))}
    </div>
  );
}
