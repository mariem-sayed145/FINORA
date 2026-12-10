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

const SERVICE_STATUS = {
  true: { cls: 'green', en: 'Active', ar: 'نشطة' },
  false: { cls: 'gray', en: 'Inactive', ar: 'غير نشطة' },
};

export default function Services({ labels }) {
  const t = labels.get;
  const [page, setPage] = useState(1);
  const [filter, setFilter] = useState('');
  const [search, setSearch] = useState('');
  const [modal, setModal] = useState(null);
  const [form, setForm] = useState({});

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 12 };
      if (filter) params.Status = filter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/services', { params });
    },
    [page, filter, search],
  );
  const meta = normalizePage(list.data);
  const save = useMutation((body) =>
    modal === 'create'
      ? api.post('/services', body)
      : api.put(`/services/${form.id}`, { ...body, version: form.version }),
  );

  async function submit(values) {
    try {
      await save.mutate({
        code: values.code?.trim(),
        name: values.name?.trim(),
        category: values.category?.trim() || null,
        description: values.description?.trim() || null,
      });
      setModal(null);
      list.reload();
    } catch {
      // The modal displays the mutation error.
    }
  }

  async function toggle(service) {
    const action = service.isActive ? 'deactivate' : 'activate';
    try {
      await api.post(`/services/${service.id}/${action}`);
      list.reload();
    } catch (error) {
      notifyError(error.message);
    }
  }

  const schema = [
    { name: 'code', label: t('Code', 'الكود'), required: true, maxLength: 50 },
    { name: 'name', label: t('Service name', 'اسم الخدمة'), required: true, maxLength: 200 },
    { name: 'category', label: t('Category', 'الفئة'), maxLength: 100 },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea', maxLength: 2000 },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Service Catalog', 'كتالوج الخدمات')}</h1>
          <div className="page-sub">{t('Manage services available for contracts.', 'إدارة الخدمات المتاحة للتعاقد.')}</div>
        </div>
        <div className="head-actions">
          <button className="btn primary" onClick={() => { save.reset(); setForm({}); setModal('create'); }}>
            + {t('New Service', 'خدمة جديدة')}
          </button>
        </div>
      </div>

      <div className="filters">
        <div className="chips" style={{ marginBottom: 0 }}>
          {[['', 'All', 'الكل'], ['active', 'Active', 'نشطة'], ['inactive', 'Inactive', 'غير نشطة']].map(([value, en, ar]) => (
            <button key={value || 'all'} className={`chip ${filter === value ? 'on' : ''}`} onClick={() => { setPage(1); setFilter(value); }}>
              {t(en, ar)}
            </button>
          ))}
        </div>
        <input
          type="search"
          value={search}
          onChange={(e) => { setSearch(e.target.value); setPage(1); }}
          placeholder={t('Search code, name, category…', 'ابحث بالكود أو الاسم أو الفئة…')}
          aria-label={t('Search services', 'بحث الخدمات')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
            { key: 'name', header: t('Service', 'الخدمة') },
            { key: 'category', header: t('Category', 'الفئة'), render: (row) => row.category || '—' },
            { key: 'createdAt', header: t('Created', 'تاريخ الإضافة'), render: (row) => toHumanDate(row.createdAt) },
            { key: 'isActive', header: t('Status', 'الحالة'), render: (row) => <StatusPill value={String(row.isActive)} map={SERVICE_STATUS} labels={labels} /> },
            { key: 'actions', header: '', align: 'end', render: (row) => (
              <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                <button className="btn sm" onClick={() => { save.reset(); setForm(row); setModal('edit'); }}>{t('Edit', 'تعديل')}</button>
                <button
                  className={`btn sm ${row.isActive ? 'danger' : ''}`}
                  onClick={() => toggle(row)}
                >
                  {row.isActive ? t('Deactivate', 'تعطيل') : t('Activate', 'تفعيل')}
                </button>
              </div>
            )},
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No services found.', 'لا توجد خدمات.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Service', 'خدمة جديدة') : t('Edit Service', 'تعديل الخدمة')}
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
          submitLabel={t('Save Service', 'حفظ الخدمة')}
          labels={labels}
        />
      </Modal>
    </>
  );
}
