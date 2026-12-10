import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import StatusPill from '../components/StatusPill.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDate, toDateOnly, toCurrency } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const STATUS = {
  Draft: { cls: 'gray', en: 'Draft', ar: 'مسودة' },
  Submitted: { cls: 'amber', en: 'Submitted', ar: 'مُقدّمة' },
  Approved: { cls: 'green', en: 'Approved', ar: 'معتمدة' },
  Rejected: { cls: 'red', en: 'Rejected', ar: 'مرفوضة' },
  Paid: { cls: 'blue', en: 'Paid', ar: 'مدفوعة' },
};

const FILTERS = ['All', 'Submitted', 'Approved', 'Rejected', 'Paid'];

export default function Expenses({ labels }) {
  const t = labels.get;
  const [filter, setFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | item
  const [form, setForm] = useState({});
  const [rejectItem, setRejectItem] = useState(null);
  const [rejectReason, setRejectReason] = useState('');

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter !== 'All') params.Status = filter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/expenses', { params });
    },
    [filter, search, page],
  );
  const categories = useAsync(() => api.get('/expense-categories', { params: { PageNumber: 1, PageSize: 100 } }), []);
  const employees = useAsync(() => api.get('/employees', { params: { PageNumber: 1, PageSize: 100, IsActive: true } }), []);
  const meta = normalizePage(list.data);

  const allCategories = normalizePage(categories.data).items ?? [];
  const categoryOptions = allCategories
    .filter((c) => c.isActive || c.id === form.categoryId)
    .map((c) => ({
      value: c.id,
      label: `${c.code} · ${c.name}${c.isActive ? '' : ` (${t('Inactive', 'غير نشطة')})`}`,
    }));
  const categoryLabelMap = Object.fromEntries(
    allCategories.map((c) => [c.id, `${c.code} · ${c.name}`]),
  );
  const employeeOptions = (normalizePage(employees.data).items ?? []).map((e) => ({
    value: e.id,
    label: e.fullName,
  }));

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/expenses', body);
    return api.put(`/expenses/${form.id}`, { ...body, version: form.version });
  });

  async function submit(values) {
    try {
      await save.mutate({
        description: values.description?.trim(),
        amount: Number(values.amount),
        expenseDate: values.expenseDate,
        categoryId: values.categoryId,
        employeeId: values.employeeId || null,
      });
      setModal(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function approve(expense) {
    try {
      await api.post(`/expenses/${expense.id}/approve`, { version: expense.version });
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function submitReject() {
    if (!rejectItem || !rejectReason.trim()) {
      notifyError(t('Rejection reason is required.', 'سبب الرفض مطلوب.'));
      return;
    }
    try {
      await api.post(`/expenses/${rejectItem.id}/reject`, {
        version: rejectItem.version,
        reason: rejectReason.trim(),
      });
      setRejectItem(null);
      setRejectReason('');
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const schema = [
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea', required: true, maxLength: 500 },
    { name: 'amount', label: t('Amount', 'المبلغ'), type: 'number', min: 0.01, step: 0.01, required: true },
    { name: 'expenseDate', label: t('Date', 'التاريخ'), type: 'date', required: true },
    {
      name: 'categoryId',
      label: t('Category', 'الفئة'),
      type: 'select',
      options: categoryOptions,
      required: true,
      note: t('Only active categories are accepted.', 'تُقبل الفئات النشطة فقط.'),
    },
    { name: 'employeeId', label: t('Employee (optional)', 'الموظف (اختياري)'), type: 'select', options: employeeOptions },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Expenses', 'المصروفات')}</h1>
          <div className="page-sub">{t('Submit and approve business expenses.', 'تقديم واعتماد مصروفات العمل.')}</div>
        </div>
        <div className="head-actions">
          <button
            className="btn primary"
            onClick={() => {
              save.reset();
              setForm({ expenseDate: toDateOnly(new Date()) });
              setModal('create');
            }}
          >
            + {t('New Expense', 'مصروف جديد')}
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
          placeholder={t('Search description…', 'ابحث في الوصف…')}
          aria-label={t('Search expenses', 'بحث المصروفات')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            {
              key: 'referenceNumber',
              header: t('Reference', 'المرجع'),
              className: 'mono',
              render: (r) => r.referenceNumber ?? '—',
            },
            { key: 'description', header: t('Description', 'الوصف') },
            {
              key: 'categoryId',
              header: t('Category', 'الفئة'),
              render: (r) => categoryLabelMap[r.categoryId] ?? '—',
            },
            { key: 'amount', header: t('Amount', 'المبلغ'), align: 'end', render: (r) => toCurrency(r.amount) },
            { key: 'expenseDate', header: t('Date', 'التاريخ'), render: (r) => toHumanDate(r.expenseDate) },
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
                  {r.status === 'Submitted' && (
                    <>
                      <button className="btn sm" onClick={() => approve(r)}>
                        ✓ {t('Approve', 'اعتماد')}
                      </button>
                      <button
                        className="btn sm danger"
                        onClick={() => {
                          setRejectReason('');
                          setRejectItem(r);
                        }}
                      >
                        ✗ {t('Reject', 'رفض')}
                      </button>
                    </>
                  )}
                  {r.status !== 'Rejected' && (
                    <button
                      className="btn sm"
                      onClick={() => {
                        save.reset();
                        setForm({ ...r, employeeId: r.employeeId ?? '' });
                        setModal(r);
                      }}
                    >
                      {t('Edit', 'تعديل')}
                    </button>
                  )}
                </div>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No expenses found.', 'لا توجد مصروفات.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Expense', 'مصروف جديد') : t('Edit Expense', 'تعديل مصروف')}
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
          submitLabel={modal === 'create' ? t('Submit', 'تقديم') : t('Save', 'حفظ')}
          labels={labels}
        />
      </Modal>

      <Modal
        open={!!rejectItem}
        title={t('Reject Expense', 'رفض المصروف')}
        onClose={() => setRejectItem(null)}
        size="sm"
        footer={
          <>
            <CancelButton onClose={() => setRejectItem(null)} labels={labels} />
            <button
              className="btn danger"
              type="button"
              disabled={!rejectReason.trim()}
              onClick={submitReject}
            >
              {t('Reject', 'رفض')}
            </button>
          </>
        }
      >
        <div className="note" style={{ marginBottom: 12 }}>
          {t('Rejected expenses become read-only.', 'المصروفات المرفوضة تصبح للقراءة فقط.')}
        </div>
        <div className="field" style={{ marginBottom: 0 }}>
          <label htmlFor="expense-reject-reason">{t('Rejection reason', 'سبب الرفض')} *</label>
          <textarea
            id="expense-reject-reason"
            value={rejectReason}
            maxLength={2000}
            onChange={(e) => setRejectReason(e.target.value)}
          />
        </div>
      </Modal>
    </>
  );
}
