import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDateTime } from '../lib/http.js';

const ENTITY_TYPES = [
  { value: 'Lead', en: 'Lead', ar: 'عميل محتمل' },
  { value: 'Opportunity', en: 'Opportunity', ar: 'فرصة بيع' },
  { value: 'Client', en: 'Client', ar: 'عميل' },
];

export default function CrmActivities({ labels }) {
  const t = labels.get;
  const [page, setPage] = useState(1);
  const [filterType, setFilterType] = useState('');
  const [filterEntityId, setFilterEntityId] = useState('');
  const [modal, setModal] = useState(false);
  const [form, setForm] = useState({ entityType: 'Lead', entityId: '', text: '' });

  const leads = useAsync(() => api.get('/leads/all'), []);
  const opportunities = useAsync(() => api.get('/opportunities', { params: { PageNumber: 1, PageSize: 100 } }), []);
  const clients = useAsync(() => api.get('/clients', { params: { PageNumber: 1, PageSize: 100 } }), []);

  const optionsByType = {
    Lead: (Array.isArray(leads.data) ? leads.data : []).map((l) => ({
      value: l.id,
      label: l.companyName ? `${l.companyName} (${l.firstName} ${l.lastName})` : `${l.firstName} ${l.lastName}`,
    })),
    Opportunity: (normalizePage(opportunities.data).items ?? []).map((o) => ({
      value: o.id,
      label: o.name,
    })),
    Client: (normalizePage(clients.data).items ?? []).map((c) => ({
      value: c.id,
      label: c.name,
    })),
  };

  const labelById = Object.fromEntries(
    Object.values(optionsByType).flat().map((o) => [o.value, o.label]),
  );

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 12, SortBy: 'createdAt', Descending: true };
      /* Backend requires EntityType and EntityId to be supplied together. */
      if (filterType && filterEntityId) {
        params.EntityType = filterType;
        params.EntityId = filterEntityId;
      }
      return api.get('/crm-activities', { params });
    },
    [page, filterType, filterEntityId],
  );
  const meta = normalizePage(list.data);
  const create = useMutation((body) => api.post('/crm-activities', body));

  async function submit(values) {
    try {
      await create.mutate({
        entityType: values.entityType,
        entityId: values.entityId.trim(),
        text: values.text.trim(),
      });
      setModal(false);
      setForm({ entityType: 'Lead', entityId: '', text: '' });
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  const formRecordOptions = optionsByType[form.entityType] ?? [];
  const filterRecordOptions = optionsByType[filterType] ?? [];

  const schema = [
    { name: 'entityType', label: t('Record type', 'نوع السجل'), type: 'select', options: ENTITY_TYPES, required: true },
    {
      name: 'entityId',
      label: t('Record', 'السجل'),
      type: 'select',
      options: formRecordOptions,
      required: true,
    },
    { name: 'text', label: t('Activity note', 'ملاحظة النشاط'), type: 'textarea', required: true, maxLength: 2000 },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('CRM Activities', 'أنشطة CRM')}</h1>
          <div className="page-sub">{t('A shared activity timeline for leads, opportunities, and clients.', 'سجل موحد لأنشطة العملاء المحتملين والفرص والعملاء.')}</div>
        </div>
        <div className="head-actions">
          <button
            className="btn primary"
            onClick={() => {
              create.reset();
              setForm({ entityType: 'Lead', entityId: '', text: '' });
              setModal(true);
            }}
          >
            + {t('Add Activity', 'إضافة نشاط')}
          </button>
        </div>
      </div>

      <div className="filters">
        <select
          value={filterType}
          onChange={(e) => {
            setFilterType(e.target.value);
            setFilterEntityId('');
            setPage(1);
          }}
          aria-label={t('Filter by record type', 'تصفية حسب نوع السجل')}
        >
          <option value="">{t('All record types', 'كل أنواع السجلات')}</option>
          {ENTITY_TYPES.map((et) => (
            <option key={et.value} value={et.value}>{t(et.en, et.ar)}</option>
          ))}
        </select>

        {filterType && (
          <select
            value={filterEntityId}
            onChange={(e) => { setFilterEntityId(e.target.value); setPage(1); }}
            aria-label={t('Select record', 'اختر السجل')}
          >
            <option value="">{t('Select record to filter…', 'اختر السجل للتصفية…')}</option>
            {filterRecordOptions.map((o) => (
              <option key={o.value} value={o.value}>{o.label}</option>
            ))}
          </select>
        )}
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'createdAt', header: t('Date', 'التاريخ'), render: (row) => toHumanDateTime(row.createdAt) },
            {
              key: 'entityType',
              header: t('Record type', 'نوع السجل'),
              render: (row) => {
                const match = ENTITY_TYPES.find((item) => item.value === row.entityType);
                return t(match?.en ?? row.entityType, match?.ar ?? row.entityType);
              },
            },
            {
              key: 'entityId',
              header: t('Record', 'السجل'),
              render: (row) => labelById[row.entityId] ?? <span className="mono">{row.entityId}</span>,
            },
            { key: 'text', header: t('Activity', 'النشاط') },
          ]}
          rows={meta.items}
          loading={list.loading}
          error={list.error}
          emptyText={t('No CRM activities yet.', 'لا توجد أنشطة CRM بعد.')}
        />
        <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
      </div>

      <Modal
        open={modal}
        title={t('Add CRM Activity', 'إضافة نشاط CRM')}
        onClose={() => setModal(false)}
        loading={create.loading}
        footer={<CancelButton onClose={() => setModal(false)} labels={labels} />}
      >
        {create.error && <div className="err-box" style={{ marginBottom: 12 }}>{create.error}</div>}
        <Form
          schema={schema}
          values={form}
          onChange={(key, value) =>
            setForm((current) => ({
              ...current,
              [key]: value,
              ...(key === 'entityType' ? { entityId: '' } : {}),
            }))
          }
          onSubmit={submit}
          submitLabel={t('Save Activity', 'حفظ النشاط')}
          labels={labels}
        />
      </Modal>
    </>
  );
}
