import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import StatusPill from '../components/StatusPill.jsx';
import ConfirmDialog from '../components/ConfirmDialog.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toCurrency } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const STATUS = {
  Pending: { cls: 'amber', en: 'Pending', ar: 'معلقة' },
  InProgress: { cls: 'blue', en: 'In progress', ar: 'قيد التنفيذ' },
  Completed: { cls: 'green', en: 'Completed', ar: 'مكتملة' },
  Cancelled: { cls: 'gray', en: 'Cancelled', ar: 'ملغاة' },
};

const BILLING_BASIS = [
  { value: 'Fixed', en: 'Fixed', ar: 'ثابت' },
  { value: 'Hourly', en: 'Hourly', ar: 'بالساعة' },
  { value: 'Milestone', en: 'Milestone', ar: 'حسب المرحلة' },
  { value: 'Other', en: 'Other', ar: 'أخرى' },
];

export default function ContractedServices({ labels }) {
  const t = labels.get;
  const [searchParams] = useSearchParams();
  const [contractId, setContractId] = useState(() => searchParams.get('contractId') ?? '');
  const [modal, setModal] = useState(null);
  const [form, setForm] = useState({});
  const [cancelItem, setCancelItem] = useState(null);
  const [cancelReason, setCancelReason] = useState('');
  const [deleteItem, setDeleteItem] = useState(null);

  const contracts = useAsync(() => api.get('/contracts', { params: { PageNumber: 1, PageSize: 100 } }), []);
  const services = useAsync(() => api.get('/services', { params: { PageNumber: 1, PageSize: 100, Status: 'active' } }), []);
  const list = useAsync(
    () => (contractId ? api.get(`/contracts/${contractId}/services`) : Promise.resolve([])),
    [contractId],
  );
  const contractRows = normalizePage(contracts.data).items ?? [];
  const serviceRows = normalizePage(services.data).items ?? [];
  const rows = Array.isArray(list.data) ? list.data : [];
  const selectedContract = contractRows.find((contract) => contract.id === contractId);

  const save = useMutation(({ values, editing }) =>
    editing
      ? api.put(`/contracts/${contractId}/services/${form.id}`, { ...values, version: form.version })
      : api.post(`/contracts/${contractId}/services`, values),
  );
  const cancel = useMutation((item) =>
    api.post(`/contracts/${contractId}/services/${item.id}/cancel`, {
      version: item.version,
      reason: cancelReason.trim(),
    }),
  );
  const remove = useMutation((item) => api.delete(`/contracts/${contractId}/services/${item.id}`));

  async function submit(values) {
    const price =
      values.price === '' || values.price === null || values.price === undefined
        ? null
        : Number(values.price);
    try {
      await save.mutate({
        values: {
          ...(modal === 'create' ? { serviceId: values.serviceId } : {}),
          price,
          billingBasis: values.billingBasis || null,
          description: values.description?.trim() || null,
        },
        editing: modal === 'edit',
      });
      setModal(null);
      list.reload();
    } catch {
      // The modal displays the mutation error.
    }
  }

  async function cancelService() {
    try {
      await cancel.mutate(cancelItem);
      setCancelItem(null);
      setCancelReason('');
      list.reload();
    } catch (error) {
      notifyError(error.message);
    }
  }

  async function deleteService() {
    try {
      await remove.mutate(deleteItem);
      setDeleteItem(null);
      list.reload();
    } catch (error) {
      notifyError(error.message);
    }
  }

  const schema = [
    ...(!modal || modal === 'create'
      ? [{
          name: 'serviceId',
          label: t('Service', 'الخدمة'),
          type: 'select',
          options: serviceRows.map((service) => ({ value: service.id, label: `${service.code} · ${service.name}` })),
          required: true,
        }]
      : []),
    { name: 'price', label: t('Agreed price', 'السعر المتفق عليه'), type: 'number', min: 0, step: 0.01 },
    { name: 'billingBasis', label: t('Billing basis', 'أساس الفوترة'), type: 'select', options: BILLING_BASIS },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea', maxLength: 2000 },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Contracted Services', 'الخدمات المتعاقد عليها')}</h1>
          <div className="page-sub">{t('Services, pricing, and delivery status for each contract.', 'الخدمات وأسعارها وحالة تنفيذها لكل عقد.')}</div>
        </div>
        <div className="head-actions">
          <button
            className="btn primary"
            disabled={!contractId || selectedContract?.status !== 'Draft'}
            onClick={() => { save.reset(); setForm({}); setModal('create'); }}
          >
            + {t('Add Service', 'إضافة خدمة')}
          </button>
        </div>
      </div>

      <div className="card mb">
        <div className="field" style={{ maxWidth: 560, marginBottom: 0 }}>
          <label htmlFor="contract-select">{t('Contract', 'العقد')}</label>
          <select id="contract-select" value={contractId} onChange={(event) => setContractId(event.target.value)}>
            <option value="">{t('Select a contract…', 'اختر عقدًا…')}</option>
            {contractRows.map((contract) => (
              <option key={contract.id} value={contract.id}>
                {contract.contractNumber} · {contract.title} · {contract.status}
              </option>
            ))}
          </select>
        </div>
        {selectedContract && (
          <div className="note" style={{ marginTop: 12 }}>
            {t('Contract status:', 'حالة العقد:')} <b>{selectedContract.status}</b>
            {selectedContract.status !== 'Draft' &&
              ` — ${t('Only Draft contracts can have services added or removed.', 'يمكن إضافة أو حذف الخدمات في العقود المسودة فقط.')}`}
          </div>
        )}
      </div>

      <div className="card">
        {!contractId ? (
          <div className="empty-state">{t('Choose a contract to view its services.', 'اختر عقدًا لعرض خدماته.')}</div>
        ) : (
          <DataTable
            columns={[
              { key: 'serviceName', header: t('Service', 'الخدمة') },
              { key: 'price', header: t('Agreed price', 'السعر المتفق عليه'), align: 'end', render: (row) => toCurrency(row.price) },
              { key: 'billingBasis', header: t('Billing basis', 'أساس الفوترة'), render: (row) => row.billingBasis || '—' },
              { key: 'status', header: t('Status', 'الحالة'), render: (row) => <StatusPill value={row.status} map={STATUS} labels={labels} /> },
              {
                key: 'actions',
                header: '',
                align: 'end',
                render: (row) => (
                  <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                    {selectedContract?.status === 'Draft' && (
                      <button className="btn sm" onClick={() => { save.reset(); setForm({ ...row, price: row.price ?? '' }); setModal('edit'); }}>
                        {t('Edit', 'تعديل')}
                      </button>
                    )}
                    {(row.status === 'Pending' || row.status === 'InProgress') && (
                      <button className="btn sm danger" onClick={() => { setCancelItem(row); setCancelReason(''); }}>
                        {t('Cancel service', 'إلغاء الخدمة')}
                      </button>
                    )}
                    {selectedContract?.status === 'Draft' && (
                      <button className="btn sm danger" onClick={() => setDeleteItem(row)}>{t('Remove', 'حذف')}</button>
                    )}
                  </div>
                ),
              },
            ]}
            rows={rows}
            loading={list.loading}
            error={list.error}
            emptyText={t('No services are linked to this contract.', 'لا توجد خدمات مرتبطة بهذا العقد.')}
          />
        )}
      </div>

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('Add Contracted Service', 'إضافة خدمة للعقد') : t('Edit Contracted Service', 'تعديل خدمة العقد')}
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

      <Modal
        open={!!cancelItem}
        title={t('Cancel Contracted Service', 'إلغاء الخدمة المتعاقد عليها')}
        onClose={() => setCancelItem(null)}
        loading={cancel.loading}
        footer={
          <>
            <CancelButton onClose={() => setCancelItem(null)} labels={labels} />
            <button
              className="btn danger"
              type="button"
              disabled={cancel.loading || !cancelReason.trim()}
              onClick={cancelService}
            >
              {t('Confirm cancellation', 'تأكيد الإلغاء')}
            </button>
          </>
        }
      >
        {cancel.error && <div className="err-box" style={{ marginBottom: 12 }}>{cancel.error}</div>}
        <div className="field">
          <label htmlFor="cancel-reason">{t('Reason', 'السبب')} *</label>
          <textarea
            id="cancel-reason"
            value={cancelReason}
            maxLength={1000}
            onChange={(event) => setCancelReason(event.target.value)}
          />
        </div>
        <div className="note">{t('Cancellation is blocked while open assignments are linked to this service.', 'لا يمكن الإلغاء ما دامت هناك تكليفات مفتوحة مرتبطة بالخدمة.')}</div>
      </Modal>

      <ConfirmDialog
        open={!!deleteItem}
        title={t('Remove service', 'حذف الخدمة')}
        message={t('Remove this service from the draft contract?', 'هل تريد حذف الخدمة من العقد المسودة؟')}
        confirmLabel={t('Remove', 'حذف')}
        labels={labels}
        loading={remove.loading}
        onClose={() => setDeleteItem(null)}
        onConfirm={deleteService}
      />
    </>
  );
}
