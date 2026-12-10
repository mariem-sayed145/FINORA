import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import StatusPill from '../components/StatusPill.jsx';
import { normalizePage } from '../lib/pagination.js';
import { genIdempotencyKey, toHumanDate, toDateOnly, toCurrency } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const STATUS = {
  Pending: { cls: 'amber', en: 'Pending', ar: 'معلقة' },
  Completed: { cls: 'green', en: 'Completed', ar: 'مكتملة' },
  Failed: { cls: 'red', en: 'Failed', ar: 'فاشلة' },
  Reversed: { cls: 'gray', en: 'Reversed', ar: 'معكوسة' },
};

const METHOD = {
  Cash: { en: 'Cash', ar: 'نقدي' },
  BankTransfer: { en: 'Bank Transfer', ar: 'تحويل بنكي' },
  Card: { en: 'Card', ar: 'بطاقة' },
  Other: { en: 'Other', ar: 'أخرى' },
};

const FILTERS = ['All', 'Completed', 'Reversed', 'Pending', 'Failed'];

export default function Payments({ labels }) {
  const t = labels.get;
  const [filter, setFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(false);
  const [confirm, setConfirm] = useState(null);
  const [reverseReason, setReverseReason] = useState('');
  const [reverseDate, setReverseDate] = useState(() => toDateOnly(new Date()));
  const [form, setForm] = useState({});

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter !== 'All') params.Status = filter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/payments', { params });
    },
    [page, filter, search],
  );
  const invoices = useAsync(
    () => api.get('/invoices', { params: { PageNumber: 1, PageSize: 100 } }),
    [],
  );
  const meta = normalizePage(list.data);

  const invoiceList = normalizePage(invoices.data).items ?? [];
  const openInvoices = invoiceList.filter(
    (i) => Number(i.remainingBalance) > 0 && !['Draft', 'Cancelled'].includes(i.status),
  );
  const invoiceOptions = openInvoices.map((i) => ({
    value: i.id,
    label: `${i.invoiceNumber} · ${t('Remaining', 'المتبقي')} ${toCurrency(i.remainingBalance)}`,
  }));

  const invoiceNumbers = Object.fromEntries(invoiceList.map((i) => [i.id, i.invoiceNumber]));
  const invoiceLabel = (id) =>
    invoiceNumbers[id] ?? (id ? `${String(id).slice(0, 8)}…` : '—');

  const record = useMutation((body) =>
    api.post(`/invoices/${form.invoiceId}/payments`, body, {
      headers: { 'Idempotency-Key': genIdempotencyKey() },
    }),
  );

  const reverse = useMutation((payment) =>
    api.post(
      `/payments/${payment.id}/reverse`,
      {
        reason: reverseReason.trim(),
        reversalDate: reverseDate || toDateOnly(new Date()),
        version: payment.version,
      },
      { headers: { 'Idempotency-Key': genIdempotencyKey() } },
    ),
  );

  async function submit(values) {
    try {
      await record.mutate({
        amount: Number(values.amount),
        paymentDate: values.paymentDate,
        method: values.method,
        reference: values.reference?.trim() || null,
      });
      setModal(false);
      list.reload();
      invoices.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function reverseAction() {
    if (!confirm || !reverseReason.trim()) {
      notifyError(t('Reversal reason is required.', 'سبب العكس مطلوب.'));
      return;
    }
    try {
      await reverse.mutate(confirm);
      setConfirm(null);
      setReverseReason('');
      list.reload();
      invoices.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const selectedInvoice = openInvoices.find((i) => i.id === form.invoiceId);

  const schema = [
    { name: 'invoiceId', label: t('Invoice', 'الفاتورة'), type: 'select', options: invoiceOptions, required: true },
    {
      name: 'amount',
      label: t('Amount', 'المبلغ'),
      type: 'number',
      min: 0.01,
      step: 0.01,
      required: true,
      hint: selectedInvoice
        ? `${t('Remaining balance', 'الرصيد المتبقي')}: ${toCurrency(selectedInvoice.remainingBalance)}`
        : t('Select an invoice first.', 'اختر فاتورة أولاً.'),
    },
    { name: 'paymentDate', label: t('Payment Date', 'تاريخ الدفع'), type: 'date', required: true },
    {
      name: 'method',
      label: t('Method', 'طريقة الدفع'),
      type: 'select',
      options: Object.keys(METHOD).map((m) => ({ value: m, en: METHOD[m].en, ar: METHOD[m].ar })),
      required: true,
    },
    {
      name: 'reference',
      label: t('Reference', 'المرجع'),
      note: t('Overpayment is rejected (422).', 'الدفع الزائد مرفوض (422).'),
    },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Payments', 'المدفوعات')}</h1>
          <div className="page-sub">{t('Recorded payments and reversals.', 'المدفوعات المسجلة والمعكوسات.')}</div>
        </div>
        <div className="head-actions">
          <button
            className="btn primary"
            onClick={() => {
              record.reset();
              setForm({ paymentDate: toDateOnly(new Date()) });
              setModal(true);
            }}
          >
            + {t('Record Payment', 'تسجيل دفعة')}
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
          placeholder={t('Search reference…', 'ابحث بالمرجع…')}
          aria-label={t('Search payments', 'بحث المدفوعات')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            {
              key: 'paymentReference',
              header: t('Payment #', 'رقم الدفعة'),
              className: 'mono',
              render: (r) => r.paymentReference || '—',
            },
            {
              key: 'reference',
              header: t('Bank Reference', 'المرجع البنكي'),
              className: 'muted',
              render: (r) => r.reference || '—',
            },
            {
              key: 'invoiceId',
              header: t('Invoice', 'الفاتورة'),
              className: 'mono',
              render: (r) => r.invoiceNumber ?? invoiceLabel(r.invoiceId),
            },
            { key: 'amount', header: t('Amount', 'المبلغ'), align: 'end', render: (r) => toCurrency(r.amount) },
            {
              key: 'method',
              header: t('Method', 'طريقة الدفع'),
              render: (r) => t(METHOD[r.method]?.en ?? r.method, METHOD[r.method]?.ar ?? r.method),
            },
            { key: 'paymentDate', header: t('Date', 'التاريخ'), render: (r) => toHumanDate(r.paymentDate) },
            {
              key: 'status',
              header: t('Status', 'الحالة'),
              render: (r) => <StatusPill value={r.status} map={STATUS} labels={labels} />,
            },
            {
              key: 'actions',
              header: '',
              align: 'end',
              render: (r) =>
                r.status !== 'Reversed' ? (
                  <button
                    className="btn sm danger"
                    onClick={() => {
                      reverse.reset();
                      setReverseReason('');
                      setReverseDate(toDateOnly(new Date()));
                      setConfirm(r);
                    }}
                  >
                    {t('Reverse', 'عكس')}
                  </button>
                ) : null,
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No payments found.', 'لا توجد مدفوعات.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={modal}
        title={t('Record Payment', 'تسجيل دفعة')}
        onClose={() => setModal(false)}
        size="sm"
        loading={record.loading}
        footer={<CancelButton onClose={() => setModal(false)} labels={labels} />}
      >
        {record.error && <div className="err-box" style={{ marginBottom: 12 }}>{record.error}</div>}
        <Form
          schema={schema}
          values={form}
          onChange={(k, v) => setForm((f) => ({ ...f, [k]: v }))}
          onSubmit={submit}
          submitLabel={t('Record', 'تسجيل')}
          labels={labels}
        />
      </Modal>

      <Modal
        open={!!confirm}
        title={t('Reverse Payment', 'عكس الدفعة')}
        onClose={() => setConfirm(null)}
        size="sm"
        loading={reverse.loading}
        footer={
          <>
            <CancelButton onClose={() => setConfirm(null)} labels={labels} />
            <button
              className="btn danger"
              type="button"
              disabled={reverse.loading || !reverseReason.trim()}
              onClick={reverseAction}
            >
              {t('Reverse', 'عكس')}
            </button>
          </>
        }
      >
        <div className="note" style={{ marginBottom: 12 }}>
          {t(
            'A compensating payment record is created; the original is marked Reversed.',
            'يتم إنشاء سجل دفعة معاكس؛ ويُعلَّم الأصلي كمعكوس.',
          )}
        </div>
        <div className="field">
          <label htmlFor="reverse-payment-date">{t('Reversal Date', 'تاريخ العكس')}</label>
          <input
            id="reverse-payment-date"
            type="date"
            value={reverseDate}
            onChange={(e) => setReverseDate(e.target.value)}
          />
        </div>
        <div className="field" style={{ marginBottom: 0 }}>
          <label htmlFor="reverse-payment-reason">{t('Reason for reversal', 'سبب العكس')} *</label>
          <textarea
            id="reverse-payment-reason"
            value={reverseReason}
            maxLength={2000}
            onChange={(e) => setReverseReason(e.target.value)}
          />
        </div>
      </Modal>
    </>
  );
}
