import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import ConfirmDialog from '../components/ConfirmDialog.jsx';
import Pagination from '../components/Pagination.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDate } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const TYPE = {
  Contract: { color: '#102D69', label: 'CNT' },
  Invoice: { color: '#2563EB', label: 'INV' },
  Report: { color: '#22C1D6', label: 'RPT' },
  Other: { color: '#2EC4C9', label: 'DOC' },
};

const ENTITY_TYPES = [
  { value: 'Contract', en: 'Contract', ar: 'عقد' },
  { value: 'Client', en: 'Client', ar: 'عميل' },
  { value: 'Invoice', en: 'Invoice', ar: 'فاتورة' },
  { value: 'Expense', en: 'Expense', ar: 'مصروف' },
  { value: 'Assignment', en: 'Assignment', ar: 'تكليف' },
];

export default function Documents({ labels }) {
  const t = labels.get;
  const [entityType, setEntityType] = useState('Contract');
  const [entityId, setEntityId] = useState('');
  const [page, setPage] = useState(1);
  const [uploadOpen, setUploadOpen] = useState(false);
  const [editDoc, setEditDoc] = useState(null);
  const [editForm, setEditForm] = useState({});
  const [confirm, setConfirm] = useState(null);

  const contracts = useAsync(() => api.get('/contracts', { params: { PageSize: 100 } }), []);
  const clients = useAsync(() => api.get('/clients', { params: { PageSize: 100 } }), []);
  const invoices = useAsync(() => api.get('/invoices', { params: { PageSize: 100 } }), []);
  const expenses = useAsync(() => api.get('/expenses', { params: { PageSize: 100 } }), []);
  const assignments = useAsync(() => api.get('/assignments', { params: { PageSize: 100 } }), []);

  const optionsByType = {
    Contract: (normalizePage(contracts.data).items ?? []).map((c) => ({
      value: c.id,
      label: `${c.contractNumber} · ${c.title}`,
    })),
    Client: (normalizePage(clients.data).items ?? []).map((c) => ({
      value: c.id,
      label: c.name,
    })),
    Invoice: (normalizePage(invoices.data).items ?? []).map((i) => ({
      value: i.id,
      label: i.invoiceNumber,
    })),
    Expense: (normalizePage(expenses.data).items ?? []).map((e) => ({
      value: e.id,
      label: `${e.referenceNumber} · ${e.description}`,
    })),
    Assignment: (normalizePage(assignments.data).items ?? []).map((a) => ({
      value: a.id,
      label: a.name,
    })),
  };

  const entityOptions = optionsByType[entityType] ?? [];
  const effectiveEntityId = entityId || entityOptions[0]?.value || '';

  const list = useAsync(
    () =>
      effectiveEntityId
        ? api.get('/documents', {
            params: { entityType, entityId: effectiveEntityId, PageNumber: page, PageSize: 12 },
          })
        : Promise.resolve({ items: [], totalCount: 0 }),
    [entityType, effectiveEntityId, page],
  );
  const meta = normalizePage(list.data);
  const rows = meta.items;

  const upload = useMutation((formData) =>
    api.post('/documents', formData),
  );

  const updateMeta = useMutation((values) =>
    api.put(`/documents/${editDoc.id}`, {
      name: values.name?.trim(),
      category: values.category,
      description: values.description?.trim() ?? '',
    }),
  );

  async function submit(e) {
    e.preventDefault();
    const file = e.target.elements.file?.files?.[0];
    if (!file) return;

    const targetEntity = e.target.elements.entityId.value || effectiveEntityId;
    if (!targetEntity) {
      notifyError(t('Select or create a record first so the document has an entity to attach to.', 'اختر سجلاً أولاً لربط المستند به.'));
      return;
    }

    const fd = new FormData();
    fd.append('file', file);
    fd.append('category', e.target.elements.category.value || 'Other');
    fd.append('entityType', entityType);
    fd.append('entityId', targetEntity);
    if (e.target.elements.description.value) {
      fd.append('description', e.target.elements.description.value);
    }

    try {
      await upload.mutate(fd);
      setUploadOpen(false);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function saveEdit(values) {
    try {
      await updateMeta.mutate(values);
      setEditDoc(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function download(doc) {
    try {
      const res = await api.get(`/documents/${doc.id}/content`, { responseType: 'blob' });
      const url = URL.createObjectURL(res);
      const a = document.createElement('a');
      a.href = url;
      a.download = doc.name ?? 'document';
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function removeDoc() {
    try {
      await api.delete(`/documents/${confirm.id}`);
      setConfirm(null);
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Documents', 'المستندات')}</h1>
          <div className="page-sub">{t('Files attached to business entities.', 'الملفات المرفقة بكيانات العمل.')}</div>
        </div>
        <div className="head-actions">
          <button
            className="btn primary"
            disabled={!effectiveEntityId}
            onClick={() => { upload.reset(); setUploadOpen(true); }}
          >
            + {t('Upload', 'رفع مستند')}
          </button>
        </div>
      </div>

      <div className="filters">
        <select
          value={entityType}
          onChange={(e) => { setEntityType(e.target.value); setEntityId(''); setPage(1); }}
          aria-label={t('Entity type', 'نوع الكيان')}
        >
          {ENTITY_TYPES.map((et) => (
            <option key={et.value} value={et.value}>{t(et.en, et.ar)}</option>
          ))}
        </select>

        <select
          value={effectiveEntityId}
          onChange={(e) => { setEntityId(e.target.value); setPage(1); }}
          aria-label={t('Select record', 'اختر السجل')}
        >
          {entityOptions.length === 0 ? (
            <option value="">{t('No records available', 'لا توجد سجلات متاحة')}</option>
          ) : (
            entityOptions.map((c) => (
              <option key={c.value} value={c.value}>{c.label}</option>
            ))
          )}
        </select>
      </div>

      <div className="card">
        {list.loading && <div className="skeleton" style={{ height: 180 }} />}
        {list.error && <div className="err-box">{list.error}</div>}

        {!list.loading && !list.error && rows.length === 0 && (
          <div className="empty">{t('No documents found for this record.', 'لا توجد مستندات لهذا السجل.')}</div>
        )}

        {!list.loading && !list.error && rows.length > 0 && (
          <div className="file-grid">
            {rows.map((d) => {
              const ty = TYPE[d.category] ?? TYPE.Other;
              return (
                <div className="file" key={d.id}>
                  <span
                    className="file-ico"
                    style={{ background: `linear-gradient(135deg, ${ty.color}, ${ty.color}99)` }}
                  >
                    {ty.label}
                  </span>
                  <div className="nm">{d.name}</div>
                  {d.description && <div className="mt muted">{d.description}</div>}
                  <div className="mt muted">
                    {toHumanDate(d.uploadedAt)}
                    {d.sizeBytes ? ` · ${(d.sizeBytes / 1024).toFixed(0)} KB` : ''}
                  </div>
                  <div style={{ display: 'flex', gap: 6, marginTop: 'auto', paddingTop: 6 }}>
                    <button className="btn sm" onClick={() => download(d)}>
                      ↓ {t('Download', 'تنزيل')}
                    </button>
                    <button
                      className="btn sm"
                      onClick={() => {
                        updateMeta.reset();
                        setEditForm({ name: d.name, category: d.category, description: d.description ?? '' });
                        setEditDoc(d);
                      }}
                    >
                      {t('Edit', 'تعديل')}
                    </button>
                    <button className="btn sm danger" onClick={() => setConfirm(d)} aria-label={t('Delete', 'حذف')}>
                      ✕
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        )}
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={uploadOpen}
        title={t('Upload Document', 'رفع مستند')}
        onClose={() => setUploadOpen(false)}
        size="sm"
        loading={upload.loading}
        footer={<CancelButton onClose={() => setUploadOpen(false)} labels={labels} />}
      >
        {upload.error && <div className="err-box" style={{ marginBottom: 12 }}>{upload.error}</div>}
        <form onSubmit={submit}>
          <div className="field">
            <label htmlFor="doc-file">{t('File (max 10 MB)', 'الملف (حد أقصى 10 ميجابايت)')}</label>
            <input id="doc-file" type="file" name="file" required />
            <span className="muted" style={{ fontSize: 10.5 }}>
              {t('Allowed: .pdf, .doc, .docx, .xls, .xlsx, .png, .jpg, .jpeg, .txt', 'الامتدادات المسموحة: pdf, doc, docx, xls, xlsx, png, jpg, txt')}
            </span>
          </div>
          <div className="field">
            <label htmlFor="doc-category">{t('Category', 'الفئة')}</label>
            <select id="doc-category" name="category" defaultValue="Other">
              {Object.keys(TYPE).map((k) => (
                <option key={k} value={k}>{k}</option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="doc-entity">{t('Record', 'السجل')}</label>
            <select id="doc-entity" name="entityId" defaultValue={effectiveEntityId}>
              {entityOptions.map((c) => (
                <option key={c.value} value={c.value}>{c.label}</option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="doc-desc">{t('Description', 'الوصف')}</label>
            <textarea id="doc-desc" name="description" />
          </div>
          <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
            <button className="btn primary" type="submit" disabled={upload.loading}>
              {upload.loading ? t('Uploading…', 'جارٍ الرفع…') : t('Upload', 'رفع')}
            </button>
          </div>
        </form>
      </Modal>

      <Modal
        open={!!editDoc}
        title={t('Edit Document Details', 'تعديل بيانات المستند')}
        onClose={() => setEditDoc(null)}
        size="sm"
        loading={updateMeta.loading}
        footer={<CancelButton onClose={() => setEditDoc(null)} labels={labels} />}
      >
        {updateMeta.error && <div className="err-box" style={{ marginBottom: 12 }}>{updateMeta.error}</div>}
        <Form
          schema={[
            { name: 'name', label: t('File Name', 'اسم الملف'), required: true },
            {
              name: 'category',
              label: t('Category', 'الفئة'),
              type: 'select',
              options: Object.keys(TYPE).map((k) => ({ value: k, label: k })),
              required: true,
            },
            { name: 'description', label: t('Description', 'الوصف'), type: 'textarea' },
          ]}
          values={editForm}
          onChange={(k, v) => setEditForm((prev) => ({ ...prev, [k]: v }))}
          onSubmit={saveEdit}
          submitLabel={t('Save', 'حفظ')}
          labels={labels}
        />
      </Modal>

      <ConfirmDialog
        open={!!confirm}
        title={t('Delete Document', 'حذف مستند')}
        message={t('This removes the file and its associations.', 'يحذف الملف وارتباطاته.')}
        confirmLabel={t('Delete', 'حذف')}
        onConfirm={removeDoc}
        onClose={() => setConfirm(null)}
        labels={labels}
      />
    </>
  );
}
