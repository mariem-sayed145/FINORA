import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { normalizePage } from '../lib/pagination.js';
import { notifyError } from '../lib/toast.js';

export default function ExpenseCategories({ labels }) {
  const t = labels.get;
  const [filter, setFilter] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | category
  const [form, setForm] = useState({});

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter) params.Status = filter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/expense-categories', { params });
    },
    [page, filter, search],
  );
  const meta = normalizePage(list.data);

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/expense-categories', body);
    return api.put(`/expense-categories/${form.id}`, { ...body, version: form.version });
  });

  async function submit(values) {
    try {
      await save.mutate({
        code: values.code?.trim(),
        name: values.name?.trim(),
        description: values.description?.trim() || null,
      });
      setModal(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function toggle(cat, action) {
    try {
      await api.post(`/expense-categories/${cat.id}/${action}`, { version: cat.version });
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const schema = [
    { name: 'code', label: t('Code', 'الكود'), required: true, maxLength: 50 },
    { name: 'name', label: t('Name', 'الاسم'), required: true, maxLength: 200 },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea', maxLength: 1000 },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Expense Categories', 'فئات المصروفات')}</h1>
          <div className="page-sub">{t('Organise expenses into categories.', 'تنظيم المصروفات في فئات.')}</div>
        </div>
        <div className="head-actions">
          <button className="btn primary" onClick={() => { save.reset(); setForm({}); setModal('create'); }}>
            + {t('New Category', 'فئة جديدة')}
          </button>
        </div>
      </div>

      <div className="filters">
        <div className="chips" style={{ marginBottom: 0 }}>
          {[['', 'All', 'الكل'], ['active', 'Active', 'نشطة'], ['inactive', 'Inactive', 'غير نشطة']].map(([val, en, ar]) => (
            <button
              key={val || 'all'}
              className={`chip ${filter === val ? 'on' : ''}`}
              onClick={() => { setFilter(val); setPage(1); }}
            >
              {t(en, ar)}
            </button>
          ))}
        </div>
        <input
          type="search"
          value={search}
          onChange={(e) => { setSearch(e.target.value); setPage(1); }}
          placeholder={t('Search code or name…', 'ابحث بالكود أو الاسم…')}
          aria-label={t('Search categories', 'بحث الفئات')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
            { key: 'name', header: t('Name', 'الاسم') },
            {
              key: 'description',
              header: t('Description', 'الوصف'),
              render: (r) => <span className="muted">{r.description ?? '—'}</span>,
            },
            {
              key: 'isActive',
              header: t('Status', 'الحالة'),
              render: (r) => (
                <span className={`pill ${r.isActive ? 'green' : 'gray'}`}>
                  {r.isActive ? t('Active', 'نشطة') : t('Inactive', 'غير نشطة')}
                </span>
              ),
            },
            {
              key: 'actions',
              header: '',
              align: 'end',
              render: (r) => (
                <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                  <button className="btn sm" onClick={() => { save.reset(); setForm(r); setModal(r); }}>
                    {t('Edit', 'تعديل')}
                  </button>
                  <button
                    className={`btn sm ${r.isActive ? 'danger' : ''}`}
                    onClick={() => toggle(r, r.isActive ? 'deactivate' : 'activate')}
                  >
                    {r.isActive ? t('Deactivate', 'تعطيل') : t('Activate', 'تفعيل')}
                  </button>
                </div>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No categories found.', 'لا توجد فئات.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Category', 'فئة جديدة') : t('Edit Category', 'تعديل فئة')}
        onClose={() => setModal(null)}
        size="sm"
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
