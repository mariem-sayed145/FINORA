import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { BarChart3, Calendar, CheckCircle2, DollarSign, FileText, Receipt, Sparkles, Users, Wallet } from 'lucide-react';
import api from '../api.js';
import { useAsync, useCurrentUser } from '../hooks.js';
import { PERMS, canAccessRoute, getAvailableDashboards, hasPermission } from '../lib/auth.js';
import { toCurrency, toDateOnly, toHumanDate, toHumanDateTime } from '../lib/http.js';

function greeting(lang) {
  const h = new Date().getHours();
  const ar = h < 12 ? 'صباح الخير' : 'مساء الخير';
  const en = h < 12 ? 'Good Morning' : h < 18 ? 'Good Afternoon' : 'Good Evening';
  return lang === 'ar' ? ar : en;
}

function todayLabel(lang) {
  return new Date().toLocaleDateString(lang === 'ar' ? 'ar-EG' : 'en-US', {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  });
}

function clockLabel() {
  return new Date().toLocaleTimeString('en-US', {
    hour: '2-digit',
    minute: '2-digit',
    hour12: true,
  });
}

function signedInName() {
  try {
    return JSON.parse(localStorage.getItem('finora_user') ?? 'null')?.fullName?.trim() ?? '';
  } catch {
    return '';
  }
}

function sparkPath(values, width = 120, height = 28) {
  const nums = (values ?? []).map((v) => Number(v) || 0);
  if (nums.length === 0) return `M0 ${height - 4} L${width} ${height - 4}`;

  const max = Math.max(...nums);
  const min = Math.min(...nums);
  const span = max - min || 1;
  const stepX = width / Math.max(1, nums.length - 1);

  const points = nums.map((v, i) => {
    const x = i * stepX;
    const y = max === 0 ? height - 4 : height - 4 - ((v - min) / span) * (height - 8);
    return `${x.toFixed(1)} ${y.toFixed(1)}`;
  });

  return `M${points.join(' L')}`;
}

function compact(value) {
  const n = Number(value) || 0;
  if (n >= 1_000_000) return `${(n / 1_000_000).toFixed(n % 1_000_000 === 0 ? 0 : 1)}M`;
  if (n >= 1_000) return `${(n / 1_000).toFixed(n % 1_000 === 0 ? 0 : 1)}K`;
  return String(Math.round(n));
}

function monthBounds(offsetMonths = 0) {
  const now = new Date();
  const start = new Date(now.getFullYear(), now.getMonth() + offsetMonths, 1);
  const end =
    offsetMonths === 0
      ? now
      : new Date(now.getFullYear(), now.getMonth() + offsetMonths + 1, 0);
  return { from: toDateOnly(start), to: toDateOnly(end) };
}

function revenuePeriod(monthCount) {
  const to = new Date();
  const from = new Date(to.getFullYear(), to.getMonth() - monthCount + 1, 1);
  return { from: toDateOnly(from), to: toDateOnly(to) };
}

const COLORS = {
  red: 'var(--brand-primary)',
  blue: 'var(--blue)',
  green: 'var(--green)',
  amber: 'var(--accent)',
};

function Spark({ tone, id, values }) {
  const line = sparkPath(values);
  return (
    <svg className="spark" viewBox="0 0 120 28" preserveAspectRatio="none" aria-hidden="true">
      <defs>
        <linearGradient id={id} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor={COLORS[tone]} stopOpacity=".35" />
          <stop offset="1" stopColor={COLORS[tone]} stopOpacity="0" />
        </linearGradient>
      </defs>
      <path d={`${line} V28 H0 Z`} fill={`url(#${id})`} fillOpacity=".55" />
      <path d={line} fill="none" stroke={COLORS[tone]} strokeWidth="1.8" />
    </svg>
  );
}

function Kpi({ tone, icon, label, value, change, id, sparkValues }) {
  return (
    <div className={`card kpi c-${tone}`}>
      <div className="kpi-ico">
        <span className="ico">{icon}</span>
      </div>
      <div className="kpi-body">
        <div className="kpi-label">{label}</div>
        <div className="kpi-val">{value}</div>
        {change && <div className="kpi-change">{change}</div>}
      </div>
      <Spark tone={tone} id={id} values={sparkValues} />
    </div>
  );
}

const ICONS = {
  clients: <Users size={21} color="#fff" strokeWidth={2} aria-hidden="true" />,
  contracts: <FileText size={21} color="#fff" strokeWidth={2} aria-hidden="true" />,
  tasks: <CheckCircle2 size={21} color="#fff" strokeWidth={2} aria-hidden="true" />,
  revenue: <DollarSign size={21} color="#fff" strokeWidth={2} aria-hidden="true" />,
};

function ManagementDashboardView({ labels, user }) {
  const t = labels.get;
  const lang = labels.lang;
  const [range, setRange] = useState('3M');
  const [teamRange, setTeamRange] = useState('this');

  const canFinance = hasPermission(PERMS.DashboardsFinanceRead, user);
  const canInvoices = hasPermission(PERMS.InvoicesRead, user);
  const canClients = hasPermission(PERMS.ClientsRead, user);
  const canContracts = hasPermission(PERMS.ContractsRead, user);
  const canTasks = hasPermission(PERMS.TasksRead, user);
  const canAudit = hasPermission(PERMS.AuditRead, user);
  const canRevReport = hasPermission(PERMS.ReportsRevenueRead, user);
  const canOpsReport = hasPermission(PERMS.ReportsOperationalKpisRead, user);

  const dash = useAsync(() => api.get('/dashboards/management'), []);
  const finance = useAsync(() => (canFinance ? api.get('/dashboards/finance') : Promise.resolve(null)), [canFinance]);
  const invoices = useAsync(
    () => (canInvoices ? api.get('/invoices', { params: { PageNumber: 1, PageSize: 3 } }) : Promise.resolve(null)),
    [canInvoices],
  );
  const upcoming = useAsync(
    () => (canTasks ? api.get('/tasks', { params: { Status: 'ToDo', PageNumber: 1, PageSize: 3 } }) : Promise.resolve(null)),
    [canTasks],
  );
  const activity = useAsync(
    () => (canAudit ? api.get('/audit-logs', { params: { PageNumber: 1, PageSize: 3 } }) : Promise.resolve(null)),
    [canAudit],
  );
  const selectedMonthCount = { '3M': 3, '6M': 6, '1Y': 12 }[range] ?? 3;
  const selectedRevenuePeriod = revenuePeriod(selectedMonthCount);
  const revenueReport = useAsync(
    () => (canRevReport ? api.get('/reports/revenue', { params: { ...selectedRevenuePeriod, groupBy: 'Month' } }) : Promise.resolve(null)),
    [range, canRevReport],
  );
  const clientRows = useAsync(
    () => (canClients ? api.get('/clients', { params: { PageNumber: 1, PageSize: 100 } }) : Promise.resolve(null)),
    [canClients],
  );
  const contractRows = useAsync(
    () => (canContracts ? api.get('/contracts', { params: { Status: 'Active', PageNumber: 1, PageSize: 100 } }) : Promise.resolve(null)),
    [canContracts],
  );
  const taskRows = useAsync(
    () => (canTasks ? api.get('/tasks', { params: { Status: 'Completed', PageNumber: 1, PageSize: 100 } }) : Promise.resolve(null)),
    [canTasks],
  );

  const teamPeriod = teamRange === 'this' ? monthBounds(0) : monthBounds(-1);
  const opsKpis = useAsync(
    () => (canOpsReport ? api.get('/reports/operational-kpis', { params: teamPeriod }) : Promise.resolve(null)),
    [teamRange, canOpsReport],
  );

  function cumulativeSeries(rows, dateField) {
    const items = (rows?.items ?? []).filter((r) => r[dateField]);
    const now = new Date();
    const months = [];
    for (let i = 11; i >= 0; i--) {
      months.push(new Date(now.getFullYear(), now.getMonth() - i, 1));
    }
    let running = Math.max(0, (rows?.totalCount ?? items.length) - items.length);
    return months.map((m) => {
      const end = new Date(m.getFullYear(), m.getMonth() + 1, 0, 23, 59, 59);
      running += items.filter((r) => {
        const dt = new Date(r[dateField]);
        return dt <= end && dt > new Date(m.getFullYear(), m.getMonth(), 0);
      }).length;
      return running;
    });
  }

  const clientSpark = cumulativeSeries(clientRows.data, 'createdAt');
  const contractSpark = cumulativeSeries(contractRows.data, 'startDate');
  const taskSpark = cumulativeSeries(taskRows.data, 'completedAt');

  const clientNames = Object.fromEntries(
    (clientRows.data?.items ?? []).map((c) => [c.id, c.name]),
  );

  const d = dash.data ?? {};
  const f = finance.data ?? {};
  const recentInvoices = invoices.data?.items ?? [];
  const upcomingTasks = upcoming.data?.items ?? [];
  const activityRows = activity.data?.items ?? [];

  function growth(series) {
    const values = (series ?? []).map((v) => Number(v) || 0);
    if (values.length < 2) return null;
    const previous = values[values.length - 2];
    const current = values[values.length - 1];
    if (previous === 0) return current > 0 ? '+100%' : null;
    const pct = ((current - previous) / Math.abs(previous)) * 100;
    if (!Number.isFinite(pct)) return null;
    return `${pct >= 0 ? '↑ +' : '↓ '}${Math.round(Math.abs(pct))}%`;
  }

  const revenueByMonth = new Map(
    (revenueReport.data?.breakdown ?? []).map((item) => [item.key, Number(item.amount) || 0]),
  );
  const periodStart = new Date(`${selectedRevenuePeriod.from}T00:00:00`);
  const chartPoints = Array.from({ length: selectedMonthCount }, (_, index) => {
    const month = new Date(
      periodStart.getFullYear(),
      periodStart.getMonth() + index,
      1,
    );
    const key = `${month.getFullYear()}-${String(month.getMonth() + 1).padStart(2, '0')}`;
    return {
      period: month.toLocaleDateString(lang === 'ar' ? 'ar-EG' : 'en-US', { month: 'short', year: '2-digit' }),
      revenue: revenueByMonth.get(key) ?? 0,
    };
  });
  const salesTotal = Number(revenueReport.data?.totalRevenue ?? 0);
  const peak = Math.max(1, ...chartPoints.map((p) => Number(p.revenue ?? 0)));
  const hasRevenue = chartPoints.some((p) => Number(p.revenue ?? 0) > 0);
  const hotIndex = hasRevenue
    ? chartPoints.reduce(
        (best, p, i) =>
          Number(p.revenue ?? 0) > Number(chartPoints[best]?.revenue ?? 0) ? i : best,
        0,
      )
    : -1;

  const trend = Array.isArray(d.trend) ? d.trend : [];

  const categories = Array.isArray(f.expensesSummary?.topCategories)
    ? f.expensesSummary.topCategories
    : [];
  const categoryTotal = categories.reduce((s, c) => s + Number(c.amount ?? 0), 0);
  const palette = ['var(--blue)', 'var(--cyan)', 'var(--navy)'];
  const fallbackLabels = [
    t('Services', 'الخدمات'),
    t('Consulting', 'الاستشارات'),
    t('Audit', 'التدقيق'),
  ];
  const usedCategories =
    categories.length > 0 && categoryTotal > 0 ? categories.slice(0, 3) : [];

  const dist = [0, 1, 2].map((i) => {
    const c = usedCategories[i];
    return {
      label: c?.name ?? fallbackLabels[i],
      pct:
        c && categoryTotal > 0
          ? Math.round((Number(c.amount ?? 0) / categoryTotal) * 100)
          : 0,
      color: palette[i],
    };
  });
  if (dist[0].pct > 0) {
    const sum = dist.reduce((s, x) => s + x.pct, 0);
    dist[dist.length - 1].pct += 100 - sum;
  }

  const ringStops = dist[0].pct
    ? `conic-gradient(${dist[0].color} 0 ${dist[0].pct}%, ${dist[1].color} ${dist[0].pct}% ${
        dist[0].pct + dist[1].pct
      }%, ${dist[2].color} ${dist[0].pct + dist[1].pct}% 100%)`
    : 'conic-gradient(var(--ring-track) 0 100%)';

  const teamRows = (opsKpis.data?.workload ?? []).slice(0, 4).map((w) => {
    const total = w.openTasks + w.overdueTasks;
    const pct = total === 0 ? 100 : Math.max(0, Math.round(((total - w.overdueTasks) / total) * 100));
    return { name: w.name, pct };
  });
  const teamColors = ['var(--blue)', 'var(--cyan)', 'var(--green)', 'var(--navy)'];

  const err = dash.error ?? finance.error ?? clientRows.error ?? contractRows.error ?? taskRows.error ?? null;

  return (
    <>
      {err && !dash.data && (
        <div className="err-box mb">
          {t('Failed to load dashboard: ', 'تعذر تحميل لوحة التحكم: ')}
          {err}
        </div>
      )}

      <div className="grid g4 mb">
        <Kpi
          tone="red"
          icon={ICONS.clients}
          id="ks-clients"
          label={t('Total Clients', 'إجمالي العملاء')}
          value={clientRows.loading ? '…' : (clientRows.data?.totalCount ?? 0)}
          change={growth(clientSpark)}
          sparkValues={clientSpark}
        />
        <Kpi
          tone="blue"
          icon={ICONS.contracts}
          id="ks-contracts"
          label={t('Active Contracts', 'العقود النشطة')}
          value={contractRows.loading ? '…' : (contractRows.data?.totalCount ?? 0)}
          change={growth(contractSpark)}
          sparkValues={contractSpark}
        />
        <Kpi
          tone="green"
          icon={ICONS.tasks}
          id="ks-tasks"
          label={t('Completed Tasks', 'المهام المكتملة')}
          value={taskRows.loading ? '…' : (taskRows.data?.totalCount ?? 0)}
          change={growth(taskSpark)}
          sparkValues={taskSpark}
        />
        <Kpi
          tone="amber"
          icon={ICONS.revenue}
          id="ks-revenue"
          label={t('Revenue in period', 'إيرادات الفترة')}
          value={revenueReport.loading ? '…' : `$${toCurrency(salesTotal)}`}
          change={growth(chartPoints.map((p) => p.revenue))}
          sparkValues={chartPoints.map((p) => p.revenue)}
        />
      </div>

      <div className="grid d3-grid mb">
        <div className="card">
          <div className="card-h">
            <div className="card-t">
              <span className="t-ico" style={{ color: 'var(--accent2)' }}>
                <svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
                  <rect x="3" y="13" width="4" height="8" rx="1" />
                  <rect x="10" y="8" width="4" height="13" rx="1" />
                  <rect x="17" y="3" width="4" height="18" rx="1" />
                </svg>
              </span>
              <span>{t('Sales Overview', 'نظرة عامة على المبيعات')}</span>
            </div>
            <div className="tabs">
              {['3M', '6M', '1Y'].map((r) => (
                <button
                  key={r}
                  className={`tab ${range === r ? 'on' : ''}`}
                  onClick={() => setRange(r)}
                  type="button"
                >
                  {r}
                </button>
              ))}
            </div>
          </div>

          {revenueReport.loading ? (
            <div className="skeleton" style={{ height: 220 }} />
          ) : revenueReport.error ? (
            <div className="err-box">{revenueReport.error}</div>
          ) : !hasRevenue ? (
            <div className="chart-empty" style={{ height: 220 }}>
              <svg width="30" height="30" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" aria-hidden="true">
                <rect x="3" y="13" width="4" height="8" rx="1" />
                <rect x="10" y="8" width="4" height="13" rx="1" />
                <rect x="17" y="3" width="4" height="18" rx="1" />
              </svg>
              <b>
                {t('No posted revenue in this period', 'لا توجد إيرادات مُرحّلة خلال هذه الفترة')}
              </b>
              <span>
                {t('Revenue is calculated from posted ledger entries.', 'يتم حساب الإيرادات من قيود دفتر الأستاذ المُرحّلة.')}
              </span>
            </div>
          ) : (
            <>
              <div className="chart-area">
                <div className="y-axis">
                  {[1, 0.75, 0.5, 0.25].map((frac) => (
                    <span key={frac}>${compact(peak * frac)}</span>
                  ))}
                  <span>$0</span>
                </div>
                <div className="plot">
                  <div className="gridlines"><i /><i /><i /><i /><i /></div>
                  <div className="bars" data-range={range}>
                    {chartPoints.map((p, i) => {
                      const value = Number(p.revenue ?? 0);
                      const h = value === 0 ? 2 : Math.max(6, (value / peak) * 100);
                      const isHot = i === hotIndex;
                      return (
                        <div
                          className={`bar-wrap ${isHot ? 'hot' : ''} ${value === 0 ? 'zero' : ''}`}
                          key={`${p.period}-${i}`}
                          title={`${p.period}: $${toCurrency(value)}`}
                        >
                          <div
                            className="bar"
                            style={{
                              height: `${h}%`,
                              animationDelay: `${i * 28}ms`,
                            }}
                          />
                          <div className="tooltip">
                            <b>{p.period}</b>
                            <span><i />${toCurrency(value)}</span>
                          </div>
                          {isHot && <div className="marker" />}
                        </div>
                      );
                    })}
                  </div>
                </div>
              </div>
              <div className="x-axis">
                {(() => {
                  const n = chartPoints.length;
                  const idx = [0, Math.floor((n - 1) / 2), n - 1];
                  return idx.map((k, j) => (
                    <span key={j}>{chartPoints[k]?.period}</span>
                  ));
                })()}
              </div>
            </>
          )}
        </div>

        <div className="card">
          <div className="card-h">
            <div className="card-t">
              <span className="t-ico" style={{ color: 'var(--accent2)' }}>
                <svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
                  <path d="M12 2a10 10 0 1 0 10 10h-10z" />
                  <path d="M13 1v10h10A10 10 0 0 0 13 1z" />
                </svg>
              </span>
              <span>{t('Expense Distribution', 'توزيع المصروفات')}</span>
            </div>
          </div>
          <div className="donut-wrap">
            <div className="donut" style={{ background: ringStops }}>
              <div className="donut-hole">
                <b>{dist[0].pct}%</b>
                <span>{dist[0].label}</span>
              </div>
            </div>
            <div className="legend">
              {dist.map((s) => (
                <div key={s.label}>
                  <i className="sw" style={{ background: s.color }} />
                  <span>{s.label}</span>
                  <b>{s.pct}%</b>
                </div>
              ))}
            </div>
          </div>
        </div>

        <div className="right-stack">
          <div className="card tasks-card">
            <div className="card-h">
              <div className="card-t">
                <span className="t-ico" style={{ color: 'var(--accent2)' }}>
                  <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                    <rect x="3.5" y="3.5" width="17" height="17" rx="4" />
                    <path d="m8 12 3 3 5-6" />
                  </svg>
                </span>
                <span>{t('Upcoming Tasks', 'المهام القادمة')}</span>
              </div>
              <Link className="link" to="/tasks">{t('View All →', 'عرض الكل ←')}</Link>
            </div>
            <div className="task-list">
              {upcoming.loading && <div className="skeleton" style={{ height: 90 }} />}
              {!upcoming.loading && upcomingTasks.length === 0 && (
                <div className="empty" style={{ padding: '22px 0' }}>
                  {t('No open tasks.', 'لا توجد مهام مفتوحة.')}
                </div>
              )}
              {upcomingTasks.map((row) => (
                <div className="task-row" key={row.id}>
                  <span className="ring" />
                  <div className="ti">
                    <b>{row.title}</b>
                    <span>
                      {row.assignmentName ?? '—'} · {row.deadline ? toHumanDate(row.deadline) : '—'}
                    </span>
                  </div>
                  <span
                    className={`pill ${
                      row.priority === 'High' || row.priority === 'Urgent' || row.priority === 'Critical'
                        ? 'red'
                        : row.priority === 'Medium'
                          ? 'amber'
                          : 'blue'
                    }`}
                  >
                    {row.priority ?? '—'}
                  </span>
                </div>
              ))}
            </div>
          </div>

          <div className="card activity-card">
            <div className="card-h">
              <div className="card-t">
                <span className="t-ico" style={{ color: 'var(--accent2)' }}>
                  <svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
                    <path d="M13 2 4.5 13.5H11l-1 8.5L19.5 10H13z" />
                  </svg>
                </span>
                <span>{t('Recent Activity', 'النشاط الأخير')}</span>
              </div>
              <Link className="link" to="/audit-logs">{t('View All →', 'عرض الكل ←')}</Link>
            </div>
            <div className="activity">
              {activity.loading && <div className="skeleton" style={{ height: 70 }} />}
              {!activity.loading && activityRows.length === 0 && (
                <div className="empty" style={{ padding: '18px 0' }}>
                  {t('No activity recorded.', 'لا يوجد نشاط مسجل.')}
                </div>
              )}
              {activityRows.map((a) => (
                <div className="act" key={a.id}>
                  <span className="act-dot" />
                  <div className="tx">
                    <span>{a.action} </span>
                    <b className="mono">{a.entityType}</b>
                  </div>
                  <span className="tm">{toHumanDateTime(a.occurredAt)}</span>
                </div>
              ))}
            </div>
          </div>
        </div>
      </div>

      <div className="grid d3-grid row3">
        <div className="card">
          <div className="card-h">
            <div className="card-t">
              <span className="t-ico" style={{ color: 'var(--brand-primary)' }}>
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" aria-hidden="true">
                  <rect x="4" y="2.8" width="16" height="18.4" rx="2.4" />
                  <path d="M8 8h8M8 12h8M8 16h4.5" />
                </svg>
              </span>
              <span>{t('Recent Invoices', 'أحدث الفواتير')}</span>
            </div>
            <Link className="link" to="/invoices">{t('View All →', 'عرض الكل ←')}</Link>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t('Invoice #', 'رقم الفاتورة')}</th>
                  <th>{t('Client', 'العميل')}</th>
                  <th>{t('Amount', 'المبلغ')}</th>
                  <th>{t('Status', 'الحالة')}</th>
                  <th>{t('Date', 'التاريخ')}</th>
                </tr>
              </thead>
              <tbody>
                {invoices.loading && (
                  <tr><td colSpan={5}><div className="skeleton" style={{ height: 40 }} /></td></tr>
                )}
                {!invoices.loading && recentInvoices.length === 0 && (
                  <tr>
                    <td colSpan={5} className="empty">
                      {t('No invoices yet.', 'لا توجد فواتير بعد.')}
                    </td>
                  </tr>
                )}
                {recentInvoices.map((inv) => (
                  <tr key={inv.id}>
                    <td className="mono">{inv.invoiceNumber}</td>
                    <td>{clientNames[inv.clientId] ?? '—'}</td>
                    <td>${toCurrency(inv.total)}</td>
                    <td>
                      <span
                        className={`pill ${
                          inv.status === 'Paid'
                            ? 'green'
                            : inv.status === 'Overdue'
                              ? 'red'
                              : inv.status === 'Issued'
                                ? 'blue'
                                : 'amber'
                        }`}
                      >
                        {inv.status}
                      </span>
                    </td>
                    <td>{toHumanDate(inv.issueDate ?? inv.createdAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        <div className="card">
          <div className="card-h">
            <div className="card-t">
              <span className="t-ico" style={{ color: 'var(--green)' }}>
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" aria-hidden="true">
                  <rect x="4" y="2.8" width="16" height="18.4" rx="2.4" />
                  <path d="M8 7h8" />
                  <circle cx="8.6" cy="11.6" r=".9" fill="currentColor" />
                  <circle cx="12" cy="11.6" r=".9" fill="currentColor" />
                  <circle cx="15.4" cy="11.6" r=".9" fill="currentColor" />
                  <circle cx="8.6" cy="15.4" r=".9" fill="currentColor" />
                  <circle cx="12" cy="15.4" r=".9" fill="currentColor" />
                  <circle cx="15.4" cy="15.4" r=".9" fill="currentColor" />
                </svg>
              </span>
              <span>{t('Accounting Summary', 'الملخص المحاسبي')}</span>
            </div>
            <Link className="link" to="/reports">{t('View Report →', 'عرض التقرير ←')}</Link>
          </div>
          <div className="acct-summary">
            {[
              { arrow: '↑', cls: 'up', val: d.revenue, label: t('Total Income', 'إجمالي الدخل'), stroke: 'var(--green)', id: 'ai1' },
              { arrow: '↓', cls: 'down', val: d.expenses, label: t('Total Expenses', 'إجمالي المصروفات'), stroke: 'var(--danger)', id: 'ai2' },
              { arrow: '▮', cls: 'bars', val: d.netProfit, label: t('Net Profit', 'صافي الربح'), stroke: 'var(--accent)', id: 'ai3' },
            ].map((c) => {
              const line = sparkPath(
                trend.map((p) => (c.id === 'ai1' ? p.revenue : c.id === 'ai2' ? p.expenses : p.profit)),
                140,
                42,
              );
              return (
                <div className="acct-col" key={c.id}>
                  <span className={`arrow ${c.cls}`}>{c.arrow}</span>
                  <b>${toCurrency(c.val ?? 0)}</b>
                  <span>{c.label}</span>
                  <svg viewBox="0 0 140 42" preserveAspectRatio="none" aria-hidden="true">
                    <defs>
                      <linearGradient id={c.id} x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0" stopColor={c.stroke} stopOpacity=".4" />
                        <stop offset="1" stopColor={c.stroke} stopOpacity="0" />
                      </linearGradient>
                    </defs>
                    <path d={`${line} V42 H0 Z`} fill={`url(#${c.id})`} />
                    <path d={line} fill="none" stroke={c.stroke} strokeWidth="2" />
                  </svg>
                </div>
              );
            })}
          </div>
        </div>

        <div className="card">
          <div className="card-h">
            <div className="card-t">
              <span className="t-ico" style={{ color: 'var(--accent2)' }}>
                <svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
                  <circle cx="9" cy="8" r="3.4" />
                  <circle cx="17" cy="9" r="2.6" />
                  <path d="M2.5 20c0-3.4 2.9-5.5 6.5-5.5s6.5 2.1 6.5 5.5z" />
                  <path d="M15.4 20c0-2.6 1.4-4.4 3.4-4.9 1.7.4 2.9 1.9 2.9 4.9z" />
                </svg>
              </span>
              <span>{t('Team Performance', 'أداء الفريق')}</span>
            </div>
            <select
              className="mini-select"
              value={teamRange}
              onChange={(e) => setTeamRange(e.target.value)}
              aria-label={t('Select period', 'اختر الفترة')}
            >
              <option value="this">{t('This Month', 'هذا الشهر')}</option>
              <option value="last">{t('Last Month', 'الشهر الماضي')}</option>
            </select>
          </div>
          <div className="rings">
            {opsKpis.loading ? (
              <div className="skeleton" style={{ height: 90, width: '100%' }} />
            ) : teamRows.length === 0 ? (
              <div className="empty" style={{ padding: '26px 0', width: '100%' }}>
                {t('No workload data.', 'لا توجد بيانات عبء عمل.')}
              </div>
            ) : (
              teamRows.map((r, i) => (
                <div className="ring-item" key={r.name}>
                  <div className="prog-ring" style={{ '--p': r.pct, '--c': teamColors[i % 4] }}>
                    <b>{r.pct}%</b>
                  </div>
                  <span>{r.name}</span>
                </div>
              ))
            )}
          </div>
        </div>
      </div>
    </>
  );
}

function FinanceDashboardView({ labels }) {
  const t = labels.get;
  const fin = useAsync(() => api.get('/dashboards/finance'), []);
  const f = fin.data ?? {};

  if (fin.loading) return <div className="skeleton" style={{ height: 260 }} />;
  if (fin.error) return <div className="err-box">{fin.error}</div>;

  const statusEntries = Object.entries(f.invoicesByStatus ?? {});
  const overdue = f.overdueInvoices ?? [];
  const payments = f.recentPayments ?? [];
  const topCats = f.expensesSummary?.topCategories ?? [];

  return (
    <>
      <div className="grid g4 mb">
        <div className="card">
          <div className="kpi-label">{t('Outstanding Receivables', 'الذمم القائمة')}</div>
          <div className="kpi-val">{toCurrency(f.outstandingBalances)}</div>
        </div>
        <div className="card">
          <div className="kpi-label">{t('Overdue Amount', 'المبالغ المتأخرة')}</div>
          <div className="kpi-val" style={{ color: 'var(--accent)' }}>{toCurrency(f.overdueAmount)}</div>
        </div>
        <div className="card">
          <div className="kpi-label">{t('Recorded Expenses', 'المصروفات المسجلة')}</div>
          <div className="kpi-val">{toCurrency(f.expensesSummary?.totalExpenses ?? f.expensesSummary?.recordedAmount)}</div>
          <div className="muted" style={{ fontSize: 11 }}>{f.expensesSummary?.recordedCount ?? 0} {t('records', 'سجل')}</div>
        </div>
        <div className="card">
          <div className="kpi-label">{t('Trial Balance Status', 'حالة ميزان المراجعة')}</div>
          <div style={{ marginTop: 8 }}>
            <span className={`pill ${f.trialBalanceStatus?.isBalanced ? 'green' : 'red'}`}>
              {f.trialBalanceStatus?.isBalanced ? t('Balanced', 'متوازن') : t('Out of balance', 'غير متوازن')}
            </span>
          </div>
          <div className="muted" style={{ fontSize: 11, marginTop: 6 }}>{toHumanDate(f.trialBalanceStatus?.asOfDate)}</div>
        </div>
      </div>

      <div className="grid g2 mb">
        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('Invoices by Status', 'الفواتير حسب الحالة')}</div>
            <Link className="btn ghost" style={{ padding: '4px 10px', fontSize: 11 }} to="/invoices">
              {t('View Invoices', 'عرض الفواتير')}
            </Link>
          </div>
          <div className="grid g3">
            {statusEntries.map(([st, cnt]) => (
              <div key={st} className="drawer" style={{ padding: 10 }}>
                <div className="muted" style={{ fontSize: 11 }}>{st}</div>
                <div style={{ fontSize: 18, fontWeight: 700, marginTop: 4 }}>{cnt}</div>
              </div>
            ))}
          </div>
        </div>

        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('Top Expense Categories', 'أعلى فئات المصروفات')}</div>
            <Link className="btn ghost" style={{ padding: '4px 10px', fontSize: 11 }} to="/expenses">
              {t('Expenses', 'المصروفات')}
            </Link>
          </div>
          {topCats.length === 0 ? (
            <div className="empty">{t('No expenses recorded in period.', 'لا توجد مصروفات في هذه الفترة.')}</div>
          ) : (
            <div className="list">
              {topCats.map((c) => (
                <div key={c.categoryId} className="total-row">
                  <span>{c.name}</span>
                  <b className="mono">{toCurrency(c.amount)}</b>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>

      <div className="grid g2">
        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('Overdue Invoices', 'الفواتير المتأخرة')}</div>
          </div>
          {overdue.length === 0 ? (
            <div className="empty">{t('No overdue invoices.', 'لا توجد فواتير متأخرة.')}</div>
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t('Invoice', 'الفاتورة')}</th>
                    <th>{t('Client', 'العميل')}</th>
                    <th>{t('Days', 'الأيام')}</th>
                    <th style={{ textAlign: 'end' }}>{t('Balance', 'المتبقي')}</th>
                  </tr>
                </thead>
                <tbody>
                  {overdue.map((inv) => (
                    <tr key={inv.invoiceId}>
                      <td className="mono">{inv.invoiceNumber}</td>
                      <td>{inv.clientName}</td>
                      <td>{inv.daysOverdue}d</td>
                      <td className="mono" style={{ textAlign: 'end' }}>{toCurrency(inv.remainingBalance)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('Recent Payments', 'المدفوعات الأخيرة')}</div>
            <Link className="btn ghost" style={{ padding: '4px 10px', fontSize: 11 }} to="/payments">
              {t('All Payments', 'كل المدفوعات')}
            </Link>
          </div>
          {payments.length === 0 ? (
            <div className="empty">{t('No recent payments.', 'لا توجد مدفوعات حديثة.')}</div>
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t('Invoice', 'الفاتورة')}</th>
                    <th>{t('Method', 'الطريقة')}</th>
                    <th>{t('Date', 'التاريخ')}</th>
                    <th style={{ textAlign: 'end' }}>{t('Amount', 'المبلغ')}</th>
                  </tr>
                </thead>
                <tbody>
                  {payments.map((p) => (
                    <tr key={p.paymentId}>
                      <td className="mono">{p.invoiceNumber}</td>
                      <td>{p.method}</td>
                      <td>{toHumanDate(p.paymentDate)}</td>
                      <td className="mono" style={{ textAlign: 'end' }}>{toCurrency(p.amount)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>
    </>
  );
}

function ManagerDashboardView({ labels }) {
  const t = labels.get;
  const mgr = useAsync(() => api.get('/dashboards/manager'), []);
  const m = mgr.data ?? {};

  if (mgr.loading) return <div className="skeleton" style={{ height: 260 }} />;
  if (mgr.error) return <div className="err-box">{mgr.error}</div>;

  const assignments = m.assignments ?? [];
  const taskCounts = Object.entries(m.teamTasksByStatus ?? {});
  const deadlines = m.upcomingDeadlines ?? [];
  const workload = m.workloadPerEmployee ?? [];

  return (
    <>
      <div className="grid g4 mb">
        {taskCounts.map(([st, cnt]) => (
          <div key={st} className="card">
            <div className="kpi-label">{t(`Tasks: ${st}`, `المهام: ${st}`)}</div>
            <div className="kpi-val">{cnt}</div>
          </div>
        ))}
      </div>

      <div className="grid g2 mb">
        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('Managed Assignments', 'التكليفات المُدارة')}</div>
            <Link className="btn ghost" style={{ padding: '4px 10px', fontSize: 11 }} to="/assignments">
              {t('All Assignments', 'كل التكليفات')}
            </Link>
          </div>
          {assignments.length === 0 ? (
            <div className="empty">{t('No managed assignments.', 'لا توجد تكليفات مُدارة.')}</div>
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t('Title', 'العنوان')}</th>
                    <th>{t('Status', 'الحالة')}</th>
                    <th style={{ textAlign: 'end' }}>{t('Progress', 'التقدم')}</th>
                  </tr>
                </thead>
                <tbody>
                  {assignments.map((a) => (
                    <tr key={a.id}>
                      <td>{a.title}</td>
                      <td><span className="pill blue">{a.status}</span></td>
                      <td className="mono" style={{ textAlign: 'end' }}>
                        {a.progress === null || a.progress === undefined ? '—' : `${Math.round(Number(a.progress))}%`}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('Team Workload', 'عبء عمل الفريق')}</div>
          </div>
          {workload.length === 0 ? (
            <div className="empty">{t('No employee workload recorded.', 'لا توجد بيانات عبء عمل.')}</div>
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t('Employee', 'الموظف')}</th>
                    <th style={{ textAlign: 'end' }}>{t('Open', 'مفتوحة')}</th>
                    <th style={{ textAlign: 'end' }}>{t('Overdue', 'متأخرة')}</th>
                  </tr>
                </thead>
                <tbody>
                  {workload.map((w) => (
                    <tr key={w.employeeId}>
                      <td>{w.name}</td>
                      <td className="mono" style={{ textAlign: 'end' }}>{w.openTasks}</td>
                      <td className="mono" style={{ textAlign: 'end', color: w.overdueTasks > 0 ? 'var(--danger)' : undefined }}>
                        {w.overdueTasks}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>

      <div className="card">
        <div className="card-h">
          <div className="card-t">{t('Upcoming Team Deadlines', 'المواعيد النهائية القادمة للفريق')}</div>
          <Link className="btn ghost" style={{ padding: '4px 10px', fontSize: 11 }} to="/tasks">
            {t('All Tasks', 'كل المهام')}
          </Link>
        </div>
        {deadlines.length === 0 ? (
          <div className="empty">{t('No upcoming deadlines.', 'لا توجد مواعيد نهائية قادمة.')}</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t('Task', 'المهمة')}</th>
                  <th>{t('Assignment', 'التكليف')}</th>
                  <th>{t('Assignee', 'المسؤول')}</th>
                  <th>{t('Priority', 'الأولوية')}</th>
                  <th>{t('Due', 'الاستحقاق')}</th>
                </tr>
              </thead>
              <tbody>
                {deadlines.map((dItem) => (
                  <tr key={dItem.taskId}>
                    <td>{dItem.title}</td>
                    <td>{dItem.assignmentTitle}</td>
                    <td>{dItem.assigneeName ?? '—'}</td>
                    <td><span className="pill gray">{dItem.priority}</span></td>
                    <td>{toHumanDateTime(dItem.dueAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </>
  );
}

function EmployeeDashboardView({ labels }) {
  const t = labels.get;
  const emp = useAsync(() => api.get('/dashboards/employee'), []);
  const e = emp.data ?? {};

  if (emp.loading) return <div className="skeleton" style={{ height: 240 }} />;
  if (emp.error) return <div className="err-box">{emp.error}</div>;

  const taskCounts = Object.entries(e.taskCountsByStatus ?? {});
  const myTasks = e.myTasks ?? [];
  const notifs = e.recentNotifications ?? [];

  return (
    <>
      <div className="grid g4 mb">
        {taskCounts.map(([st, cnt]) => (
          <div key={st} className="card">
            <div className="kpi-label">{st}</div>
            <div className="kpi-val">{cnt}</div>
          </div>
        ))}
      </div>

      <div className="grid g2">
        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('My Open Tasks', 'مهامي المفتوحة')}</div>
            <Link className="btn ghost" style={{ padding: '4px 10px', fontSize: 11 }} to="/tasks">
              {t('Open Tasks', 'المهام')}
            </Link>
          </div>
          {myTasks.length === 0 ? (
            <div className="empty">{t('You have no open tasks.', 'لا توجد لديك مهام مفتوحة.')}</div>
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t('Task', 'المهمة')}</th>
                    <th>{t('Assignment', 'التكليف')}</th>
                    <th>{t('Status', 'الحالة')}</th>
                    <th>{t('Due', 'الاستحقاق')}</th>
                  </tr>
                </thead>
                <tbody>
                  {myTasks.map((task) => (
                    <tr key={task.taskId}>
                      <td>{task.title}</td>
                      <td>{task.assignmentTitle}</td>
                      <td>
                        <span className={`pill ${task.isOverdue ? 'red' : 'blue'}`}>
                          {task.status}
                        </span>
                      </td>
                      <td>{toHumanDate(task.dueAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <div className="card">
          <div className="card-h">
            <div className="card-t">{t('Recent Notifications', 'الإشعارات الأخيرة')}</div>
            <Link className="btn ghost" style={{ padding: '4px 10px', fontSize: 11 }} to="/notifications">
              {t('Inbox', 'الصندوق')}
            </Link>
          </div>
          {notifs.length === 0 ? (
            <div className="empty">{t('No recent notifications.', 'لا توجد إشعارات حديثة.')}</div>
          ) : (
            <div className="list">
              {notifs.map((n) => (
                <div key={n.id} style={{ borderBottom: '1px solid var(--border-subtle)', paddingBottom: 10 }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
                    <b>{n.title}</b>
                    <span className="muted" style={{ fontSize: 10 }}>{toHumanDateTime(n.createdAt)}</span>
                  </div>
                  <div className="muted" style={{ fontSize: 12, marginTop: 2 }}>{n.message}</div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </>
  );
}

const WORKSPACE_LINKS = [
  ['leads', 'Leads', 'العملاء المحتملون'],
  ['opportunities', 'Opportunities', 'فرص البيع'],
  ['clients', 'Clients', 'العملاء'],
  ['crm-activities', 'CRM Activities', 'أنشطة CRM'],
  ['employees', 'Employees', 'الموظفون'],
  ['departments', 'Departments', 'الأقسام'],
  ['tasks', 'Tasks', 'المهام'],
  ['timesheets', 'Timesheets', 'سجلات الساعات'],
  ['documents', 'Documents', 'المستندات'],
  ['notifications', 'Notifications', 'الإشعارات'],
];

function WorkspaceFallbackView({ labels, user }) {
  const t = labels.get;
  const links = WORKSPACE_LINKS.filter(([route]) => canAccessRoute(route, user));

  return (
    <div className="card">
      <div className="card-h">
        <div>
          <div className="card-t">{t('Quick Workspace Modules', 'وحدات العمل المتاحة')}</div>
          <div className="card-s">
            {t(
              'Jump directly to the modules assigned to your role.',
              'انتقل مباشرة إلى الوحدات المخصصة لدورك.',
            )}
          </div>
        </div>
      </div>
      <div className="grid g4">
        {links.map(([route, en, ar]) => (
          <Link
            key={route}
            to={`/${route}`}
            className="drawer"
            style={{ textDecoration: 'none', color: 'inherit', display: 'block' }}
          >
            <div style={{ fontWeight: 600 }}>{t(en, ar)}</div>
            <div className="muted" style={{ fontSize: 11, marginTop: 4 }}>/{route}</div>
          </Link>
        ))}
      </div>
    </div>
  );
}

export default function Dashboard({ labels }) {
  const t = labels.get;
  const lang = labels.lang;
  const user = useCurrentUser();
  const userName = user?.fullName?.trim() || signedInName();
  const available = getAvailableDashboards(user);
  const [searchParams, setSearchParams] = useSearchParams();
  const requestedView = searchParams.get('view');
  const activeView = available.some((v) => v.key === requestedView)
    ? requestedView
    : (available[0]?.key ?? 'workspace');
  const employeeDashboardRequested = requestedView === 'manager' || requestedView === 'employee';
  const employeeId = user?.employeeId ?? user?.EmployeeId;
  const needsEmployeeLink = employeeDashboardRequested &&
    (!employeeId || employeeId === '00000000-0000-0000-0000-000000000000');

  return (
    <>
      {needsEmployeeLink && (
        <div className="card mb" role="status">
          {t(
            'Manager and My Workspace dashboards require your account to be linked to an employee profile. Ask an administrator to link it in Users & Roles.',
            'لوحتا المدير ومساحة عملي تتطلبان ربط حسابك بملف موظف. اطلب من المسؤول ربطه من صفحة المستخدمين والأدوار.',
          )}
        </div>
      )}
      <div className="greet-row">
        <div className="greet-left">
          <h1 className="page-title">
            <span className="greet-emo" aria-hidden="true">👋</span>{' '}
            {lang === 'ar'
              ? `${greeting(lang)}${userName ? `، ${userName}` : ''}`
              : `${greeting(lang)}${userName ? `, ${userName}` : ''}`}
          </h1>
          <div className="page-sub">
            {t("Here's what's happening in your ERP workspace today.", 'إليك ما يحدث في مساحة عملك اليوم.')}
          </div>
        </div>
        <div className="greet-right">
          <div className="greet-date">
            <Calendar size={13} style={{ marginInlineEnd: 6, verticalAlign: -2 }} aria-hidden="true" />
            {todayLabel(lang)}
          </div>
          <div className="greet-clock">{clockLabel()}</div>
        </div>
      </div>

      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 12, flexWrap: 'wrap', marginBottom: 16 }}>
        {available.length > 1 ? (
          <div className="tabs" role="tablist" aria-label={t('Dashboard Views', 'عروض لوحة التحكم')}>
            {available.map((view) => (
              <button
                key={view.key}
                type="button"
                role="tab"
                aria-selected={activeView === view.key}
                className={`tab ${activeView === view.key ? 'on' : ''}`}
                onClick={() => {
                  const next = new URLSearchParams(searchParams);
                  next.set('view', view.key);
                  setSearchParams(next, { replace: true });
                }}
              >
                {t(view.en, view.ar)}
              </button>
            ))}
          </div>
        ) : (
          <span />
        )}

        <div className="quick-actions">
          {canAccessRoute('invoices', user) && (
            <Link className="btn sm" to="/invoices" style={{ textDecoration: 'none' }}>
              <Receipt size={14} aria-hidden="true" />
              {t('Invoices', 'الفواتير')}
            </Link>
          )}
          {canAccessRoute('expenses', user) && (
            <Link className="btn sm" to="/expenses" style={{ textDecoration: 'none' }}>
              <Wallet size={14} aria-hidden="true" />
              {t('Expenses', 'المصروفات')}
            </Link>
          )}
          {canAccessRoute('reports', user) && (
            <Link className="btn sm" to="/reports" style={{ textDecoration: 'none' }}>
              <BarChart3 size={14} aria-hidden="true" />
              {t('Reports', 'التقارير')}
            </Link>
          )}
          {canAccessRoute('ai', user) && (
            <Link className="btn sm primary" to="/ai" style={{ textDecoration: 'none' }}>
              <Sparkles size={14} aria-hidden="true" />
              {t('AI Analysis', 'التحليل الذكي')}
            </Link>
          )}
        </div>
      </div>

      {activeView === 'management' && <ManagementDashboardView labels={labels} user={user} />}
      {activeView === 'finance' && <FinanceDashboardView labels={labels} />}
      {activeView === 'manager' && <ManagerDashboardView labels={labels} />}
      {activeView === 'employee' && <EmployeeDashboardView labels={labels} />}
      {activeView === 'workspace' && <WorkspaceFallbackView labels={labels} user={user} />}
    </>
  );
}
