import { useState } from 'react';
import api from '../api.js';
import { useAsync, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import Form from '../components/Form.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { normalizePage } from '../lib/pagination.js';
import { toCurrency, toHumanDate } from '../lib/http.js';
import { notifyError, notifySuccess } from '../lib/toast.js';

const STAGE = {
  Open: { cls: 'blue', en: 'Open', ar: 'مفتوحة' },
  Proposal: { cls: 'amber', en: 'Proposal', ar: 'عرض سعر' },
  Negotiation: { cls: 'purple', en: 'Negotiation', ar: 'تفاوض' },
  Won: { cls: 'green', en: 'Won', ar: 'مكسوبة' },
  Lost: { cls: 'red', en: 'Lost', ar: 'خسارة' },
};

const OPEN_STAGES = ['Open', 'Proposal', 'Negotiation'];

export default function Opportunities({ labels }) {
  const t = labels.get;
  const [view, setView] = useState('board');
  const [stageFilter, setStageFilter] = useState('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [modal, setModal] = useState(null); // null | 'create' | opp
  const [form, setForm] = useState({});
  const [confirm, setConfirm] = useState(null); // { opp, kind }
  const [loseReason, setLoseReason] = useState('');
  const [convertClient, setConvertClient] = useState({});
  const [linkClientId, setLinkClientId] = useState('');
  const [matches, setMatches] = useState([]);

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: view === 'board' ? 50 : 12 };
      if (view === 'list' && stageFilter !== 'All') params.Stage = stageFilter;
      if (search.trim()) params.Search = search.trim();
      return api.get('/opportunities', { params });
    },
    [page, view, stageFilter, search],
  );
  const leads = useAsync(() => api.get('/leads/all'), []);
  const services = useAsync(() => api.get('/services', { params: { PageSize: 100 } }), []);
  const meta = normalizePage(list.data);

  const qualifiedLeads = (Array.isArray(leads.data) ? leads.data : []).filter(
    (l) => l.status === 'Qualified',
  );
  const leadOptions = qualifiedLeads.map((l) => ({
    value: l.id,
    label: `${l.companyName ?? `${l.firstName} ${l.lastName}`} · ${l.email ?? l.phoneNumber ?? ''}`,
  }));
  const serviceOptions = (normalizePage(services.data).items ?? [])
    .filter((s) => s.isActive || (Array.isArray(form.serviceInterestIds) && form.serviceInterestIds.includes(s.id)))
    .map((s) => ({
      value: s.id,
      label: `${s.code} · ${s.name}`,
    }));

  const save = useMutation((body) => {
    if (modal === 'create') return api.post('/opportunities', body);
    return api.put(`/opportunities/${form.id}`, { ...body, version: form.version });
  });

  const transition = useMutation(async ({ opp, kind }) => {
    if (kind === 'win') {
      return api.post(`/opportunities/${opp.id}/win`, { version: opp.version });
    }
    if (kind === 'lose') {
      return api.post(`/opportunities/${opp.id}/lose`, {
        reason: loseReason.trim(),
        version: opp.version,
      });
    }
    if (kind === 'convert') {
      const payload = linkClientId
        ? { linkToExistingClientId: linkClientId, version: opp.version }
        : {
            version: opp.version,
            client: {
              name: (convertClient.name ?? '').trim(),
              email: convertClient.email?.trim() || null,
              phone: convertClient.phone?.trim() || null,
              identifier: convertClient.identifier?.trim() || null,
            },
          };
      return api.post(`/opportunities/${opp.id}/convert-to-client`, payload);
    }
    return api.post(`/opportunities/${opp.id}/stage`, { stage: kind, version: opp.version });
  });

  async function openConvert(opp) {
    setConvertClient({ name: opp.name ?? '', email: '', phone: '', identifier: '' });
    setLinkClientId('');
    setMatches([]);
    setConfirm({ opp, kind: 'convert' });
    try {
      const found = await api.get(`/opportunities/${opp.id}/client-matches`);
      setMatches(Array.isArray(found) ? found : []);
    } catch {
      setMatches([]);
    }
  }

  function openEdit(opp) {
    save.reset();
    setForm({
      ...opp,
      serviceInterestIds: Array.isArray(opp.serviceInterest) ? opp.serviceInterest : [],
    });
    setModal(opp);
  }

  async function submit(values) {
    const ids = Array.isArray(values.serviceInterestIds)
      ? values.serviceInterestIds
      : values.serviceInterestIds
        ? [values.serviceInterestIds]
        : [];
    const expectedValue =
      values.expectedValue === '' || values.expectedValue === null || values.expectedValue === undefined
        ? null
        : Number(values.expectedValue);

    try {
      if (modal === 'create') {
        await save.mutate({
          leadId: values.leadId,
          name: values.name?.trim(),
          expectedValue,
          serviceInterestIds: ids,
        });
      } else {
        await save.mutate({
          name: values.name?.trim(),
          expectedValue,
          serviceInterestIds: ids,
        });
      }
      setModal(null);
      list.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function runAction() {
    if (!confirm) return;
    if (confirm.kind === 'lose' && !loseReason.trim()) {
      notifyError(t('A loss reason is required.', 'يلزم سبب الخسارة.'));
      return;
    }
    if (confirm.kind === 'convert' && !linkClientId && !(convertClient.name ?? '').trim()) {
      notifyError(t('Client name is required.', 'اسم العميل مطلوب.'));
      return;
    }
    try {
      const res = await transition.mutate(confirm);
      if (confirm.kind === 'convert') {
        notifySuccess(
          res?.clientCreated
            ? t('New client created from opportunity.', 'تم إنشاء عميل جديد من الفرصة.')
            : t('Opportunity linked to existing client.', 'تم ربط الفرصة بالعميل الحالي.'),
        );
      }
      setConfirm(null);
      setLoseReason('');
      list.reload();
      leads.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  const schema = [
    { name: 'name', label: t('Opportunity Name', 'اسم الفرصة'), required: true, maxLength: 200 },
    ...(modal === 'create'
      ? [
          {
            name: 'leadId',
            label: t('Qualified Lead', 'عميل محتمل مؤهل'),
            type: 'select',
            options: leadOptions,
            required: true,
            note: leadOptions.length === 0
              ? t('No qualified leads available. Qualify a lead first.', 'لا يوجد عملاء محتملون مؤهلون. قم بتأهيل عميل أولاً.')
              : undefined,
          },
        ]
      : []),
    { name: 'expectedValue', label: t('Expected Value', 'القيمة المتوقعة'), type: 'number', min: 0, step: 0.01 },
    {
      name: 'serviceInterestIds',
      label: t('Services of Interest', 'الخدمات المهتم بها'),
      type: 'multiselect',
      options: serviceOptions,
      required: true,
      note: t('Select at least one service interest.', 'اختر خدمة واحدة على الأقل.'),
    },
  ];

  const convertSchema = [
    { name: 'name', label: t('Client Name', 'اسم العميل'), required: true, maxLength: 200 },
    { name: 'identifier', label: t('Identifier', 'المعرّف'), maxLength: 50 },
    { name: 'email', label: t('Email', 'البريد'), type: 'email', maxLength: 256 },
    { name: 'phone', label: t('Phone', 'الهاتف'), maxLength: 30 },
  ];

  const columns = [
    { key: 'name', header: t('Name', 'الاسم') },
    { key: 'expectedValue', header: t('Value', 'القيمة'), align: 'end', render: (r) => toCurrency(r.expectedValue) },
    {
      key: 'stage',
      header: t('Stage', 'المرحلة'),
      render: (r) => (
        <span className={`pill ${STAGE[r.stage]?.cls ?? 'gray'}`}>
          {t(STAGE[r.stage]?.en ?? r.stage, STAGE[r.stage]?.ar ?? r.stage)}
        </span>
      ),
    },
    { key: 'createdAt', header: t('Created', 'أُنشئت'), render: (r) => toHumanDate(r.createdAt) },
    {
      key: 'actions',
      header: '',
      align: 'end',
      render: (r) => (
        <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
          {OPEN_STAGES.includes(r.stage) && (
            <>
              {r.stage !== 'Proposal' && (
                <button className="btn sm" onClick={() => setConfirm({ opp: r, kind: 'Proposal' })}>
                  {t('Propose', 'عرض')}
                </button>
              )}
              {r.stage !== 'Negotiation' && (
                <button className="btn sm" onClick={() => setConfirm({ opp: r, kind: 'Negotiation' })}>
                  {t('Negotiate', 'تفاوض')}
                </button>
              )}
              <button className="btn sm" onClick={() => setConfirm({ opp: r, kind: 'win' })}>
                ✓ {t('Win', 'كسب')}
              </button>
              <button className="btn sm danger" onClick={() => { setLoseReason(''); setConfirm({ opp: r, kind: 'lose' }); }}>
                ✗ {t('Lose', 'خسارة')}
              </button>
            </>
          )}
          {r.stage === 'Won' && !r.convertedClientId && (
            <button className="btn sm primary" onClick={() => openConvert(r)}>
              → {t('Convert to Client', 'تحويل لعميل')}
            </button>
          )}
          {!['Won', 'Lost'].includes(r.stage) && (
            <button className="btn sm" onClick={() => openEdit(r)}>
              {t('Edit', 'تعديل')}
            </button>
          )}
        </div>
      ),
    },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Opportunities', 'فرص البيع')}</h1>
          <div className="page-sub">
            {t('Deals in progress and their conversion.', 'الصفقات الجارية وتحويلها.')}
          </div>
        </div>
        <div className="head-actions">
          <button
            className="btn primary"
            onClick={() => { save.reset(); setForm({ serviceInterestIds: [] }); setModal('create'); }}
          >
            + {t('New Opportunity', 'فرصة جديدة')}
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
          placeholder={t('Search opportunities…', 'ابحث في فرص البيع…')}
          aria-label={t('Search opportunities', 'بحث فرص البيع')}
        />
        {view === 'list' && (
          <select
            value={stageFilter}
            onChange={(e) => { setStageFilter(e.target.value); setPage(1); }}
            aria-label={t('Filter by stage', 'تصفية حسب المرحلة')}
          >
            <option value="All">{t('All stages', 'كل المراحل')}</option>
            {Object.keys(STAGE).map((s) => (
              <option key={s} value={s}>{t(STAGE[s].en, STAGE[s].ar)}</option>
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
            {Object.keys(STAGE).map((stage) => {
              const items = (meta.items ?? []).filter((o) => o.stage === stage);
              const total = items.reduce((s, o) => s + Number(o.expectedValue ?? 0), 0);
              return (
                <div className="kcol" key={stage}>
                  <h4>
                    {t(STAGE[stage].en, STAGE[stage].ar)}
                    <span className="pill gray">{items.length}</span>
                  </h4>
                  <div className="muted" style={{ fontSize: 10, marginBottom: 10 }}>
                    {toCurrency(total)}
                  </div>
                  {items.map((o) => (
                    <div className="task-card" key={o.id}>
                      <div className="tt">{o.name}</div>
                      <div className="tm">{toCurrency(o.expectedValue)}</div>
                      {o.lostReason && (
                        <div className="tm" style={{ color: 'var(--danger)' }}>{o.lostReason}</div>
                      )}
                      <div className="tm" style={{ gap: 5, marginTop: 4 }}>
                        {OPEN_STAGES.includes(o.stage) && (
                          <>
                            <button className="btn sm" onClick={() => setConfirm({ opp: o, kind: 'win' })} title={t('Win', 'كسب')}>✓</button>
                            <button className="btn sm danger" onClick={() => { setLoseReason(''); setConfirm({ opp: o, kind: 'lose' }); }} title={t('Lose', 'خسارة')}>✗</button>
                            <button className="btn sm" onClick={() => openEdit(o)}>{t('Edit', 'تعديل')}</button>
                          </>
                        )}
                        {o.stage === 'Won' && !o.convertedClientId && (
                          <button className="btn sm primary" onClick={() => openConvert(o)}>
                            → {t('Convert', 'تحويل')}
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
            emptyText={t('No opportunities found.', 'لا توجد فرص بيع.')}
          />
          <Pagination meta={meta} page={page} onPage={setPage} labels={labels} />
        </div>
      )}

      <Modal
        open={!!modal}
        title={
          modal === 'create'
            ? t('New Opportunity', 'فرصة جديدة')
            : t('Edit Opportunity', 'تعديل فرصة')
        }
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
        open={!!confirm}
        title={
          confirm?.kind === 'win'
            ? t('Mark as Won', 'تعليم كمكسوبة')
            : confirm?.kind === 'lose'
              ? t('Mark as Lost', 'تعليم كخسارة')
              : confirm?.kind === 'convert'
                ? t('Convert to Client', 'تحويل إلى عميل')
                : t('Move Stage', 'تغيير المرحلة')
        }
        onClose={() => setConfirm(null)}
        size="sm"
        loading={transition.loading}
        footer={
          <>
            <CancelButton onClose={() => setConfirm(null)} labels={labels} />
            <button
              className={confirm?.kind === 'lose' ? 'btn danger' : 'btn primary'}
              onClick={runAction}
              disabled={transition.loading}
              type="button"
            >
              {confirm?.kind === 'convert' ? t('Convert', 'تحويل') : t('Confirm', 'تأكيد')}
            </button>
          </>
        }
      >
        {confirm?.kind === 'convert' && (
          <>
            <p className="note" style={{ marginBottom: 12 }}>
              {t(
                'Create a new client record from this opportunity or link to an existing matching client.',
                'أنشئ سجل عميل جديد من هذه الفرصة أو اربطها بعميل موجود.',
              )}
            </p>
            {matches.length > 0 && (
              <div className="field">
                <label htmlFor="existing-client-match">{t('Possible matching clients', 'عملاء مطابقون محتملون')}</label>
                <select
                  id="existing-client-match"
                  value={linkClientId}
                  onChange={(e) => setLinkClientId(e.target.value)}
                >
                  <option value="">{t('Create new client instead', 'إنشاء عميل جديد بدلاً من ذلك')}</option>
                  {matches.map((m) => (
                    <option key={m.clientId} value={m.clientId}>
                      {m.name} ({m.matchedOn.join(', ')})
                    </option>
                  ))}
                </select>
              </div>
            )}
            {!linkClientId && (
              <Form
                schema={convertSchema}
                values={convertClient}
                onChange={(k, v) => setConvertClient((c) => ({ ...c, [k]: v }))}
                onSubmit={() => runAction()}
                hideSubmit
                labels={labels}
              />
            )}
          </>
        )}

        {confirm?.kind === 'lose' && (
          <>
            <div className="note" style={{ marginBottom: 12 }}>
              {t('A loss reason is required.', 'يلزم إدخال سبب الخسارة.')}
            </div>
            <div className="field" style={{ marginBottom: 0 }}>
              <label htmlFor="opp-lose-reason">{t('Reason for loss', 'سبب الخسارة')} *</label>
              <textarea
                id="opp-lose-reason"
                value={loseReason}
                maxLength={1000}
                onChange={(e) => setLoseReason(e.target.value)}
              />
            </div>
          </>
        )}

        {confirm && !['convert', 'lose'].includes(confirm.kind) && (
          <div className="note">
            {confirm.kind === 'win'
              ? t('Won opportunities can be converted into clients.', 'يمكن تحويل الفرص المكسوبة إلى عملاء.')
              : t('Moves the deal forward in the pipeline.', 'ينقل الصفقة للأمام في المسار.')}
          </div>
        )}
      </Modal>
    </>
  );
}
