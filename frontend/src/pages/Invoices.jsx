import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import ConfirmDialog from '../components/ConfirmDialog.jsx';
import StatusPill from '../components/StatusPill.jsx';
import { normalizePage } from '../lib/pagination.js';
import { genIdempotencyKey, toHumanDate, toDateOnly, toCurrency } from '../lib/http.js';
import { notifyError, notifySuccess } from '../lib/toast.js';

const STATUS = {
  Draft: { cls: 'gray', en: 'Draft', ar: 'مسودة' },
  Issued: { cls: 'blue', en: 'Issued', ar: 'صادرة' },
  PartiallyPaid: { cls: 'amber', en: 'Partially Paid', ar: 'مدفوعة جزئياً' },
  Paid: { cls: 'green', en: 'Paid', ar: 'مدفوعة' },
  Overdue: { cls: 'red', en: 'Overdue', ar: 'متأخرة' },
  Cancelled: { cls: 'gray', en: 'Cancelled', ar: 'ملغاة' },
};

const FILTERS = ['All', 'Draft', 'Issued', 'PartiallyPaid', 'Paid', 'Overdue', 'Cancelled'];
const CREDITABLE_STATUSES = ['Issued', 'PartiallyPaid', 'Overdue'];

export default function Invoices({ labels }) {
  const t = labels.get;
  const [filter, setFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | 'edit'
  const [form, setForm] = useState({ lines: [] });
  const [confirm, setConfirm] = useState(null); // { kind: 'issue'|'cancel'|'credit', invoice }
  const [cancelReason, setCancelReason] = useState('');
  const [detailInvoice, setDetailInvoice] = useState(null);

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter !== 'All') params.Status = filter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/invoices', { params });
    },
    [filter, search, page],
  );
  const clients = useAsync(() => api.get('/clients', { params: { PageSize: 100 } }), []);
  const detailPayments = useAsync(
    () => (detailInvoice ? api.get(`/invoices/${detailInvoice.id}/payments`, { params: { PageSize: 50 } }) : Promise.resolve(null)),
    [detailInvoice?.id],
  );
  const detailJournals = useAsync(
    () => (detailInvoice ? api.get(`/invoices/${detailInvoice.id}/journal-entries`) : Promise.resolve([])),
    [detailInvoice?.id],
  );

  const meta = normalizePage(list.data);
  const clientOptions = (normalizePage(clients.data).items ?? []).map((c) => ({
    value: c.id,
    label: c.name ?? c.legalName ?? c.identifier,
  }));

  const saveInvoice = useMutation((body) => {
    if (modal === 'edit') {
      return api.put(`/invoices/${form.id}`, {
        dueDate: body.dueDate,
        taxAmount: Number(body.taxAmount) || 0,
        discountAmount: Number(body.discountAmount) || 0,
        notes: body.notes?.trim() || null,
        version: form.version,
      });
    }
    return api.post('/invoices', body, { headers: { 'Idempotency-Key': genIdempotencyKey() } });
  });

  async function submit(values) {
    try {
      if (modal === 'create') {
        const cleanLines = (form.lines ?? [])
          .filter((l) => l.description?.trim() && Number(l.quantity) > 0)
          .map((l) => ({
            description: l.description.trim(),
            quantity: Number(l.quantity),
            unitPrice: Number(l.unitPrice) || 0,
          }));
        await saveInvoice.mutate({
          clientId: values.clientId,
          dueDate: values.dueDate,
          taxAmount: Number(values.taxAmount) || 0,
          discountAmount: Number(values.discountAmount) || 0,
          notes: values.notes?.trim() || null,
          lines: cleanLines,
        });
      } else {
        await saveInvoice.mutate(values);
      }
      setModal(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function issueAction(inv) {
    try {
      await api.post(
        `/invoices/${inv.id}/issue`,
        {
          issueDate: toDateOnly(new Date()),
          dueDate: inv.dueDate,
          version: inv.version,
        },
        { headers: { 'Idempotency-Key': genIdempotencyKey() } },
      );
      setConfirm(null);
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function cancelAction(inv) {
    if (!cancelReason.trim()) {
      notifyError(t('Cancellation reason is required.', 'سبب الإلغاء مطلوب.'));
      return;
    }
    try {
      await api.post(
        `/invoices/${inv.id}/cancel`,
        { reason: cancelReason.trim(), version: inv.version },
        { headers: { 'Idempotency-Key': genIdempotencyKey() } },
      );
      setConfirm(null);
      setCancelReason('');
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function creditAction(inv, { reason, amount }) {
    try {
      const credit = await api.post(
        `/invoices/${inv.id}/credit`,
        {
          reason: reason.trim(),
          amount: Number(amount),
          creditDate: toDateOnly(new Date()),
          version: inv.version,
        },
        { headers: { 'Idempotency-Key': genIdempotencyKey() } },
      );
      notifySuccess(
        credit?.reference
          ? `${t('Credit note issued:', 'تم إصدار إشعار دائن:')} ${credit.reference}`
          : t('Credit note issued.', 'تم إصدار إشعار دائن.'),
      );
      setConfirm(null);
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  /* ---- Draft lines management when editing an existing draft ---- */
  async function addDraftLine(line) {
    if (!form.id || !line.description?.trim() || Number(line.quantity) <= 0) return;
    try {
      const updated = await api.post(`/invoices/${form.id}/lines`, {
        description: line.description.trim(),
        quantity: Number(line.quantity),
        unitPrice: Number(line.unitPrice) || 0,
      });
      setForm((prev) => ({ ...updated, lines: updated.lines ?? prev.lines }));
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function removeDraftLine(lineId) {
    if (!form.id) return;
    try {
      const updated = await api.delete(`/invoices/${form.id}/lines/${lineId}`, {
        params: { version: form.version },
      });
      setForm((prev) => ({ ...updated, lines: updated.lines ?? prev.lines }));
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  function addLine() {
    setForm((f) => ({ ...f, lines: [...(f.lines ?? []), { description: '', quantity: 1, unitPrice: 0 }] }));
  }
  function updateLine(i, key, val) {
    setForm((f) => {
      const lines = [...(f.lines ?? [])];
      const next =
        key === 'quantity' || key === 'unitPrice'
          ? Math.max(0, Number(val) || 0)
          : val;
      lines[i] = { ...lines[i], [key]: next };
      return { ...f, lines };
    });
  }
  function removeLine(i) {
    setForm((f) => ({ ...f, lines: (f.lines ?? []).filter((_, idx) => idx !== i) }));
  }

  const subtotal = (form.lines ?? [])
    .filter((l) => l.description)
    .reduce((s, l) => s + (Number(l.quantity) || 0) * (Number(l.unitPrice) || 0), 0);
  const tax = Number(form.taxAmount) || 0;
  const discount = Number(form.discountAmount) || 0;
  const total = Math.max(0, subtotal + tax - discount);

  const schema = [
    ...(modal === 'create'
      ? [{ name: 'clientId', label: t('Client', 'العميل'), type: 'select', options: clientOptions, required: true }]
      : []),
    { name: 'dueDate', label: t('Due Date', 'تاريخ الاستحقاق'), type: 'date', required: true },
    { name: 'taxAmount', label: t('Tax Amount', 'ضريبة'), type: 'number', min: 0, step: 0.01 },
    { name: 'discountAmount', label: t('Discount Amount', 'خصم'), type: 'number', min: 0, step: 0.01 },
    { name: 'notes', label: t('Notes', 'ملاحظات'), type: 'textarea', maxLength: 2000 },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Invoices', 'الفواتير')}</h1>
          <div className="page-sub">
            {t('Create, issue and track client invoices.', 'إنشاء وإصدار وتتبع فواتير العملاء.')}
          </div>
        </div>
        <div className="head-actions">
          <button
            className="btn primary"
            onClick={() => {
              saveInvoice.reset();
              setForm({ lines: [{ description: '', quantity: 1, unitPrice: 0 }] });
              setModal('create');
            }}
          >
            + {t('New Invoice', 'فاتورة جديدة')}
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
          placeholder={t('Search invoice #…', 'ابحث برقم الفاتورة…')}
          aria-label={t('Search invoices', 'بحث الفواتير')}
        />
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'invoiceNumber', header: t('Invoice #', 'رقم الفاتورة'), className: 'mono' },
            {
              key: 'clientId',
              header: t('Client', 'العميل'),
              render: (r) => clientOptions.find((c) => c.value === r.clientId)?.label ?? r.clientId,
            },
            { key: 'issueDate', header: t('Issue Date', 'تاريخ الإصدار'), render: (r) => toHumanDate(r.issueDate) },
            { key: 'dueDate', header: t('Due Date', 'تاريخ الاستحقاق'), render: (r) => toHumanDate(r.dueDate) },
            { key: 'total', header: t('Total', 'الإجمالي'), align: 'end', render: (r) => toCurrency(r.total) },
            {
              key: 'remainingBalance',
              header: t('Remaining', 'المتبقي'),
              align: 'end',
              render: (r) => toCurrency(r.remainingBalance),
            },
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
                  <button className="btn sm ghost" onClick={() => setDetailInvoice(r)}>
                    {t('View', 'عرض')}
                  </button>
                  {r.status === 'Draft' && (
                    <>
                      <button className="btn sm" onClick={() => { saveInvoice.reset(); setForm(r); setModal('edit'); }}>
                        {t('Edit', 'تعديل')}
                      </button>
                      <button className="btn sm" onClick={() => setConfirm({ kind: 'issue', invoice: r })}>
                        {t('Issue', 'إصدار')}
                      </button>
                    </>
                  )}
                  {CREDITABLE_STATUSES.includes(r.status) && Number(r.remainingBalance) > 0 && (
                    <button className="btn sm" onClick={() => setConfirm({ kind: 'credit', invoice: r })}>
                      {t('Credit', 'إشعار دائن')}
                    </button>
                  )}
                  {r.status === 'Issued' && Number(r.totalPaid ?? 0) === 0 && (
                    <button className="btn sm danger" onClick={() => { setCancelReason(''); setConfirm({ kind: 'cancel', invoice: r }); }}>
                      {t('Cancel', 'إلغاء')}
                    </button>
                  )}
                </div>
              ),
            },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No invoices found.', 'لا توجد فواتير.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Invoice', 'فاتورة جديدة') : `${t('Edit Draft', 'تعديل مسودة')} · ${form.invoiceNumber ?? ''}`}
        onClose={() => setModal(null)}
        size="xl"
        loading={saveInvoice.loading}
        footer={
          <>
            <CancelButton onClose={() => setModal(null)} labels={labels} />
            <button
              className="btn primary"
              type="button"
              disabled={saveInvoice.loading}
              onClick={() => {
                const missing = schema.filter((f) => f.required && !form[f.name]);
                const validLines = (form.lines ?? []).filter((l) => l.description?.trim() && Number(l.quantity) > 0);
                if (missing.length > 0 || (modal === 'create' && validLines.length === 0)) {
                  notifyError(
                    t(
                      'Fill required fields and add at least one line with quantity > 0.',
                      'أكمل الحقول المطلوبة وأضف بنداً واحداً على الأقل بكمية أكبر من صفر.',
                    ),
                  );
                  return;
                }
                submit(form);
              }}
            >
              {saveInvoice.loading
                ? t('Saving…', 'جارٍ الحفظ…')
                : modal === 'create'
                  ? t('Save as Draft', 'حفظ كمسودة')
                  : t('Save Header', 'حفظ البيانات')}
            </button>
          </>
        }
      >
        {saveInvoice.error && (
          <div className="err-box" style={{ marginBottom: 12 }}>{saveInvoice.error}</div>
        )}

        <div className="grid g2" style={{ marginBottom: 4 }}>
          <Form
            schema={schema}
            values={form}
            onChange={(k, v) =>
              setForm((f) => ({
                ...f,
                [k]: k === 'taxAmount' || k === 'discountAmount' ? Math.max(0, Number(v) || 0) : v,
              }))
            }
            onSubmit={() => {}}
            hideSubmit
            labels={labels}
          />

          <div>
            <div className="section-label">{t('Lines', 'بنود الفاتورة')}</div>
            <div className="table-wrap" style={{ maxHeight: 260, overflow: 'auto' }}>
              <table>
                <thead>
                  <tr>
                    <th>{t('Description', 'الوصف')}</th>
                    <th>{t('Qty', 'الكمية')}</th>
                    <th>{t('Unit Price', 'سعر الوحدة')}</th>
                    <th>{t('Amount', 'المبلغ')}</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {(form.lines ?? []).map((l, i) => (
                    <tr key={l.id ?? i}>
                      <td>
                        <input
                          style={lineInput}
                          value={l.description}
                          disabled={modal === 'edit' && Boolean(l.id)}
                          placeholder={t('Service…', 'خدمة…')}
                          onChange={(e) => updateLine(i, 'description', e.target.value)}
                        />
                      </td>
                      <td>
                        <input
                          style={{ ...lineInput, width: 64 }}
                          type="number"
                          min="0.01"
                          step="0.5"
                          disabled={modal === 'edit' && Boolean(l.id)}
                          value={l.quantity}
                          onChange={(e) => updateLine(i, 'quantity', e.target.value)}
                        />
                      </td>
                      <td>
                        <input
                          style={{ ...lineInput, width: 90 }}
                          type="number"
                          min="0"
                          step="0.01"
                          disabled={modal === 'edit' && Boolean(l.id)}
                          value={l.unitPrice}
                          onChange={(e) => updateLine(i, 'unitPrice', e.target.value)}
                        />
                      </td>
                      <td className="mono" style={{ textAlign: 'end' }}>
                        {toCurrency((Number(l.quantity) || 0) * (Number(l.unitPrice) || 0))}
                      </td>
                      <td>
                        {modal === 'edit' && !l.id ? (
                          <button className="btn sm" type="button" onClick={() => addDraftLine(l)}>
                            {t('Add', 'إضافة')}
                          </button>
                        ) : modal === 'edit' && l.id ? (
                          <button
                            className="btn sm danger"
                            type="button"
                            disabled={(form.lines ?? []).length <= 1}
                            onClick={() => removeDraftLine(l.id)}
                            aria-label={t('Remove line', 'حذف البند')}
                          >
                            ✕
                          </button>
                        ) : (
                          <button
                            className="btn sm danger"
                            type="button"
                            onClick={() => removeLine(i)}
                            aria-label={t('Remove line', 'حذف البند')}
                          >
                            ✕
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                  {(form.lines ?? []).length === 0 && (
                    <tr><td colSpan={5} className="empty">{t('No lines yet.', 'لا توجد بنود بعد.')}</td></tr>
                  )}
                </tbody>
              </table>
            </div>
            <button className="btn sm" type="button" onClick={addLine} style={{ marginTop: 8 }}>
              + {t('Add Line', 'إضافة بند')}
            </button>

            <div className="drawer" style={{ marginTop: 14 }}>
              <div className="total-row"><span>{t('Subtotal', 'الإجمالي الفرعي')}</span><b>{toCurrency(subtotal)}</b></div>
              <div className="total-row"><span>{t('Tax', 'ضريبة')}</span><b>{toCurrency(tax)}</b></div>
              <div className="total-row"><span>{t('Discount', 'خصم')}</span><b>−{toCurrency(discount)}</b></div>
              <div className="total-row big"><span>{t('Total', 'الإجمالي')}</span><b>{toCurrency(total)}</b></div>
            </div>
            <p className="note" style={{ marginTop: 10 }}>
              {t(
                'Totals are recalculated by the server on save; this preview is informational.',
                'يقوم الخادم بإعادة حساب الإجماليات عند الحفظ؛ هذه المعاينة معلوماتية فقط.',
              )}
            </p>
          </div>
        </div>
      </Modal>

      {/* ---- Invoice details modal ---- */}
      <Modal
        open={!!detailInvoice}
        title={`${t('Invoice', 'فاتورة')} · ${detailInvoice?.invoiceNumber ?? ''}`}
        onClose={() => setDetailInvoice(null)}
        size="lg"
        footer={<CancelButton onClose={() => setDetailInvoice(null)} labels={labels} />}
      >
        {detailInvoice && (
          <>
            <div className="drawer mb">
              <div className="total-row">
                <span>{t('Client', 'العميل')}</span>
                <b>{clientOptions.find((c) => c.value === detailInvoice.clientId)?.label ?? detailInvoice.clientId}</b>
              </div>
              <div className="total-row">
                <span>{t('Status', 'الحالة')}</span>
                <StatusPill value={detailInvoice.status} map={STATUS} labels={labels} />
              </div>
              <div className="total-row"><span>{t('Issue Date', 'تاريخ الإصدار')}</span><b>{toHumanDate(detailInvoice.issueDate)}</b></div>
              <div className="total-row"><span>{t('Due Date', 'تاريخ الاستحقاق')}</span><b>{toHumanDate(detailInvoice.dueDate)}</b></div>
              <div className="total-row"><span>{t('Total', 'الإجمالي')}</span><b>{toCurrency(detailInvoice.total)}</b></div>
              <div className="total-row"><span>{t('Total Paid', 'المدفوع')}</span><b>{toCurrency(detailInvoice.totalPaid)}</b></div>
              <div className="total-row big"><span>{t('Remaining Balance', 'الرصيد المتبقي')}</span><b>{toCurrency(detailInvoice.remainingBalance)}</b></div>
            </div>

            <div className="section-label">{t('Lines', 'بنود الفاتورة')}</div>
            <DataTable
              columns={[
                { key: 'description', header: t('Description', 'الوصف') },
                { key: 'quantity', header: t('Qty', 'الكمية'), align: 'end' },
                { key: 'unitPrice', header: t('Unit Price', 'سعر الوحدة'), align: 'end', render: (l) => toCurrency(l.unitPrice) },
                { key: 'lineTotal', header: t('Total', 'الإجمالي'), align: 'end', render: (l) => toCurrency(l.lineTotal) },
              ]}
              rows={detailInvoice.lines ?? []}
              emptyText={t('No lines.', 'لا توجد بنود.')}
            />

            <div className="section-label">{t('Payments', 'المدفوعات')}</div>
            <DataTable
              columns={[
                { key: 'paymentReference', header: t('Payment #', 'رقم الدفعة'), className: 'mono' },
                { key: 'paymentDate', header: t('Date', 'التاريخ'), render: (p) => toHumanDate(p.paymentDate) },
                { key: 'method', header: t('Method', 'الطريقة') },
                { key: 'amount', header: t('Amount', 'المبلغ'), align: 'end', render: (p) => toCurrency(p.amount) },
                { key: 'status', header: t('Status', 'الحالة') },
              ]}
              rows={normalizePage(detailPayments.data).items}
              loading={detailPayments.loading}
              error={detailPayments.error}
              emptyText={t('No payments recorded.', 'لا توجد مدفوعات مسجلة.')}
            />

            <div className="section-label">{t('Journal Entries', 'قيود اليومية')}</div>
            <DataTable
              columns={[
                { key: 'entryNumber', header: t('Entry #', 'رقم القيد'), className: 'mono' },
                { key: 'entryDate', header: t('Date', 'التاريخ'), render: (j) => toHumanDate(j.entryDate) },
                { key: 'sourceType', header: t('Source', 'المصدر') },
                { key: 'totalDebit', header: t('Debit', 'مدين'), align: 'end', render: (j) => toCurrency(j.totalDebit) },
                { key: 'status', header: t('Status', 'الحالة') },
              ]}
              rows={Array.isArray(detailJournals.data) ? detailJournals.data : []}
              loading={detailJournals.loading}
              error={detailJournals.error}
              emptyText={t('No journal entries linked yet.', 'لا توجد قيود محاسبية مرتبطة بعد.')}
            />
          </>
        )}
      </Modal>

      {/* ---- Issue confirm ---- */}
      <ConfirmDialog
        open={confirm?.kind === 'issue'}
        title={t('Issue Invoice', 'إصدار الفاتورة')}
        message={t(
          'Once issued, the invoice becomes final and eligible for payments.',
          'بمجرد الإصدار تصبح الفاتورة نهائية وقابلة لاستقبال المدفوعات.',
        )}
        confirmLabel={t('Issue', 'إصدار')}
        danger={false}
        onConfirm={() => issueAction(confirm.invoice)}
        onClose={() => setConfirm(null)}
        labels={labels}
      />

      {/* ---- Cancel modal ---- */}
      <Modal
        open={confirm?.kind === 'cancel'}
        title={t('Cancel Invoice', 'إلغاء الفاتورة')}
        onClose={() => setConfirm(null)}
        size="sm"
        footer={
          <>
            <CancelButton onClose={() => setConfirm(null)} labels={labels} />
            <button
              className="btn danger"
              type="button"
              disabled={!cancelReason.trim()}
              onClick={() => cancelAction(confirm.invoice)}
            >
              {t('Cancel Invoice', 'إلغاء الفاتورة')}
            </button>
          </>
        }
      >
        <div className="note" style={{ marginBottom: 12 }}>
          {t(
            'Cancellation requires a reason and is only allowed before any payment is recorded.',
            'يتطلب الإلغاء سبباً ومسموح به فقط قبل تسجيل أي دفعة.',
          )}
        </div>
        <div className="field" style={{ marginBottom: 0 }}>
          <label htmlFor="invoice-cancel-reason">{t('Reason for cancellation', 'سبب الإلغاء')} *</label>
          <textarea
            id="invoice-cancel-reason"
            value={cancelReason}
            maxLength={2000}
            onChange={(e) => setCancelReason(e.target.value)}
          />
        </div>
      </Modal>

      {/* ---- Credit note ---- */}
      <Modal
        open={confirm?.kind === 'credit'}
        title={t('Credit Note', 'إشعار دائن')}
        onClose={() => setConfirm(null)}
        size="sm"
        footer={<CancelButton onClose={() => setConfirm(null)} labels={labels} />}
      >
        <CreditForm
          key={confirm?.invoice?.id}
          max={confirm?.invoice?.remainingBalance ?? 0}
          labels={labels}
          onSubmit={(v) => creditAction(confirm.invoice, v)}
        />
      </Modal>
    </>
  );
}

const lineInput = {
  background: 'var(--input-bg)',
  border: '1px solid var(--border)',
  borderRadius: 6,
  padding: '6px 8px',
  color: 'var(--text)',
  width: '100%',
  fontSize: 11,
};

function CreditForm({ max, labels, onSubmit }) {
  const t = labels.get;
  const [values, setValues] = useState({ reason: '', amount: max });
  const schema = [
    {
      name: 'amount',
      label: t('Amount', 'المبلغ'),
      type: 'number',
      min: 0.01,
      max,
      step: 0.01,
      required: true,
      hint: `${t('Maximum', 'الحد الأقصى')}: ${toCurrency(max)}`,
    },
    { name: 'reason', label: t('Reason', 'السبب'), type: 'textarea', required: true, maxLength: 2000 },
  ];
  return (
    <Form
      schema={schema}
      values={values}
      onChange={(k, v) => setValues((s) => ({ ...s, [k]: v }))}
      onSubmit={onSubmit}
      submitLabel={t('Issue Credit Note', 'إصدار إشعار دائن')}
      labels={labels}
    />
  );
}
