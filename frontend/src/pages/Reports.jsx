import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import api from '../api.js';
import { useAsync, useCurrentUser, useMutation } from '../hooks.js';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { PERMS, hasPermission } from '../lib/auth.js';
import { toCurrency, toHumanDate } from '../lib/http.js';
import { notifyError, notifySuccess } from '../lib/toast.js';

const TYPES = [
  { key: 'revenue', dtoType: 'Revenue', perm: PERMS.ReportsRevenueRead, en: 'Revenue', ar: 'الإيرادات' },
  { key: 'expenses', dtoType: 'Expenses', perm: PERMS.ReportsExpensesRead, en: 'Expenses', ar: 'المصروفات' },
  { key: 'profit-and-loss', dtoType: 'ProfitAndLoss', perm: PERMS.ReportsProfitAndLossRead, en: 'Profit & Loss', ar: 'الأرباح والخسائر' },
  { key: 'accounts-receivable', dtoType: 'AccountsReceivable', perm: PERMS.ReportsAccountsReceivableRead, en: 'Receivables', ar: 'المستحقات' },
  { key: 'cash-flow', dtoType: 'CashFlow', perm: PERMS.ReportsCashFlowRead, en: 'Cash Flow', ar: 'التدفق النقدي' },
  { key: 'trial-balance', dtoType: 'TrialBalance', perm: PERMS.ReportsTrialBalanceRead, en: 'Trial Balance', ar: 'ميزان المراجعة' },
  { key: 'financial-kpis', dtoType: null, perm: PERMS.ReportsFinancialKpisRead, en: 'Financial KPIs', ar: 'مؤشرات مالية' },
  { key: 'operational-kpis', dtoType: null, perm: PERMS.ReportsOperationalKpisRead, en: 'Operational KPIs', ar: 'مؤشرات تشغيلية' },
];

function defaultPeriod() {
  const now = new Date();
  const start = `${now.getFullYear()}-01-01`;
  const today = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
  return { start, today };
}

function fmtPct(value) {
  if (value === null || value === undefined) return '—';
  const n = Number(value);
  return Number.isFinite(n) ? `${n.toFixed(1)}%` : '—';
}

export default function Reports({ labels }) {
  const t = labels.get;
  const user = useCurrentUser();
  const [searchParams, setSearchParams] = useSearchParams();
  const visibleTypes = TYPES.filter((r) => hasPermission(r.perm, user));
  const fallbackKey = visibleTypes[0]?.key ?? 'revenue';
  const requestedType = searchParams.get('type');
  const type = visibleTypes.some((r) => r.key === requestedType) ? requestedType : fallbackKey;
  const defaults = defaultPeriod();
  const [from, setFrom] = useState(searchParams.get('from') || defaults.start);
  const [to, setTo] = useState(searchParams.get('to') || defaults.today);
  const [arPage, setArPage] = useState(1);
  const [lastJob, setLastJob] = useState(null);

  const activeMeta = visibleTypes.find((r) => r.key === type);
  const canGenerate = hasPermission(PERMS.ReportsGenerate, user) && Boolean(activeMeta?.dtoType);
  const generateReport = useMutation((body) => api.post('/reports/generate', body));

  const setReportType = (nextType) => {
    const next = new URLSearchParams(searchParams);
    next.set('type', nextType);
    setSearchParams(next, { replace: true });
    setArPage(1);
  };

  const usesAsOf = type === 'accounts-receivable' || type === 'trial-balance';
  const params = usesAsOf
    ? {
        asOfDate: to || defaults.today,
        ...(type === 'accounts-receivable' ? { page: arPage, pageSize: 15 } : {}),
      }
    : { from: from || defaults.start, to: to || defaults.today };

  const report = useAsync(
    () => (visibleTypes.length > 0 ? api.get(`/reports/${type}`, { params }) : Promise.resolve(null)),
    [type, from, to, arPage, visibleTypes.length],
  );
  const d = report.data ?? {};

  async function triggerBackgroundReport() {
    if (!activeMeta?.dtoType) return;
    try {
      const reportParameters = usesAsOf
        ? { AsOfDate: to || defaults.today }
        : { From: from || defaults.start, To: to || defaults.today };
      const res = await generateReport.mutate({
        reportType: activeMeta.dtoType,
        parameters: reportParameters,
      });
      setLastJob(res);
      notifySuccess(t('Report generation queued in background jobs.', 'تمت جدولة إنشاء التقرير في المهام الخلفية.'));
    } catch (err) {
      notifyError(err.message);
    }
  }

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Reports', 'التقارير')}</h1>
          <div className="page-sub">{t('Financial and operational reports.', 'التقارير المالية والتشغيلية.')}</div>
        </div>
        {canGenerate && (
          <div className="head-actions">
            <button
              type="button"
              className="btn ghost"
              disabled={generateReport.loading}
              onClick={triggerBackgroundReport}
            >
              {generateReport.loading ? t('Queuing…', 'جارٍ الجدولة…') : t('Generate in Background', 'إنشاء في الخلفية')}
            </button>
          </div>
        )}
      </div>

      {lastJob?.jobId && (
        <div className="card mb" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 12, padding: '10px 14px' }}>
          <span style={{ fontSize: 12 }}>
            {t('Background report queued:', 'تمت جدولة التقرير:')} <code className="mono">{lastJob.jobId}</code> ({lastJob.status})
          </span>
          {hasPermission(PERMS.JobsRead, user) && (
            <Link className="btn ghost" style={{ padding: '4px 10px', fontSize: 11 }} to="/jobs">
              {t('Open Background Jobs', 'عرض المهام الخلفية')}
            </Link>
          )}
        </div>
      )}

      {visibleTypes.length === 0 ? (
        <div className="card">
          <div className="empty">{t('You do not have permission to view reports.', 'ليست لديك صلاحية لعرض التقارير.')}</div>
        </div>
      ) : (
        <>
      <div className="chips">
        {visibleTypes.map((r) => (
          <button
            key={r.key}
            className={`chip ${type === r.key ? 'on' : ''}`}
            onClick={() => setReportType(r.key)}
          >
            {t(r.en, r.ar)}
          </button>
        ))}
      </div>

      <div className="card mb">
        <div className="filters" style={{ marginBottom: 0 }}>
          {!usesAsOf && (
            <div className="field" style={{ marginBottom: 0, flexDirection: 'row', alignItems: 'center', gap: 8 }}>
              <label htmlFor="report-from">{t('From', 'من')}</label>
              <input id="report-from" type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
            </div>
          )}
          <div className="field" style={{ marginBottom: 0, flexDirection: 'row', alignItems: 'center', gap: 8 }}>
            <label htmlFor="report-to">{usesAsOf ? t('As of', 'بتاريخ') : t('To', 'إلى')}</label>
            <input
              id="report-to"
              type="date"
              value={to}
              onChange={(e) => { setTo(e.target.value); setArPage(1); }}
            />
          </div>
          <button
            className="btn sm"
            onClick={() => {
              const p = defaultPeriod();
              setFrom(p.start);
              setTo(p.today);
              setArPage(1);
            }}
          >
            ⟳ {t('Reset period', 'إعادة الفترة')}
          </button>
        </div>
      </div>

      <div className="card">
        {report.loading && <div className="skeleton" style={{ height: 180 }} />}
        {report.error && <div className="err-box">{report.error}</div>}

        {!report.loading && !report.error && (
          <>
            <div className="card-h">
              <div className="card-t">
                {t(TYPES.find((x) => x.key === type)?.en ?? type,
                   TYPES.find((x) => x.key === type)?.ar ?? type)}
              </div>
              {d.meta?.generatedAt && (
                <span className="muted mono" style={{ fontSize: 10 }}>
                  {toHumanDate(d.meta.generatedAt)} · {d.meta.dataSource ?? '—'}
                </span>
              )}
            </div>

            {(type === 'revenue' || type === 'expenses') && (
              <>
                <div className="grid g3 mb">
                  <Kpi
                    label={t(
                      type === 'revenue' ? 'Total Revenue' : 'Total Expenses',
                      type === 'revenue' ? 'إجمالي الإيرادات' : 'إجمالي المصروفات',
                    )}
                    value={toCurrency(type === 'revenue' ? d.totalRevenue : d.totalExpenses)}
                  />
                </div>
                <DataTable
                  columns={[
                    { key: 'label', header: t('Category', 'الفئة') },
                    { key: 'amount', header: t('Amount', 'المبلغ'), align: 'end', render: (r) => toCurrency(r.amount) },
                  ]}
                  rows={d.breakdown ?? []}
                  emptyText={t('No data for this period.', 'لا توجد بيانات لهذه الفترة.')}
                />
              </>
            )}

            {type === 'profit-and-loss' && (
              <>
                <div className="grid g3 mb">
                  <Kpi label={t('Revenue', 'الإيرادات')} value={toCurrency(d.revenueTotal)} />
                  <Kpi label={t('Expenses', 'المصروفات')} value={toCurrency(d.expenseTotal)} />
                  <Kpi label={t('Net Profit', 'صافي الربح')} value={toCurrency(d.netProfit)} accent="var(--green)" />
                </div>
                <div className="grid g2">
                  <div>
                    <div className="section-label">{t('Revenue Accounts', 'حسابات الإيرادات')}</div>
                    <DataTable
                      columns={[
                        { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
                        { key: 'name', header: t('Account', 'الحساب') },
                        { key: 'amount', header: t('Amount', 'المبلغ'), align: 'end', render: (r) => toCurrency(r.amount) },
                      ]}
                      rows={d.revenueLines ?? []}
                      emptyText={t('No revenue lines.', 'لا توجد سطور إيرادات.')}
                    />
                  </div>
                  <div>
                    <div className="section-label">{t('Expense Accounts', 'حسابات المصروفات')}</div>
                    <DataTable
                      columns={[
                        { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
                        { key: 'name', header: t('Account', 'الحساب') },
                        { key: 'amount', header: t('Amount', 'المبلغ'), align: 'end', render: (r) => toCurrency(r.amount) },
                      ]}
                      rows={d.expenseLines ?? []}
                      emptyText={t('No expense lines.', 'لا توجد سطور مصروفات.')}
                    />
                  </div>
                </div>
              </>
            )}

            {type === 'accounts-receivable' && (
              <>
                <div className="grid g3 mb">
                  <Kpi label={t('Outstanding', 'المستحقات')} value={toCurrency(d.totalOutstanding)} />
                  <Kpi label={t('Overdue', 'المتأخرة')} value={toCurrency(d.totalOverdue)} accent="var(--danger)" />
                  <Kpi label={t('Open Invoices', 'الفواتير المفتوحة')} value={String(d.totalCount ?? 0)} />
                </div>
                {(d.agingBuckets ?? []).length > 0 && (
                  <div className="drawer mb">
                    <div className="section-label" style={{ marginTop: 0 }}>{t('Aging Buckets', 'فترات الاستحقاق')}</div>
                    <div style={{ display: 'flex', gap: 16, flexWrap: 'wrap' }}>
                      {d.agingBuckets.map((b) => (
                        <div key={b.bucket} style={{ minWidth: 100 }}>
                          <div className="muted" style={{ fontSize: 11 }}>{b.bucket}</div>
                          <b>{toCurrency(b.amount)}</b>
                        </div>
                      ))}
                    </div>
                  </div>
                )}
                <DataTable
                  columns={[
                    { key: 'invoiceNumber', header: t('Invoice #', 'رقم الفاتورة'), className: 'mono' },
                    { key: 'clientName', header: t('Client', 'العميل') },
                    { key: 'dueDate', header: t('Due Date', 'الاستحقاق'), render: (r) => toHumanDate(r.dueDate) },
                    { key: 'remainingBalance', header: t('Remaining', 'المتبقي'), align: 'end', render: (r) => toCurrency(r.remainingBalance) },
                    { key: 'daysOverdue', header: t('Days Overdue', 'أيام التأخير'), align: 'end' },
                  ]}
                  rows={d.invoices ?? []}
                  emptyText={t('No receivables.', 'لا توجد مستحقات.')}
                />
                <Pagination
                  meta={{ page: d.page ?? arPage, pages: d.totalPages ?? 1, total: d.totalCount ?? 0 }}
                  page={arPage}
                  onPage={setArPage}
                  labels={labels}
                />
              </>
            )}

            {type === 'cash-flow' && (
              <>
                <div className="grid g3 mb">
                  <Kpi label={t('Inflow', 'التدفقات الداخلة')} value={toCurrency(d.inflow)} />
                  <Kpi label={t('Outflow', 'التدفقات الخارجة')} value={toCurrency(d.outflow)} accent="var(--danger)" />
                  <Kpi label={t('Net', 'الصافي')} value={toCurrency(d.net)} />
                </div>
                <DataTable
                  columns={[
                    { key: 'period', header: t('Period', 'الفترة') },
                    { key: 'inflow', header: t('Inflow', 'داخل'), align: 'end', render: (r) => toCurrency(r.inflow) },
                    { key: 'outflow', header: t('Outflow', 'خارج'), align: 'end', render: (r) => toCurrency(r.outflow) },
                    { key: 'net', header: t('Net', 'صافي'), align: 'end', render: (r) => toCurrency(r.net) },
                  ]}
                  rows={d.series ?? []}
                  emptyText={t('No cash flow data.', 'لا توجد بيانات تدفق نقدي.')}
                />
              </>
            )}

            {type === 'trial-balance' && (
              <>
                <div className="card-h">
                  <div className="card-t">{t('Accounts', 'الحسابات')}</div>
                  <span className={`pill ${d.isBalanced ? 'green' : 'red'}`}>
                    {d.isBalanced ? t('✓ Balanced', '✓ متوازن') : t('✗ Unbalanced', '✗ غير متوازن')}
                  </span>
                </div>
                <DataTable
                  columns={[
                    { key: 'code', header: t('Code', 'الكود'), className: 'mono' },
                    { key: 'name', header: t('Account', 'الحساب') },
                    { key: 'debitBalance', header: t('Debit', 'مدين'), align: 'end', render: (r) => toCurrency(r.debitBalance) },
                    { key: 'creditBalance', header: t('Credit', 'دائن'), align: 'end', render: (r) => toCurrency(r.creditBalance) },
                  ]}
                  rows={d.accounts ?? []}
                  emptyText={t('No trial balance data.', 'لا توجد بيانات ميزان.')}
                />
              </>
            )}

            {type === 'financial-kpis' && (
              <>
                <div className="grid g3 mb">
                  <Kpi label={t('Revenue', 'الإيرادات')} value={toCurrency(d.totalRevenue)} />
                  <Kpi label={t('Expenses', 'المصروفات')} value={toCurrency(d.totalExpenses)} />
                  <Kpi label={t('Net Profit', 'صافي الربح')} value={toCurrency(d.netProfit)} accent="var(--green)" />
                  <Kpi label={t('Outstanding Receivables', 'المستحقات المفتوحة')} value={toCurrency(d.outstandingReceivables)} />
                  <Kpi label={t('Overdue', 'المتأخرة')} value={toCurrency(d.overdueAmount)} accent="var(--danger)" />
                  <Kpi label={t('Collection Rate', 'نسبة التحصيل')} value={fmtPct(d.collectionRate)} />
                </div>
                {(d.unavailable?.length ?? 0) > 0 && (
                  <p className="note">
                    {t('Some figures are unavailable: ', 'بعض الأرقام غير متاحة: ')}
                    {d.unavailable.join(', ')}
                  </p>
                )}
              </>
            )}

            {type === 'operational-kpis' && (
              <>
                <div className="grid g4 mb">
                  <Kpi label={t('Active Assignments', 'التكليفات النشطة')} value={String(d.activeAssignments ?? 0)} />
                  <Kpi label={t('Task Completion', 'إكمال المهام')} value={fmtPct(d.taskCompletionRate)} />
                  <Kpi label={t('On-Time Delivery', 'التسليم في الموعد')} value={fmtPct(d.onTimeDeliveryRate)} />
                  <Kpi label={t('Overdue Tasks', 'المهام المتأخرة')} value={String(d.overdueTasks ?? 0)} accent="var(--danger)" />
                </div>
                <div className="section-label">{t('Employee Workload', 'عبء عمل الموظفين')}</div>
                <DataTable
                  columns={[
                    { key: 'name', header: t('Employee', 'الموظف') },
                    { key: 'openTasks', header: t('Open Tasks', 'المهام المفتوحة'), align: 'end' },
                    { key: 'overdueTasks', header: t('Overdue Tasks', 'المهام المتأخرة'), align: 'end' },
                  ]}
                  rows={d.workload ?? []}
                  emptyText={t('No workload data.', 'لا توجد بيانات عبء عمل.')}
                />
                {(d.unavailable?.length ?? 0) > 0 && (
                  <p className="note" style={{ marginTop: 12 }}>
                    {t('Some figures are unavailable: ', 'بعض الأرقام غير متاحة: ')}
                    {d.unavailable.join(', ')}
                  </p>
                )}
              </>
            )}
          </>
        )}
      </div>
        </>
      )}
    </>
  );
}

function Kpi({ label, value, accent }) {
  return (
    <div className="card" style={{ padding: 14 }}>
      <div className="card-t" style={{ fontSize: 12 }}>{label}</div>
      <div className="kpi-val" style={{ marginTop: 6, fontSize: 21, color: accent }}>
        {value}
      </div>
    </div>
  );
}
