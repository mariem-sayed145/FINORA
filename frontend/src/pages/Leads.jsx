import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDate } from '../lib/http.js';
import { notifyError } from '../lib/toast.js';

const LEAD_STATUS = {
  New: { cls: 'blue', en: 'New', ar: 'جديد' },
  Contacted: { cls: 'amber', en: 'Contacted', ar: 'تم التواصل' },
  Qualified: { cls: 'purple', en: 'Qualified', ar: 'مؤهل' },
  Unqualified: { cls: 'gray', en: 'Unqualified', ar: 'غير مؤهل' },
  Converted: { cls: 'green', en: 'Converted', ar: 'تم التحويل' },
};

const SOURCES = [
  { value: 'Referral', en: 'Referral', ar: 'توصية' },
  { value: 'Website', en: 'Website', ar: 'الموقع' },
  { value: 'Event', en: 'Event', ar: 'حدث' },
  { value: 'ColdCall', en: 'Cold Call', ar: 'اتصال بارد' },
  { value: 'Other', en: 'Other', ar: 'أخرى' },
];

const nullIfBlank = (v) => (typeof v === 'string' && !v.trim() ? null : v);

export default function Leads({ labels }) {
  const t = labels.get;
  const [view, setView] = useState('board');
  const [statusFilter, setStatusFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | lead
  const [form, setForm] = useState({});
  const [action, setAction] = useState(null); // { lead, kind }
  const [actionNote, setActionNote] = useState('');

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: view === 'board' ? 50 : 12 };
      if (statusFilter !== 'All') params.Status = statusFilter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/leads', { params });
    },
    [page, view, statusFilter, search],
  );
  const meta = normalizePage(list.data);

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/leads', body);
    return api.put(`/leads/${form.id}`, { ...body, version: form.version });
  });

  const transition = useMutation(({ lead, kind, payload }) =>
    api.post(`/leads/${lead.id}/${kind}`, { ...payload, version: lead.version }),
  );

  async function submit(values) {
    try {
      await save.mutate({
        firstName: values.firstName?.trim(),
        lastName: values.lastName?.trim(),
        companyName: nullIfBlank(values.companyName),
        email: nullIfBlank(values.email),
        phoneNumber: nullIfBlank(values.phoneNumber),
        source: nullIfBlank(values.source),
        notes: nullIfBlank(values.notes),
      });
      setModal(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function runAction() {
    if (!action) return;
    const { lead, kind } = action;
    if (kind === 'disqualify' && !actionNote.trim()) {
      notifyError(t('A disqualification reason is required.', 'يلزم إدخال سبب عدم الأهلية.'));
      return;
    }
    const payload =
      kind === 'disqualify'
        ? { reason: actionNote.trim() }
        : { note: actionNote.trim() || null };
    try {
      await transition.mutate({ lead, kind, payload });
      setAction(null);
      setActionNote('');
      list.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  function openAction(lead, kind) {
    setActionNote('');
    setAction({ lead, kind });
  }

  const schema = [
    { name: 'firstName', label: t('First Name', 'الاسم الأول'), required: true, maxLength: 100 },
    { name: 'lastName', label: t('Last Name', 'اسم العائلة'), required: true, maxLength: 100 },
    { name: 'companyName', label: t('Company', 'الشركة'), maxLength: 200 },
    { name: 'email', label: t('Email', 'البريد'), type: 'email', maxLength: 256 },
    { name: 'phoneNumber', label: t('Phone', 'الهاتف'), maxLength: 30 },
    { name: 'source', label: t('Source', 'المصدر'), type: 'select', options: SOURCES },
    {
      name: 'notes',
      label: t('Notes', 'ملاحظات'),
      type: 'textarea',
      maxLength: 2000,
      note: t(
        'At least one contact field (email or phone) is required.',
        'يلزم حقل تواصل واحد على الأقل (بريد أو هاتف).',
      ),
    },
  ];

  const columns = [
    {
      key: 'name',
      header: t('Name', 'الاسم'),
      render: (r) => `${r.firstName} ${r.lastName}`,
    },
    { key: 'companyName', header: t('Company', 'الشركة'), render: (r) => r.companyName ?? '—' },
    { key: 'email', header: t('Email', 'البريد'), className: 'mono', render: (r) => r.email ?? '—' },
    { key: 'phoneNumber', header: t('Phone', 'الهاتف'), render: (r) => r.phoneNumber ?? '—' },
    { key: 'source', header: t('Source', 'المصدر'), render: (r) => r.source ?? '—' },
    {
      key: 'status',
      header: t('Status', 'الحالة'),
      render: (r) => (
        <span className={`pill ${LEAD_STATUS[r.status]?.cls ?? 'gray'}`}>
          {t(LEAD_STATUS[r.status]?.en ?? r.status, LEAD_STATUS[r.status]?.ar ?? r.status)}
        </span>
      ),
    },
    { key: 'createdAt', header: t('Created', 'أُنشئ'), render: (r) => toHumanDate(r.createdAt) },
    {
      key: 'actions',
      header: '',
      align: 'end',
      render: (r) => (
        <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
          {r.status === 'New' && (
            <button className="btn sm" onClick={() => openAction(r, 'contact')}>
              {t('Contact', 'تواصل')}
            </button>
          )}
          {r.status === 'Contacted' && (
            <button className="btn sm" onClick={() => openAction(r, 'qualify')}>
              {t('Qualify', 'تأهيل')}
            </button>
          )}
          {(r.status === 'New' || r.status === 'Contacted') && (
            <button className="btn sm danger" onClick={() => openAction(r, 'disqualify')}>
              {t('Disqualify', 'عدم أهلية')}
            </button>
          )}
          {r.status === 'Unqualified' && (
            <button className="btn sm" onClick={() => openAction(r, 'reopen')}>
              {t('Reopen', 'إعادة فتح')}
            </button>
          )}
          {!['Unqualified', 'Converted'].includes(r.status) && (
            <button className="btn sm" onClick={() => { save.reset(); setForm(r); setModal(r); }}>
              {t('Edit', 'تعديل')}
            </button>
          )}
        </div>
      ),
    },
  ];

  const actionMeta = {
    contact: {
      title: t('Mark as Contacted', 'تعليم كمتواصل'),
      desc: t('Records a contact event and moves the lead to Contacted.', 'يسجل حدث تواصل وينقل العميل المحتمل إلى حالة تم التواصل.'),
      fieldLabel: t('Note (optional)', 'ملاحظة (اختياري)'),
      danger: false,
    },
    qualify: {
      title: t('Qualify Lead', 'تأهيل العميل'),
      desc: t('A qualified lead can be turned into an opportunity.', 'يمكن تحويل العميل المؤهل إلى فرصة بيع.'),
      fieldLabel: t('Note (optional)', 'ملاحظة (اختياري)'),
      danger: false,
    },
    disqualify: {
      title: t('Disqualify Lead', 'عدم أهلية العميل'),
      desc: t('Moves the lead to Unqualified. You can reopen it later if needed.', 'ينقل العميل المحتمل إلى غير مؤهل. يمكنك إعادة فتحه لاحقاً.'),
      fieldLabel: `${t('Disqualification reason', 'سبب عدم الأهلية')} *`,
      danger: true,
    },
    reopen: {
      title: t('Reopen Lead', 'إعادة فتح العميل'),
      desc: t('Returns the lead to the active pipeline as Contacted.', 'يعيد العميل لمسار البيع النشط بحالة تم التواصل.'),
      fieldLabel: t('Note (optional)', 'ملاحظة (اختياري)'),
      danger: false,
    },
  };

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Leads & Pipeline', 'العملاء المحتملون')}</h1>
          <div className="page-sub">
            {t('Lead pipeline from first contact to qualified.', 'مسار العملاء من أول تواصل حتى التأهيل.')}
          </div>
        </div>
        <div className="head-actions">
          <button className="btn primary" onClick={() => { save.reset(); setForm({}); setModal('create'); }}>
            + {t('New Lead', 'عميل محتمل جديد')}
          </button>
        </div>
      </div>

      <div className="filters">
        <div className="tabs">
          {['board', 'list'].map((v) => (
            <button key={v} className={`tab ${view === v ? 'on' : ''}`} onClick={() => { setView(v); setPage(1); }}>
              {v === 'board' ? t('Board', 'لوحة') : t('List', 'قائمة')}
            </button>
          ))}
        </div>
        <input
          type="search"
          value={search}
          onChange={(e) => { setSearch(e.target.value); setPage(1); }}
          placeholder={t('Search name, company, email…', 'ابحث بالاسم أو الشركة أو البريد…')}
          aria-label={t('Search leads', 'بحث العملاء المحتملين')}
        />
        {view === 'list' && (
          <select
            value={statusFilter}
            onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}
            aria-label={t('Filter by status', 'تصفية حسب الحالة')}
          >
            <option value="All">{t('All statuses', 'كل الحالات')}</option>
            {Object.keys(LEAD_STATUS).map((s) => (
              <option key={s} value={s}>{t(LEAD_STATUS[s].en, LEAD_STATUS[s].ar)}</option>
            ))}
          </select>
        )}
      </div>

      {view === 'board' && (
        list.loading ? (
          <div className="skeleton" style={{ height: 220 }} />
        ) : list.error ? (
          <div className="err-box">{list.error}</div>
        ) : (
          <div className="kanban">
            {['New', 'Contacted', 'Qualified', 'Unqualified'].map((status) => {
              const items = (meta.items ?? []).filter((l) => l.status === status);
              return (
                <div className="kcol" key={status}>
                  <h4>
                    {t(LEAD_STATUS[status].en, LEAD_STATUS[status].ar)}
                    <span className="pill gray">{items.length}</span>
                  </h4>
                  {items.map((l) => (
                    <div className="task-card" key={l.id}>
                      <div className="tt">{l.companyName ?? `${l.firstName} ${l.lastName}`}</div>
                      {l.companyName && (
                        <div className="tm">{l.firstName} {l.lastName}</div>
                      )}
                      <div className="tm">
                        {[l.email, l.phoneNumber].filter(Boolean).join(' · ') || '—'}
                      </div>
                      <div className="tm">
                        {l.source ?? '—'} · {toHumanDate(l.createdAt)}
                      </div>
                      <div className="tm" style={{ gap: 5, marginTop: 4 }}>
                        {l.status === 'New' && (
                          <button className="btn sm" onClick={() => openAction(l, 'contact')}>
                            {t('Contact', 'تواصل')}
                          </button>
                        )}
                        {l.status === 'Contacted' && (
                          <button className="btn sm" onClick={() => openAction(l, 'qualify')}>
                            {t('Qualify', 'تأهيل')}
                          </button>
                        )}
                        {(l.status === 'New' || l.status === 'Contacted') && (
                          <button className="btn sm danger" onClick={() => openAction(l, 'disqualify')}>
                            {t('Disqualify', 'عدم أهلية')}
                          </button>
                        )}
                        {l.status === 'Unqualified' && (
                          <button className="btn sm" onClick={() => openAction(l, 'reopen')}>
                            {t('Reopen', 'إعادة فتح')}
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                  {items.length === 0 && (
                    <div className="muted" style={{ fontSize: 11, padding: '14px 4px' }}>—</div>
                  )}
                </div>
              );
            })}
          </div>
        )
      )}

      {view === 'list' && (
        <div className="card">
          <DataTable
            columns={columns}
            rows={meta.items}
            loading={list.loading}
            error={list.error}
            emptyText={t('No leads found.', 'لا يوجد عملاء محتملون.')}
          />
          <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
        </div>
      )}

      <Modal
        open={!!modal}
        title={modal === 'create' ? t('New Lead', 'عميل محتمل جديد') : t('Edit Lead', 'تعديل عميل محتمل')}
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

      <Modal
        open={!!action}
        title={action ? actionMeta[action.kind].title : ''}
        onClose={() => setAction(null)}
        size="sm"
        loading={transition.loading}
        footer={
          <>
            <CancelButton onClose={() => setAction(null)} labels={labels} />
            <button
              className={action && actionMeta[action.kind].danger ? 'btn danger' : 'btn primary'}
              onClick={runAction}
              disabled={transition.loading}
              type="button"
            >
              {t('Confirm', 'تأكيد')}
            </button>
          </>
        }
      >
        {action && (
          <>
            <div className="note" style={{ marginBottom: 12 }}>
              {actionMeta[action.kind].desc}
            </div>
            <div className="field" style={{ marginBottom: 0 }}>
              <label htmlFor="lead-action-note">{actionMeta[action.kind].fieldLabel}</label>
              <textarea
                id="lead-action-note"
                value={actionNote}
                maxLength={2000}
                onChange={(e) => setActionNote(e.target.value)}
              />
            </div>
          </>
        )}
      </Modal>
    </>
  );
}
