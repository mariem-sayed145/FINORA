import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import ConfirmDialog from '../components/ConfirmDialog.jsx';
import { normalizePage } from '../lib/pagination.js';
import { notifyError, notifySuccess } from '../lib/toast.js';

const FILTERS = [
  { key: 'All', en: 'All', ar: 'الكل' },
  { key: 'active', en: 'Active', ar: 'نشط' },
  { key: 'inactive', en: 'Inactive', ar: 'غير نشط' },
];

const nullIfBlank = (v) => (typeof v === 'string' && !v.trim() ? null : v);

export default function Clients({ labels }) {
  const t = labels.get;
  const [filter, setFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | client
  const [form, setForm] = useState({});
  const [deleteTarget, setDeleteTarget] = useState(null);

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter !== 'All') params.Status = filter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/clients', { params });
    },
    [filter, search, page],
  );
  const meta = normalizePage(list.data);

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/clients', body);
    return api.put(`/clients/${form.id}`, { ...body, version: form.version });
  });

  const remove = useMutation((id) => api.delete(`/clients/${id}`));

  async function submit(values) {
    try {
      const payload = {
        name: values.name?.trim(),
        identifier: nullIfBlank(values.identifier),
        email: nullIfBlank(values.email),
        phone: nullIfBlank(values.phone),
        address: nullIfBlank(values.address),
        ...(modal === 'create' ? { industry: nullIfBlank(values.industry) } : {}),
      };
      await save.mutate(payload);
      setModal(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function toggle(client, action) {
    try {
      await api.post(`/clients/${client.id}/${action}`);
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function confirmDelete() {
    if (!deleteTarget) return;
    try {
      await remove.mutate(deleteTarget.id);
      notifySuccess(t('Client deleted.', 'تم حذف العميل.'));
      setDeleteTarget(null);
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const schema = [
    { name: 'name', label: t('Company Name', 'اسم الشركة'), required: true, maxLength: 200 },
    {
      name: 'identifier',
      label: t('Identifier', 'المعرّف'),
      maxLength: 50,
      note: t('Unique registration identifier.', 'معرّف تسجيل فريد.'),
    },
    { name: 'email', label: t('Email', 'البريد'), type: 'email', maxLength: 256 },
    { name: 'phone', label: t('Phone', 'الهاتف'), maxLength: 30 },
    ...(modal === 'create' ? [{ name: 'industry', label: t('Industry', 'الصناعة'), maxLength: 100 }] : []),
    { name: 'address', label: t('Address', 'العنوان'), type: 'textarea', maxLength: 1000 },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Clients', 'العملاء')}</h1>
          <div className="page-sub">{t('Client directory and status.', 'دليل العملاء والحالة.')}</div>
        </div>
        <div className="head-actions">
          <button className="btn primary" onClick={() => { save.reset(); setForm({}); setModal('create'); }}>
            + {t('New Client', 'عميل جديد')}
          </button>
        </div>
      </div>

      <div className="filters">
        <div className="chips" style={{ marginBottom: 0 }}>
          {FILTERS.map((f) => (
            <button
              key={f.key}
              className={`chip ${filter === f.key ? 'on' : ''}`}
              onClick={() => { setFilter(f.key); setPage(1); }}
            >
              {t(f.en, f.ar)}
            </button>
          ))}
        </div>
        <input
          type="search"
          value={search}
          onChange={(e) => { setSearch(e.target.value); setPage(1); }}
          placeholder={t('Search name, identifier, email…', 'ابحث بالاسم أو المعرّف أو البريد…')}
          aria-label={t('Search clients', 'بحث العملاء')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'name', header: t('Name', 'الاسم') },
            {
              key: 'identifier',
              header: t('Identifier', 'المعرّف'),
              className: 'mono',
              render: (r) => r.identifier ?? '—',
            },
            {
              key: 'email',
              header: t('Email', 'البريد'),
              className: 'mono',
              render: (r) => r.email ?? '—',
            },
            {
              key: 'contractCount',
              header: t('Contracts', 'العقود'),
              align: 'end',
              render: (r) => r.contractCount ?? 0,
            },
            {
              key: 'invoiceCount',
              header: t('Invoices', 'الفواتير'),
              align: 'end',
              render: (r) => r.invoiceCount ?? 0,
            },
            {
              key: 'isActive',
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
                  <button className="btn sm" onClick={() => { save.reset(); setForm(r); setModal(r); }}>
                    {t('Edit', 'تعديل')}
                  </button>
                  <button
                    className={`btn sm ${r.isActive ? 'danger' : ''}`}
                    onClick={() => toggle(r, r.isActive ? 'deactivate' : 'activate')}
                  >
                    {r.isActive ? t('Deactivate', 'تعطيل') : t('Activate', 'تفعيل')}
                  </button>
                  <button className="btn sm danger" onClick={() => setDeleteTarget(r)}>
                    {t('Delete', 'حذف')}
                  </button>
                </div>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No clients found.', 'لا يوجد عملاء.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Client', 'عميل جديد') : t('Edit Client', 'تعديل عميل')}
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

      <ConfirmDialog
        open={!!deleteTarget}
        title={t('Delete Client', 'حذف العميل')}
        message={t(
          'Clients with existing contracts, invoices, or opportunities cannot be deleted.',
          'لا يمكن حذف العملاء الذين لديهم عقود أو فواتير أو فرص بيع مرتبطة.',
        )}
        confirmLabel={t('Delete', 'حذف')}
        loading={remove.loading}
        onConfirm={confirmDelete}
        onClose={() => setDeleteTarget(null)}
        labels={labels}
      />
    </>
  );
}
