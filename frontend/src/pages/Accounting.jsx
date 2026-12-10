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
import { genIdempotencyKey, toDateOnly, toHumanDate, toCurrency } from '../lib/http.js';
import { notifyError, notifySuccess } from '../lib/toast.js';

const TABS = [
  { key: 'accounts', en: 'Chart of Accounts', ar: 'دليل الحسابات' },
  { key: 'journal', en: 'Journal Entries', ar: 'قيود اليومية' },
  { key: 'trial', en: 'Trial Balance', ar: 'ميزان المراجعة' },
  { key: 'balances', en: 'Account Balances', ar: 'أرصدة الحسابات' },
  { key: 'ledger', en: 'General Ledger', ar: 'دفتر الأستاذ' },
  { key: 'reconciliation', en: 'Reconciliation', ar: 'التسوية' },
];

const ACCOUNT_TYPES = ['Asset', 'Liability', 'Equity', 'Revenue', 'Expense'];
const ACCOUNT_TYPE_AR = {
  Asset: 'أصول',
  Liability: 'خصوم',
  Equity: 'حقوق ملكية',
  Revenue: 'إيرادات',
  Expense: 'مصروفات',
};

const STATUS = {
  Draft: { cls: 'gray', en: 'Draft', ar: 'مسودة' },
  Posted: { cls: 'green', en: 'Posted', ar: 'مُرحّل' },
  Reversed: { cls: 'amber', en: 'Reversed', ar: 'معكوس' },
};

const INITIAL_TODAY = toDateOnly(new Date());
const INITIAL_YEAR_START = `${new Date().getFullYear()}-01-01`;

export default function Accounting({ labels }) {
  const t = labels.get;
  const todayIso = INITIAL_TODAY;
  const yearStartIso = INITIAL_YEAR_START;

  const [tab, setTab] = useState('accounts');

  // Accounts state
  const [accPage, setAccPage] = useState(1);
  const [accTypeFilter, setAccTypeFilter] = useState('');
  const [accSearch, setAccSearch] = useState('');

  // Journal state
  const [jPage, setJPage] = useState(1);
  const [jStatusFilter, setJStatusFilter] = useState('');
  const [jSearch, setJSearch] = useState('');

  // Balances / Trial / Reconciliation date
  const [asOfDate, setAsOfDate] = useState(todayIso);
  const [balPage, setBalPage] = useState(1);

  // Ledger state
  const [ledgerAccountId, setLedgerAccountId] = useState('');
  const [ledgerFrom, setLedgerFrom] = useState(yearStartIso);
  const [ledgerTo, setLedgerTo] = useState(todayIso);
  const [ledgerPage, setLedgerPage] = useState(1);

  // Modals
  const [modal, setModal] = useState(null); // null | 'create-account' | 'edit-account' | 'create-entry' | 'edit-entry'
  const [form, setForm] = useState({ lines: [] });
  const [confirm, setConfirm] = useState(null); // { kind: 'post'|'delete', entry }
  const [reverseTarget, setReverseTarget] = useState(null);
  const [reverseReason, setReverseReason] = useState('');
  const [reverseDate, setReverseDate] = useState(todayIso);
  const [detailEntry, setDetailEntry] = useState(null);

  const accounts = useAsync(
    () => {
      const params = { page: accPage, pageSize: 15 };
      if (accTypeFilter) params.type = accTypeFilter;
      if (accSearch.trim()) params.search = accSearch.trim();
      return api.get('/chart-of-accounts', { params });
    },
    [accPage, accTypeFilter, accSearch],
  );
  const accountOptionsList = useAsync(
    () => api.get('/chart-of-accounts', { params: { page: 1, pageSize: 100 } }),
    [],
  );
  const journal = useAsync(
    () => {
      const params = { page: jPage, pageSize: 15 };
      if (jStatusFilter) params.status = jStatusFilter;
      if (jSearch.trim()) params.search = jSearch.trim();
      return api.get('/journal-entries', { params });
    },
    [jPage, jStatusFilter, jSearch],
  );
  const trial = useAsync(
    () => api.get('/trial-balance', { params: { asOfDate } }),
    [asOfDate],
  );
  const balances = useAsync(
    () => api.get('/account-balances', { params: { asOfDate, page: balPage, pageSize: 20 } }),
    [asOfDate, balPage],
  );
  const ledger = useAsync(
    () =>
      ledgerAccountId && ledgerFrom && ledgerTo
        ? api.get(`/ledger/accounts/${ledgerAccountId}`, {
            params: { from: ledgerFrom, to: ledgerTo, page: ledgerPage, pageSize: 20 },
          })
        : Promise.resolve(null),
    [ledgerAccountId, ledgerFrom, ledgerTo, ledgerPage],
  );
  const reconciliation = useAsync(
    () => api.get('/accounting/reconciliation', { params: { asOfDate } }),
    [asOfDate],
  );

  const accMeta = normalizePage(accounts.data);
  const jMeta = normalizePage(journal.data);
  const balMeta = normalizePage(balances.data);
  const ledgerMeta = normalizePage(
    ledger.data
      ? {
          items: ledger.data.lines,
          page: ledger.data.page,
          pageSize: ledger.data.pageSize,
          totalCount: ledger.data.totalCount,
          totalPages: ledger.data.totalPages,
        }
      : null,
  );

  const allAccItems = normalizePage(accountOptionsList.data).items ?? [];
  const accOptions = allAccItems.map((a) => ({
    value: a.id,
    label: `${a.code} · ${a.name}`,
    isActive: a.isActive,
  }));

  const saveAccount = useMutation((body) => {
    if (modal === 'create-account') return api.post('/chart-of-accounts', body);
    return api.put(`/chart-of-accounts/${form.id}`, { ...body, version: form.version });
  });

  const saveEntry = useMutation((body) => {
    if (modal === 'create-entry') return api.post('/journal-entries', body);
    return api.put(`/journal-entries/${form.id}`, { ...body, version: form.version });
  });

  const reverseEntry = useMutation((entry) =>
    api.post(
      `/journal-entries/${entry.id}/reverse`,
      {
        reason: reverseReason.trim(),
        reversalDate: reverseDate || todayIso,
        version: entry.version,
      },
      { headers: { 'Idempotency-Key': genIdempotencyKey() } },
    ),
  );

  async function submitAccount(values) {
    try {
      await saveAccount.mutate({
        code: values.code?.trim(),
        name: values.name?.trim(),
        type: values.type,
        parentId: values.parentId || null,
        description: values.description?.trim() || null,
      });
      setModal(null);
      accounts.reload();
      accountOptionsList.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function toggleAccount(acc) {
    const action = acc.isActive ? 'deactivate' : 'activate';
    try {
      await api.post(`/chart-of-accounts/${acc.id}/${action}`, { version: acc.version });
      accounts.reload();
      accountOptionsList.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function submitEntry(values) {
    const lines = (form.lines ?? [])
      .filter((l) => l.accountId)
      .map((l) => ({
        accountId: l.accountId,
        debit: Number(l.debit) || 0,
        credit: Number(l.credit) || 0,
        description: l.description?.trim() || null,
      }));
    try {
      await saveEntry.mutate({
        entryDate: values.entryDate,
        reference: values.reference?.trim() || null,
        description: values.description?.trim() || null,
        lines,
      });
      setModal(null);
      journal.reload();
      trial.reload();
    } catch {
      /* shown in modal */
    }
  }

  async function openEditEntry(summary) {
    saveEntry.reset();
    try {
      const full = await api.get(`/journal-entries/${summary.id}`);
      setForm({
        ...full,
        lines: (full.lines ?? []).map((l) => ({
          accountId: l.accountId,
          debit: l.debit,
          credit: l.credit,
          description: l.description ?? '',
        })),
      });
      setModal('edit-entry');
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function openDetailEntry(summary) {
    try {
      const full = await api.get(`/journal-entries/${summary.id}`);
      setDetailEntry(full);
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function validateEntry(entry) {
    try {
      const res = await api.post(`/journal-entries/${entry.id}/validate`);
      if (res?.isValid) {
        notifySuccess(t('Journal entry is valid and balanced.', 'القيد صالح ومتوازن.'));
      } else {
        const msg = (res?.issues ?? []).map((i) => i.message).join('; ') || t('Validation failed.', 'فشل التحقق.');
        notifyError(msg);
      }
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function runEntryConfirm() {
    if (!confirm) return;
    const { kind, entry } = confirm;
    try {
      if (kind === 'post') {
        await api.post(
          `/journal-entries/${entry.id}/post`,
          { version: entry.version },
          { headers: { 'Idempotency-Key': genIdempotencyKey() } },
        );
      } else if (kind === 'delete') {
        await api.delete(`/journal-entries/${entry.id}`, {
          params: { version: entry.version },
        });
      }
      setConfirm(null);
      journal.reload();
      trial.reload();
      balances.reload();
      reconciliation.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  async function submitReverse() {
    if (!reverseTarget || !reverseReason.trim()) return;
    try {
      await reverseEntry.mutate(reverseTarget);
      setReverseTarget(null);
      setReverseReason('');
      journal.reload();
      trial.reload();
      balances.reload();
      reconciliation.reload();
    } catch (err) {
      notifyError(err.message);
    }
  }

  /* ---- journal lines editor ---- */
  function addLine() {
    setForm((f) => ({ ...f, lines: [...(f.lines ?? []), { accountId: '', debit: 0, credit: 0, description: '' }] }));
  }
  function updateLine(i, key, val) {
    setForm((f) => {
      const lines = [...(f.lines ?? [])];
      const next =
        key === 'debit' || key === 'credit'
          ? Math.max(0, Number(val) || 0)
          : val;
      lines[i] = { ...lines[i], [key]: next };
      return { ...f, lines };
    });
  }
  function removeLine(i) {
    setForm((f) => ({ ...f, lines: (f.lines ?? []).filter((_, idx) => idx !== i) }));
  }

  const totalDebit = (form.lines ?? []).reduce((s, l) => s + (Number(l.debit) || 0), 0);
  const totalCredit = (form.lines ?? []).reduce((s, l) => s + (Number(l.credit) || 0), 0);
  const difference = totalDebit - totalCredit;

  const entrySchema = [
    { name: 'entryDate', label: t('Entry Date', 'تاريخ القيد'), type: 'date', required: true },
    { name: 'reference', label: t('Reference', 'المرجع'), maxLength: 100 },
    { name: 'description', label: t('Description', 'الوصف'), maxLength: 1000 },
  ];

  const accountSchema = [
    { name: 'code', label: t('Code', 'الكود'), required: true, maxLength: 30 },
    { name: 'name', label: t('Name', 'الاسم'), required: true, maxLength: 200 },
    {
      name: 'type',
      label: t('Type', 'النوع'),
      type: 'select',
      options: ACCOUNT_TYPES.map((x) => ({ value: x, en: x, ar: ACCOUNT_TYPE_AR[x] })),
      required: true,
    },
    {
      name: 'parentId',
      label: t('Parent Account', 'الحساب الأب'),
      type: 'select',
      options: accOptions.filter((o) => o.value !== form.id),
    },
    { name: 'description', label: t('Description', 'الوصف'), type: 'textarea', maxLength: 1000 },
  ];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Accounting', 'المحاسبة')}</h1>
          <div className="page-sub">
            {t('Chart of accounts, journal entries, ledger, and balances.', 'دليل الحسابات وقيود اليومية ودفتر الأستاذ والأرصدة.')}
          </div>
        </div>
        <div className="head-actions">
          {tab === 'accounts' && (
            <button
              className="btn primary"
              onClick={() => {
                saveAccount.reset();
                setForm({});
                setModal('create-account');
              }}
            >
              + {t('New Account', 'حساب جديد')}
            </button>
          )}
          {tab === 'journal' && (
            <button
              className="btn primary"
              onClick={() => {
                saveEntry.reset();
                setForm({ entryDate: todayIso, lines: [{ accountId: '', debit: 0, credit: 0, description: '' }] });
                setModal('create-entry');
              }}
            >
              + {t('New Journal Entry', 'قيد جديد')}
            </button>
          )}
        </div>
      </div>

      <div className="chips">
        {TABS.map((tb) => (
          <button
            key={tb.key}
            className={`chip ${tab === tb.key ? 'on' : ''}`}
            onClick={() => setTab(tb.key)}
          >
            {t(tb.en, tb.ar)}
          </button>
        ))}
      </div>

      {tab === 'accounts' && (
        <>
          <div className="filters">
            <input
              type="search"
              value={accSearch}
              onChange={(e) => { setAccSearch(e.target.value); setAccPage(1); }}
              placeholder={t('Search code or name…', 'ابحث بالكود أو الاسم…')}
              aria-label={t('Search accounts', 'بحث الحسابات')}
            />
            <select
              value={accTypeFilter}
              onChange={(e) => { setAccTypeFilter(e.target.value); setAccPage(1); }}
              aria-label={t('Filter by account type', 'تصفية حسب نوع الحساب')}
            >
              <option value="">{t('All types', 'كل الأنواع')}</option>
              {ACCOUNT_TYPES.map((tp) => (
                <option key={tp} value={tp}>{t(tp, ACCOUNT_TYPE_AR[tp])}</option>
              ))}
            </select>
          </div>
          <div className="card">
            <DataTable
              columns={[
                { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
                { key: 'name', header: t('Name', 'الاسم') },
                { key: 'type', header: t('Type', 'النوع'), render: (r) => t(r.type, ACCOUNT_TYPE_AR[r.type] ?? r.type) },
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
                      <button
                        className="btn sm"
                        onClick={() => {
                          saveAccount.reset();
                          setForm({ ...r, parentId: r.parentId ?? '' });
                          setModal('edit-account');
                        }}
                      >
                        {t('Edit', 'تعديل')}
                      </button>
                      <button
                        className={`btn sm ${r.isActive ? 'danger' : ''}`}
                        onClick={() => toggleAccount(r)}
                      >
                        {r.isActive ? t('Deactivate', 'تعطيل') : t('Activate', 'تفعيل')}
                      </button>
                    </div>
                  ),
                },
              ]}
              rows={accMeta.items}
              loading={accounts.loading}
              error={accounts.error}
              emptyText={t('No accounts found.', 'لا توجد حسابات.')}
            />
            <Pagination meta={accMeta} page={accPage} onPage={setAccPage} labels={labels} />
          </div>
        </>
      )}

      {tab === 'journal' && (
        <>
          <div className="filters">
            <input
              type="search"
              value={jSearch}
              onChange={(e) => { setJSearch(e.target.value); setJPage(1); }}
              placeholder={t('Search entry #, reference, description…', 'ابحث برقم القيد أو المرجع…')}
              aria-label={t('Search journal entries', 'بحث قيود اليومية')}
            />
            <select
              value={jStatusFilter}
              onChange={(e) => { setJStatusFilter(e.target.value); setJPage(1); }}
              aria-label={t('Filter by status', 'تصفية حسب الحالة')}
            >
              <option value="">{t('All statuses', 'كل الحالات')}</option>
              {Object.keys(STATUS).map((s) => (
                <option key={s} value={s}>{t(STATUS[s].en, STATUS[s].ar)}</option>
              ))}
            </select>
          </div>
          <div className="card">
            <DataTable
              columns={[
                { key: 'entryNumber', header: t('Entry #', 'رقم القيد'), className: 'mono' },
                { key: 'entryDate', header: t('Date', 'التاريخ'), render: (r) => toHumanDate(r.entryDate) },
                { key: 'reference', header: t('Reference', 'المرجع'), render: (r) => r.reference ?? '—' },
                {
                  key: 'sourceType',
                  header: t('Source', 'المصدر'),
                  render: (r) => <span className="pill blue">{r.sourceType}</span>,
                },
                { key: 'totalDebit', header: t('Debit', 'مدين'), align: 'end', render: (r) => toCurrency(r.totalDebit) },
                { key: 'totalCredit', header: t('Credit', 'دائن'), align: 'end', render: (r) => toCurrency(r.totalCredit) },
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
                      <button className="btn sm ghost" onClick={() => openDetailEntry(r)}>
                        {t('View', 'عرض')}
                      </button>
                      {r.status === 'Draft' && (
                        <>
                          <button className="btn sm" onClick={() => openEditEntry(r)}>
                            {t('Edit', 'تعديل')}
                          </button>
                          <button className="btn sm" onClick={() => validateEntry(r)}>
                            {t('Validate', 'فحص')}
                          </button>
                          <button className="btn sm primary" onClick={() => setConfirm({ kind: 'post', entry: r })}>
                            {t('Post', 'ترحيل')}
                          </button>
                          <button className="btn sm danger" onClick={() => setConfirm({ kind: 'delete', entry: r })}>
                            {t('Delete', 'حذف')}
                          </button>
                        </>
                      )}
                      {r.status === 'Posted' && (
                        <button
                          className="btn sm danger"
                          onClick={() => {
                            reverseEntry.reset();
                            setReverseReason('');
                            setReverseDate(todayIso);
                            setReverseTarget(r);
                          }}
                        >
                          {t('Reverse', 'عكس')}
                        </button>
                      )}
                    </div>
                  ),
                },
              ]}
              rows={jMeta.items}
              loading={journal.loading}
              error={journal.error}
              emptyText={t('No journal entries found.', 'لا توجد قيود.')}
            />
            <Pagination meta={jMeta} page={jPage} onPage={setJPage} labels={labels} />
          </div>
        </>
      )}

      {(tab === 'trial' || tab === 'balances' || tab === 'reconciliation') && (
        <div className="filters">
          <div className="field" style={{ marginBottom: 0, flexDirection: 'row', alignItems: 'center', gap: 8 }}>
            <label htmlFor="acct-as-of">{t('As of date', 'حتى تاريخ')}</label>
            <input
              id="acct-as-of"
              type="date"
              value={asOfDate}
              onChange={(e) => { setAsOfDate(e.target.value || todayIso); setBalPage(1); }}
            />
          </div>
        </div>
      )}

      {tab === 'trial' && (
        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('Trial Balance', 'ميزان المراجعة')}</div>
            {trial.data && (
              <span className={`pill ${trial.data.isBalanced ? 'green' : 'red'}`}>
                {trial.data.isBalanced ? t('✓ Balanced', '✓ متوازن') : t('✗ Unbalanced', '✗ غير متوازن')}
              </span>
            )}
          </div>
          <DataTable
            columns={[
              { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
              { key: 'name', header: t('Account', 'الحساب') },
              { key: 'type', header: t('Type', 'النوع') },
              { key: 'debitBalance', header: t('Debit', 'مدين'), align: 'end', render: (r) => toCurrency(r.debitBalance) },
              { key: 'creditBalance', header: t('Credit', 'دائن'), align: 'end', render: (r) => toCurrency(r.creditBalance) },
            ]}
            rows={trial.data?.accounts ?? []}
            loading={trial.loading}
            error={trial.error}
            emptyText={t('No trial balance data.', 'لا توجد بيانات ميزان.')}
          />
          {trial.data && (
            <div className="drawer" style={{ marginTop: 12 }}>
              <div className="total-row"><span>{t('Total Debit', 'إجمالي المدين')}</span><b>{toCurrency(trial.data.totalDebit)}</b></div>
              <div className="total-row"><span>{t('Total Credit', 'إجمالي الدائن')}</span><b>{toCurrency(trial.data.totalCredit)}</b></div>
            </div>
          )}
        </div>
      )}

      {tab === 'balances' && (
        <div className="card">
          <DataTable
            columns={[
              { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
              { key: 'name', header: t('Account', 'الحساب') },
              { key: 'type', header: t('Type', 'النوع') },
              { key: 'debitTotal', header: t('Debit total', 'إجمالي المدين'), align: 'end', render: (row) => toCurrency(row.debitTotal) },
              { key: 'creditTotal', header: t('Credit total', 'إجمالي الدائن'), align: 'end', render: (row) => toCurrency(row.creditTotal) },
              {
                key: 'balance',
                header: t('Balance', 'الرصيد'),
                align: 'end',
                render: (row) => `${toCurrency(row.balance)} ${row.balanceSide === 'Debit' ? t('Dr', 'مدين') : t('Cr', 'دائن')}`,
              },
            ]}
            rows={balMeta.items}
            loading={balances.loading}
            error={balances.error}
            emptyText={t('No account balances found.', 'لا توجد أرصدة حسابات.')}
          />
          <Pagination meta={balMeta} page={balPage} onPage={setBalPage} labels={labels} />
        </div>
      )}

      {tab === 'ledger' && (
        <>
          <div className="card mb" style={{ display: 'flex', gap: 12, flexWrap: 'wrap', alignItems: 'end' }}>
            <div className="field" style={{ minWidth: 240, marginBottom: 0 }}>
              <label htmlFor="ledger-account">{t('Account', 'الحساب')}</label>
              <select
                id="ledger-account"
                value={ledgerAccountId}
                onChange={(event) => { setLedgerAccountId(event.target.value); setLedgerPage(1); }}
              >
                <option value="">{t('Select an account…', 'اختر حسابًا…')}</option>
                {accOptions.map((option) => (
                  <option key={option.value} value={option.value}>{option.label}</option>
                ))}
              </select>
            </div>
            <div className="field" style={{ marginBottom: 0 }}>
              <label htmlFor="ledger-from">{t('From', 'من')}</label>
              <input id="ledger-from" type="date" value={ledgerFrom} onChange={(event) => { setLedgerFrom(event.target.value); setLedgerPage(1); }} />
            </div>
            <div className="field" style={{ marginBottom: 0 }}>
              <label htmlFor="ledger-to">{t('To', 'إلى')}</label>
              <input id="ledger-to" type="date" value={ledgerTo} onChange={(event) => { setLedgerTo(event.target.value); setLedgerPage(1); }} />
            </div>
          </div>
          <div className="card">
            {ledger.data && (
              <div className="card-h">
                <div className="card-t">{ledger.data.accountCode} · {ledger.data.accountName}</div>
                <span>
                  {t('Opening:', 'الافتتاحي:')} {toCurrency(ledger.data.openingBalance)} · {t('Closing:', 'الختامي:')} {toCurrency(ledger.data.closingBalance)}
                </span>
              </div>
            )}
            <DataTable
              columns={[
                { key: 'entryDate', header: t('Date', 'التاريخ'), render: (row) => toHumanDate(row.entryDate) },
                { key: 'entryNumber', header: t('Entry #', 'رقم القيد'), className: 'mono' },
                { key: 'sourceType', header: t('Source', 'المصدر') },
                { key: 'description', header: t('Description', 'الوصف'), render: (row) => row.description || '—' },
                { key: 'debit', header: t('Debit', 'مدين'), align: 'end', render: (row) => toCurrency(row.debit) },
                { key: 'credit', header: t('Credit', 'دائن'), align: 'end', render: (row) => toCurrency(row.credit) },
                { key: 'runningBalance', header: t('Running balance', 'الرصيد الجاري'), align: 'end', render: (row) => toCurrency(row.runningBalance) },
              ]}
              rows={ledgerMeta.items}
              loading={ledger.loading}
              error={ledger.error}
              emptyText={
                ledgerAccountId
                  ? t('No ledger movements in this period.', 'لا توجد حركات في هذه الفترة.')
                  : t('Select an account to view its ledger.', 'اختر حسابًا لعرض دفتر الأستاذ.')
              }
            />
            <Pagination meta={ledgerMeta} page={ledgerPage} onPage={setLedgerPage} labels={labels} />
          </div>
        </>
      )}

      {tab === 'reconciliation' && (
        <div className="card">
          {reconciliation.error ? (
            <div className="err-box">{reconciliation.error}</div>
          ) : reconciliation.data && (
            <>
              <div className="card-h">
                <div className="card-t">{t('Receivables reconciliation', 'تسوية حسابات العملاء')}</div>
                <span className={`pill ${reconciliation.data.isReconciled ? 'green' : 'red'}`}>
                  {reconciliation.data.isReconciled ? t('Reconciled', 'متطابق') : t('Difference found', 'يوجد فرق')}
                </span>
              </div>
              <div className="drawer">
                <div className="total-row"><span>{t('As of', 'حتى تاريخ')}</span><b>{reconciliation.data.asOfDate}</b></div>
                <div className="total-row"><span>{t('Open invoice balance', 'رصيد الفواتير المفتوحة')}</span><b>{toCurrency(reconciliation.data.invoiceOpenBalanceTotal)}</b></div>
                <div className="total-row"><span>{t('Receivable ledger balance', 'رصيد دفتر العملاء')}</span><b>{toCurrency(reconciliation.data.receivableLedgerBalance)}</b></div>
                <div className="total-row big"><span>{t('Difference', 'الفرق')}</span><b>{toCurrency(reconciliation.data.difference)}</b></div>
              </div>
            </>
          )}
          {reconciliation.loading && <div className="skeleton" style={{ height: 140 }} />}
        </div>
      )}

      {/* ---- Journal entry create / edit modal ---- */}
      <Modal
        open={modal === 'create-entry' || modal === 'edit-entry'}
        title={modal === 'create-entry' ? t('New Journal Entry', 'قيد جديد') : `${t('Edit Draft Entry', 'تعديل مسودة القيد')} · ${form.entryNumber ?? ''}`}
        onClose={() => setModal(null)}
        size="xl"
        loading={saveEntry.loading}
        footer={
          <>
            <CancelButton onClose={() => setModal(null)} labels={labels} />
            <button
              className="btn primary"
              type="button"
              disabled={saveEntry.loading || !form.entryDate}
              onClick={() => submitEntry(form)}
            >
              {saveEntry.loading ? t('Saving…', 'جارٍ الحفظ…') : t('Save Draft', 'حفظ كمسودة')}
            </button>
          </>
        }
      >
        {saveEntry.error && <div className="err-box" style={{ marginBottom: 12 }}>{saveEntry.error}</div>}

        <Form
          schema={entrySchema}
          values={form}
          onChange={(k, v) => setForm((f) => ({ ...f, [k]: v }))}
          onSubmit={submitEntry}
          hideSubmit
          labels={labels}
        />

        <div className="section-label">{t('Lines', 'السطور')}</div>
        <div className="table-wrap" style={{ maxHeight: 240, overflow: 'auto' }}>
          <table>
            <thead>
              <tr>
                <th>{t('Account', 'الحساب')}</th>
                <th>{t('Description', 'الوصف')}</th>
                <th>{t('Debit', 'مدين')}</th>
                <th>{t('Credit', 'دائن')}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {(form.lines ?? []).map((l, i) => (
                <tr key={i}>
                  <td>
                    <select
                      style={lineInput}
                      value={l.accountId}
                      onChange={(e) => updateLine(i, 'accountId', e.target.value)}
                    >
                      <option value="">{t('Select…', 'اختر…')}</option>
                      {accOptions.filter((o) => o.isActive || o.value === l.accountId).map((o) => (
                        <option key={o.value} value={o.value}>{o.label}</option>
                      ))}
                    </select>
                  </td>
                  <td>
                    <input
                      style={lineInput}
                      value={l.description ?? ''}
                      placeholder={t('Line memo…', 'بيان السطر…')}
                      onChange={(e) => updateLine(i, 'description', e.target.value)}
                    />
                  </td>
                  <td>
                    <input
                      style={{ ...lineInput, width: 100 }}
                      type="number"
                      min="0"
                      step="0.01"
                      value={l.debit}
                      onChange={(e) => updateLine(i, 'debit', e.target.value)}
                    />
                  </td>
                  <td>
                    <input
                      style={{ ...lineInput, width: 100 }}
                      type="number"
                      min="0"
                      step="0.01"
                      value={l.credit}
                      onChange={(e) => updateLine(i, 'credit', e.target.value)}
                    />
                  </td>
                  <td>
                    <button className="btn sm danger" type="button" onClick={() => removeLine(i)} aria-label={t('Remove line', 'حذف السطر')}>✕</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <button className="btn sm" type="button" onClick={addLine} style={{ marginTop: 8 }}>
          + {t('Add Line', 'إضافة سطر')}
        </button>

        <div className="drawer" style={{ marginTop: 12 }}>
          <div className="total-row"><span>{t('Total Debit', 'إجمالي المدين')}</span><b>{toCurrency(totalDebit)}</b></div>
          <div className="total-row"><span>{t('Total Credit', 'إجمالي الدائن')}</span><b>{toCurrency(totalCredit)}</b></div>
          <div className="total-row big">
            <span>{t('Difference', 'الفرق')}</span>
            <b style={{ color: difference === 0 ? 'var(--green)' : 'var(--danger)' }}>
              {toCurrency(Math.abs(difference))}
            </b>
          </div>
        </div>
        <p className="note" style={{ marginTop: 10 }}>
          {t(
            'Drafts may be saved unbalanced, but debit total must equal credit total before posting. Posted entries are immutable.',
            'يمكن حفظ المسودة غير متوازنة، لكن يجب تساوي المدين والدائن قبل الترحيل. القيود المُرحّلة غير قابلة للتعديل.',
          )}
        </p>
      </Modal>

      {/* ---- Journal entry detail modal ---- */}
      <Modal
        open={!!detailEntry}
        title={`${t('Journal Entry', 'قيد يومية')} · ${detailEntry?.entryNumber ?? ''}`}
        onClose={() => setDetailEntry(null)}
        size="lg"
        footer={<CancelButton onClose={() => setDetailEntry(null)} labels={labels} />}
      >
        {detailEntry && (
          <>
            <div className="drawer mb">
              <div className="total-row"><span>{t('Date', 'التاريخ')}</span><b>{toHumanDate(detailEntry.entryDate)}</b></div>
              <div className="total-row"><span>{t('Source', 'المصدر')}</span><b>{detailEntry.sourceType}</b></div>
              <div className="total-row"><span>{t('Reference', 'المرجع')}</span><b>{detailEntry.reference ?? '—'}</b></div>
              <div className="total-row"><span>{t('Description', 'الوصف')}</span><b>{detailEntry.description ?? '—'}</b></div>
              <div className="total-row"><span>{t('Status', 'الحالة')}</span><StatusPill value={detailEntry.status} map={STATUS} labels={labels} /></div>
            </div>
            <DataTable
              columns={[
                { key: 'accountCode', header: t('Code', 'الكود'), className: 'mono' },
                { key: 'accountName', header: t('Account', 'الحساب') },
                { key: 'description', header: t('Description', 'الوصف'), render: (l) => l.description ?? '—' },
                { key: 'debit', header: t('Debit', 'مدين'), align: 'end', render: (l) => toCurrency(l.debit) },
                { key: 'credit', header: t('Credit', 'دائن'), align: 'end', render: (l) => toCurrency(l.credit) },
              ]}
              rows={detailEntry.lines ?? []}
              emptyText={t('No lines.', 'لا توجد سطور.')}
            />
          </>
        )}
      </Modal>

      {/* ---- Account create / edit modal ---- */}
      <Modal
        open={modal === 'create-account' || modal === 'edit-account'}
        title={modal === 'create-account' ? t('New Account', 'حساب جديد') : t('Edit Account', 'تعديل حساب')}
        onClose={() => setModal(null)}
        size="sm"
        loading={saveAccount.loading}
        footer={<CancelButton onClose={() => setModal(null)} labels={labels} />}
      >
        {saveAccount.error && <div className="err-box" style={{ marginBottom: 12 }}>{saveAccount.error}</div>}
        <Form
          schema={accountSchema}
          values={form}
          onChange={(k, v) => setForm((f) => ({ ...f, [k]: v }))}
          onSubmit={submitAccount}
          submitLabel={modal === 'create-account' ? t('Create', 'إنشاء') : t('Save', 'حفظ')}
          labels={labels}
        />
      </Modal>

      {/* ---- Post / Delete confirm ---- */}
      <ConfirmDialog
        open={!!confirm}
        title={confirm?.kind === 'delete' ? t('Delete Draft Entry', 'حذف المسودة') : t('Post Journal Entry', 'ترحيل القيد')}
        message={
          confirm?.kind === 'delete'
            ? t('This permanently removes the draft journal entry.', 'سيتم حذف مسودة القيد نهائياً.')
            : t(
                'Posting makes the entry permanent and posts it to the ledger. It cannot be edited afterwards.',
                'الترحيل يجعل القيد نهائياً ويسجله في دفتر الأستاذ. لا يمكن تعديله بعدها.',
              )
        }
        confirmLabel={confirm?.kind === 'delete' ? t('Delete', 'حذف') : t('Post', 'ترحيل')}
        danger={confirm?.kind === 'delete'}
        onConfirm={runEntryConfirm}
        onClose={() => setConfirm(null)}
        labels={labels}
      />

      {/* ---- Reverse Posted Entry modal ---- */}
      <Modal
        open={!!reverseTarget}
        title={`${t('Reverse Journal Entry', 'عكس القيد')} · ${reverseTarget?.entryNumber ?? ''}`}
        onClose={() => setReverseTarget(null)}
        size="sm"
        loading={reverseEntry.loading}
        footer={
          <>
            <CancelButton onClose={() => setReverseTarget(null)} labels={labels} />
            <button
              className="btn danger"
              type="button"
              disabled={reverseEntry.loading || !reverseReason.trim()}
              onClick={submitReverse}
            >
              {t('Reverse', 'عكس')}
            </button>
          </>
        }
      >
        {reverseEntry.error && <div className="err-box" style={{ marginBottom: 12 }}>{reverseEntry.error}</div>}
        <div className="note" style={{ marginBottom: 12 }}>
          {t(
            'Creates a compensating posted entry with debits and credits swapped, and marks the original entry as Reversed.',
            'ينشئ قيداً معكوساً مرحّلاً مع تبديل المدين والدائن، ويعلّم القيد الأصلي كمعكوس.',
          )}
        </div>
        <div className="field">
          <label htmlFor="je-reverse-date">{t('Reversal Date', 'تاريخ العكس')}</label>
          <input id="je-reverse-date" type="date" value={reverseDate} onChange={(e) => setReverseDate(e.target.value)} />
        </div>
        <div className="field" style={{ marginBottom: 0 }}>
          <label htmlFor="je-reverse-reason">{t('Reason', 'السبب')} *</label>
          <textarea
            id="je-reverse-reason"
            value={reverseReason}
            maxLength={500}
            onChange={(e) => setReverseReason(e.target.value)}
          />
        </div>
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
