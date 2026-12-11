import { useCallback, useEffect, useId, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import api from '../api.js';
import { useAsync, useCurrentUser } from '../hooks.js';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { PERMS, hasAllPermissions, hasPermission } from '../lib/auth.js';
import { toCurrency, toDateOnly, toHumanDateTime } from '../lib/http.js';
import { normalizePage } from '../lib/pagination.js';
import { notifyError, notifySuccess } from '../lib/toast.js';

function Field({
  label,
  type = 'text',
  value,
  onChange,
  options = [],
  required,
  disabled,
  placeholder,
  min,
  max,
  step,
  maxLength,
  rows = 3,
}) {
  const id = useId();
  return (
    <div className="field">
      <label htmlFor={id}>
        {label}
        {required && <span style={{ color: 'var(--danger)' }}> *</span>}
      </label>
      {type === 'select' ? (
        <select
          id={id}
          value={value}
          disabled={disabled}
          onChange={(e) => onChange(e.target.value)}
        >
          {options.map((o) => (
            <option key={o.value} value={o.value}>
              {o.label}
            </option>
          ))}
        </select>
      ) : type === 'textarea' ? (
        <textarea
          id={id}
          rows={rows}
          value={value}
          disabled={disabled}
          maxLength={maxLength}
          placeholder={placeholder}
          onChange={(e) => onChange(e.target.value)}
        />
      ) : (
        <input
          id={id}
          type={type}
          value={value}
          required={required}
          disabled={disabled}
          placeholder={placeholder}
          min={min}
          max={max}
          step={step}
          maxLength={maxLength}
          onChange={(e) => onChange(e.target.value)}
        />
      )}
    </div>
  );
}

function formatMoney(v, currency = '') {
  const formatted = toCurrency(v);
  if (formatted === '—') return formatted;
  return currency ? `${formatted} ${currency}` : formatted;
}

const JOB_STATUS = {
  Queued: { cls: 'gray', en: 'Queued', ar: 'في الانتظار' },
  Running: { cls: 'blue', en: 'Running', ar: 'قيد التشغيل' },
  Succeeded: { cls: 'green', en: 'Completed', ar: 'مكتمل' },
  Failed: { cls: 'red', en: 'Failed', ar: 'فشل' },
  Cancelled: { cls: 'gray', en: 'Cancelled', ar: 'ملغى' },
};

const AI_TYPES = [
  {
    key: 'financial',
    jobType: 'AiFinancialAnalysis',
    en: 'Financial Analysis',
    ar: 'التحليل المالي',
    perms: [PERMS.AiFinancialAnalysisRequest, PERMS.ReportsProfitAndLossRead],
  },
  {
    key: 'anomaly',
    jobType: 'AiAnomalyDetection',
    en: 'Expense Anomalies',
    ar: 'شذوذ المصروفات',
    perms: [PERMS.AiAnomalyDetectionRequest, PERMS.ReportsExpensesRead],
  },
  {
    key: 'forecast',
    jobType: 'AiCashFlowForecast',
    en: 'Cash-Flow Forecast',
    ar: 'توقعات التدفق النقدي',
    perms: [PERMS.AiCashFlowForecastRequest, PERMS.ReportsCashFlowRead],
  },
  {
    key: 'summary',
    jobType: 'AiReportSummary',
    en: 'Report Summary',
    ar: 'ملخص التقارير',
    perms: [PERMS.AiReportSummaryRequest],
  },
];

const REPORT_TYPES = [
  { value: 'ProfitAndLoss', en: 'Profit & Loss', ar: 'الأرباح والخسائر', perm: PERMS.ReportsProfitAndLossRead, mode: 'range' },
  { value: 'Revenue', en: 'Revenue', ar: 'الإيرادات', perm: PERMS.ReportsRevenueRead, mode: 'range-group' },
  { value: 'Expenses', en: 'Expenses', ar: 'المصروفات', perm: PERMS.ReportsExpensesRead, mode: 'range-group' },
  { value: 'CashFlow', en: 'Cash Flow', ar: 'التدفق النقدي', perm: PERMS.ReportsCashFlowRead, mode: 'range-group' },
  { value: 'AccountsReceivable', en: 'Accounts Receivable Aging', ar: 'أعمار الذمم المدينة', perm: PERMS.ReportsAccountsReceivableRead, mode: 'asOf' },
  { value: 'TrialBalance', en: 'Trial Balance', ar: 'ميزان المراجعة', perm: PERMS.ReportsTrialBalanceRead, mode: 'asOf' },
];

function firstOfMonthIso() {
  const d = new Date();
  return toDateOnly(new Date(d.getFullYear(), d.getMonth(), 1));
}

function todayIso() {
  return toDateOnly(new Date());
}

export default function AiAnalysis({ labels }) {
  const t = labels.get;
  const user = useCurrentUser();
  const [searchParams, setSearchParams] = useSearchParams();

  const tab = AI_TYPES.some((item) => item.key === searchParams.get('tab'))
    ? searchParams.get('tab')
    : 'financial';
  const statusFilter = searchParams.get('status') ?? 'All';
  const page = Math.max(1, Number(searchParams.get('page') ?? 1) || 1);
  const selectedJobId = searchParams.get('jobId') ?? '';

  const updateParams = useCallback(
    (next) => {
      const merged = new URLSearchParams(searchParams);
      for (const [k, v] of Object.entries(next)) {
        if (!v || (k === 'page' && Number(v) <= 1) || (k === 'status' && v === 'All')) {
          merged.delete(k);
        } else {
          merged.set(k, String(v));
        }
      }
      setSearchParams(merged, { replace: true });
    },
    [searchParams, setSearchParams],
  );

  // Submission states
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState(null);
  const [providerUnavailable, setProviderUnavailable] = useState(false);

  // Form states for each workflow
  const [analysisType, setAnalysisType] = useState('Profitability and Margin Review');
  const [analysisQuestion, setAnalysisQuestion] = useState('');
  const [analysisFrom, setAnalysisFrom] = useState(firstOfMonthIso);
  const [analysisTo, setAnalysisTo] = useState(todayIso);

  const [anomalyFrom, setAnomalyFrom] = useState(firstOfMonthIso);
  const [anomalyTo, setAnomalyTo] = useState(todayIso);
  const [anomalyCategoryId, setAnomalyCategoryId] = useState('');
  const [anomalyContractId, setAnomalyContractId] = useState('');

  const [horizonDays, setHorizonDays] = useState(30);

  const permittedReportTypes = useMemo(
    () => REPORT_TYPES.filter((r) => hasPermission(r.perm, user)),
    [user],
  );
  const [summaryMode, setSummaryMode] = useState('params'); // params | job
  const [summaryReportType, setSummaryReportType] = useState('ProfitAndLoss');
  const [summaryFrom, setSummaryFrom] = useState(firstOfMonthIso);
  const [summaryTo, setSummaryTo] = useState(todayIso);
  const [summaryGroupBy, setSummaryGroupBy] = useState('Month');
  const [summaryAsOf, setSummaryAsOf] = useState(todayIso);
  const [summaryReportJobId, setSummaryReportJobId] = useState('');

  // Optional reference dropdowns (loaded only when user has permission)
  const canReadCategories = hasPermission(PERMS.ExpenseCategoriesRead, user);
  const canReadContracts = hasPermission(PERMS.ContractsRead, user);
  const canReadJobs = hasPermission(PERMS.JobsRead, user);
  const canReadAi = hasPermission(PERMS.AiRead, user);
  const canCancelJobs = hasPermission(PERMS.JobsCancel, user);

  const categories = useAsync(
    () => (canReadCategories ? api.get('/expense-categories', { params: { PageSize: 100 } }) : Promise.resolve(null)),
    [canReadCategories],
  );
  const contracts = useAsync(
    () => (canReadContracts ? api.get('/contracts', { params: { PageSize: 100 } }) : Promise.resolve(null)),
    [canReadContracts],
  );
  const reportJobs = useAsync(
    () =>
      canReadJobs
        ? api.get('/jobs', { params: { Type: 'ReportGeneration', Status: 'Succeeded', PageSize: 20 } })
        : Promise.resolve(null),
    [canReadJobs],
  );

  // Jobs list
  const jobs = useAsync(
    () => {
      if (!canReadAi) return Promise.resolve({ items: [], totalCount: 0, pageNumber: 1, pageSize: 8, totalPages: 1 });
      const params = { PageNumber: page, PageSize: 8, SortBy: 'createdAt', Descending: true };
      if (statusFilter !== 'All') params.Status = statusFilter;
      return api.get('/ai/jobs', { params });
    },
    [canReadAi, page, statusFilter],
  );
  const jobsMeta = normalizePage(jobs.data);

  // Selected job status & result
  const [selectedJob, setSelectedJob] = useState(null);
  const [jobResult, setJobResult] = useState(null);
  const [resultError, setResultError] = useState(null);
  const [resultLoading, setResultLoading] = useState(false);
  const [showAllForecastRows, setShowAllForecastRows] = useState(false);

  const effectiveSummaryReportType =
    permittedReportTypes.some((r) => r.value === summaryReportType)
      ? summaryReportType
      : (permittedReportTypes[0]?.value ?? 'ProfitAndLoss');

  const loadJobDetails = useCallback(
    async (jobId) => {
      if (!jobId || !canReadAi) return;
      try {
        const statusData = await api.get(`/ai/jobs/${jobId}`);
        setSelectedJob(statusData);
        setResultError(null);
        if (statusData.status === 'Succeeded') {
          setResultLoading(true);
          try {
            const res = await api.get(`/ai/jobs/${jobId}/result`);
            setJobResult(res);
          } catch (err) {
            if (err.code === 'AI_PROVIDER_UNAVAILABLE' || err.status === 503) {
              setProviderUnavailable(true);
            }
            setResultError(err.message);
          } finally {
            setResultLoading(false);
          }
        } else {
          setJobResult(null);
        }
      } catch (err) {
        setResultError(err.message);
      }
    },
    [canReadAi],
  );

  useEffect(() => {
    let active = true;
    Promise.resolve().then(() => {
      if (!active) return;
      if (selectedJobId) {
        loadJobDetails(selectedJobId);
      } else {
        setSelectedJob(null);
        setJobResult(null);
        setResultError(null);
      }
    });
    return () => {
      active = false;
    };
  }, [selectedJobId, loadJobDetails]);

  const reloadJobs = jobs.reload;

  // Poll when selected job or any listed job is active (Queued/Running)
  useEffect(() => {
    if (!canReadAi) return undefined;
    const hasActiveInList = jobsMeta.items.some((j) => j.status === 'Queued' || j.status === 'Running');
    const selectedActive = selectedJob && (selectedJob.status === 'Queued' || selectedJob.status === 'Running');
    if (!hasActiveInList && !selectedActive) return undefined;

    const timer = setInterval(() => {
      reloadJobs();
      if (selectedJobId && selectedActive) {
        loadJobDetails(selectedJobId);
      }
    }, 3000);
    return () => clearInterval(timer);
  }, [canReadAi, jobsMeta.items, selectedJob, selectedJobId, reloadJobs, loadJobDetails]);

  const activeTabMeta = AI_TYPES.find((x) => x.key === tab) ?? AI_TYPES[0];
  const hasTabPermission =
    tab === 'summary'
      ? hasPermission(PERMS.AiReportSummaryRequest, user) && (permittedReportTypes.length > 0 || summaryMode === 'job')
      : hasAllPermissions(activeTabMeta.perms, user);

  async function submitJob(e) {
    e.preventDefault();
    if (submitting) return;
    setSubmitError(null);
    setProviderUnavailable(false);

    try {
      let endpoint = '';
      let body = null;

      if (tab === 'financial') {
        if (!analysisType || analysisType.trim().length < 2) {
          throw new Error(t('Analysis type must be at least 2 characters.', 'نوع التحليل يجب أن يكون حرفين على الأقل.'));
        }
        if (analysisFrom > analysisTo) {
          throw new Error(t('Start date must be before or equal to end date.', 'تاريخ البداية يجب أن يكون قبل أو يساوي تاريخ النهاية.'));
        }
        endpoint = '/ai/financial-analysis';
        body = {
          analysisType: analysisType.trim(),
          question: analysisQuestion.trim() ? analysisQuestion.trim() : null,
          period: { from: analysisFrom, to: analysisTo },
        };
      } else if (tab === 'anomaly') {
        if (anomalyFrom > anomalyTo) {
          throw new Error(t('Start date must be before or equal to end date.', 'تاريخ البداية يجب أن يكون قبل أو يساوي تاريخ النهاية.'));
        }
        endpoint = '/ai/anomaly-detection';
        body = {
          from: anomalyFrom,
          to: anomalyTo,
          categoryId: anomalyCategoryId || null,
          contractId: anomalyContractId || null,
        };
      } else if (tab === 'forecast') {
        const days = Number(horizonDays);
        if (!Number.isInteger(days) || days < 1 || days > 365) {
          throw new Error(t('Forecast horizon must be between 1 and 365 days.', 'أفق التوقع يجب أن يكون بين 1 و 365 يوماً.'));
        }
        endpoint = '/ai/cash-flow-forecast';
        body = { horizonDays: days };
      } else if (tab === 'summary') {
        endpoint = '/ai/report-summary';
        if (summaryMode === 'job') {
          if (!summaryReportJobId.trim()) {
            throw new Error(t('Select or enter a completed report job ID.', 'اختر أو أدخل معرف مهمة تقرير مكتملة.'));
          }
          body = { reportJobId: summaryReportJobId.trim() };
        } else {
          const rMeta = REPORT_TYPES.find((r) => r.value === effectiveSummaryReportType);
          const parameters = {};
          if (rMeta?.mode === 'asOf') {
            parameters.AsOfDate = summaryAsOf;
          } else {
            if (summaryFrom > summaryTo) {
              throw new Error(t('Start date must be before or equal to end date.', 'تاريخ البداية يجب أن يكون قبل أو يساوي تاريخ النهاية.'));
            }
            parameters.From = summaryFrom;
            parameters.To = summaryTo;
            if (rMeta?.mode === 'range-group') parameters.GroupBy = summaryGroupBy;
          }
          body = { reportType: effectiveSummaryReportType, parameters };
        }
      }

      setSubmitting(true);
      const accepted = await api.post(endpoint, body);
      notifySuccess(t('AI analysis job queued.', 'تمت جدولة مهمة التحليل بالذكاء الاصطناعي.'));
      jobs.reload();
      if (accepted?.jobId) {
        updateParams({ jobId: accepted.jobId });
      }
    } catch (err) {
      if (err.code === 'AI_PROVIDER_UNAVAILABLE' || err.status === 503) {
        setProviderUnavailable(true);
      }
      setSubmitError(err.message);
      notifyError(err.message);
    } finally {
      setSubmitting(false);
    }
  }

  async function cancelJob(id) {
    try {
      await api.post(`/jobs/${id}/cancel`);
      notifySuccess(t('Job cancelled.', 'تم إلغاء المهمة.'));
      jobs.reload();
      if (selectedJobId === id) loadJobDetails(id);
    } catch (err) {
      notifyError(err.message);
    }
  }

  const parsedResult = jobResult?.result ?? null;
  const activeReportMeta = REPORT_TYPES.find((r) => r.value === effectiveSummaryReportType) ?? REPORT_TYPES[0];
  const categoryOptions = categories.data?.items ?? [];
  const contractOptions = contracts.data?.items ?? [];
  const completedReportJobs = reportJobs.data?.items ?? [];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('AI Financial Workspace', 'مساحة التحليل المالي بالذكاء الاصطناعي')}</h1>
          <div className="page-sub">
            {t(
              'Queue financial analysis, expense anomaly screening, cash-flow forecasts, and report summaries processed securely on the server.',
              'جدولة التحليل المالي وفحص شذوذ المصروفات وتوقعات التدفق النقدي وملخصات التقارير عبر الخادم بأمان.',
            )}
          </div>
        </div>
        {canReadAi && (
          <div className="head-actions">
            <button className="btn ghost" type="button" onClick={() => jobs.reload()}>
              {t('Refresh Jobs', 'تحديث المهام')}
            </button>
          </div>
        )}
      </div>

      {providerUnavailable && (
        <div className="err-box mb" role="alert">
          <b>{t('AI provider temporarily unavailable', 'مزود الذكاء الاصطناعي غير متاح حالياً')}</b>
          <div style={{ marginTop: 4 }}>
            {t(
              'The backend returned AI_PROVIDER_UNAVAILABLE. Gemini must be configured and reachable on the server; client-side keys are never used.',
              'أرجع الخادم AI_PROVIDER_UNAVAILABLE. يجب إعداد مزود Gemini على الخادم؛ لا يستخدم المتصفح أي مفاتيح.',
            )}
          </div>
        </div>
      )}

      <div className="card mb">
        <div className="tabs" role="tablist" aria-label={t('AI Analysis Workflows', 'مسارات التحليل')}>
          {AI_TYPES.map((item) => (
            <button
              key={item.key}
              type="button"
              role="tab"
              aria-selected={tab === item.key}
              className={`tab ${tab === item.key ? 'on' : ''}`}
              onClick={() => {
                setSubmitError(null);
                updateParams({ tab: item.key });
              }}
            >
              {t(item.en, item.ar)}
            </button>
          ))}
        </div>

        {!hasTabPermission ? (
          <div className="empty" style={{ textAlign: 'start', padding: 18 }}>
            {t(
              'Your current role does not have permission to request this AI workflow (requires both AI request permission and the underlying report read permission).',
              'دورك الحالي لا يملك صلاحية طلب هذا المسار (يتطلب صلاحية طلب الذكاء الاصطناعي وصلاحية قراءة التقرير المرتبط).',
            )}
          </div>
        ) : (
          <form onSubmit={submitJob}>
            {tab === 'financial' && (
              <div className="grid g3">
                <Field
                  label={t('Analysis Focus', 'تركيز التحليل')}
                  required
                  value={analysisType}
                  onChange={setAnalysisType}
                  placeholder={t('e.g., Margin & Expense Review', 'مثال: مراجعة الهامش والمصروفات')}
                  maxLength={100}
                />
                <Field
                  label={t('Period From', 'من تاريخ')}
                  type="date"
                  required
                  value={analysisFrom}
                  onChange={setAnalysisFrom}
                />
                <Field
                  label={t('Period To', 'إلى تاريخ')}
                  type="date"
                  required
                  value={analysisTo}
                  onChange={setAnalysisTo}
                />
                <div style={{ gridColumn: '1 / -1' }}>
                  <Field
                    label={t('Specific Question (Optional)', 'سؤال محدد (اختياري)')}
                    type="textarea"
                    rows={2}
                    maxLength={2000}
                    value={analysisQuestion}
                    onChange={setAnalysisQuestion}
                    placeholder={t(
                      'Ask about profitability trends, cost drivers, or net margin changes in the selected period.',
                      'اسأل عن اتجاهات الربحية أو محركات التكلفة أو تغيرات صافي الهامش خلال الفترة المحددة.',
                    )}
                  />
                </div>
              </div>
            )}

            {tab === 'anomaly' && (
              <div className="grid g4">
                <Field label={t('From', 'من')} type="date" required value={anomalyFrom} onChange={setAnomalyFrom} />
                <Field label={t('To', 'إلى')} type="date" required value={anomalyTo} onChange={setAnomalyTo} />
                <Field
                  label={t('Category Filter (Optional)', 'فلتر التصنيف (اختياري)')}
                  type="select"
                  value={anomalyCategoryId}
                  onChange={setAnomalyCategoryId}
                  options={[
                    { value: '', label: canReadCategories ? t('All categories', 'جميع التصنيفات') : t('Unavailable (no permission)', 'غير متاح') },
                    ...categoryOptions.map((c) => ({ value: c.id, label: c.name })),
                  ]}
                  disabled={!canReadCategories}
                />
                <Field
                  label={t('Contract Filter (Optional)', 'فلتر العقد (اختياري)')}
                  type="select"
                  value={anomalyContractId}
                  onChange={setAnomalyContractId}
                  options={[
                    { value: '', label: canReadContracts ? t('All contracts', 'جميع العقود') : t('Unavailable (no permission)', 'غير متاح') },
                    ...contractOptions.map((c) => ({ value: c.id, label: c.title || c.contractNumber || c.id })),
                  ]}
                  disabled={!canReadContracts}
                />
              </div>
            )}

            {tab === 'forecast' && (
              <div className="grid g3">
                <Field
                  label={t('Forecast Horizon (Days, 1–365)', 'أفق التوقع (بالأيام، 1–365)')}
                  type="number"
                  min={1}
                  max={365}
                  step={1}
                  required
                  value={horizonDays}
                  onChange={(v) => setHorizonDays(v)}
                />
                <div style={{ gridColumn: 'span 2', display: 'flex', alignItems: 'flex-end' }}>
                  <div className="muted" style={{ fontSize: 12, paddingBottom: 8 }}>
                    {t(
                      'Uses the trailing 365 days of ERP cash flow as a simple historical daily average estimate (not a guarantee).',
                      'يستخدم آخر 365 يوماً من التدفقات النقدية لحساب متوسط تقديري يومي بسيط (وليس ضماناً).',
                    )}
                  </div>
                </div>
              </div>
            )}

            {tab === 'summary' && (
              <>
                <div className="chips" style={{ marginBottom: 14 }}>
                  <button
                    type="button"
                    className={`chip ${summaryMode === 'params' ? 'on' : ''}`}
                    onClick={() => setSummaryMode('params')}
                  >
                    {t('Generate & Summarize Report', 'إنشاء وتلخيص تقرير')}
                  </button>
                  <button
                    type="button"
                    className={`chip ${summaryMode === 'job' ? 'on' : ''}`}
                    onClick={() => setSummaryMode('job')}
                  >
                    {t('Summarize Existing Report Job', 'تلخيص مهمة تقرير مكتملة')}
                  </button>
                </div>

                {summaryMode === 'params' ? (
                  <div className="grid g4">
                    <Field
                      label={t('Report Type', 'نوع التقرير')}
                      type="select"
                      value={effectiveSummaryReportType}
                      onChange={setSummaryReportType}
                      options={permittedReportTypes.map((r) => ({ value: r.value, label: t(r.en, r.ar) }))}
                    />
                    {activeReportMeta.mode === 'asOf' ? (
                      <Field
                        label={t('As of Date', 'حتى تاريخ')}
                        type="date"
                        required
                        value={summaryAsOf}
                        onChange={setSummaryAsOf}
                      />
                    ) : (
                      <>
                        <Field label={t('From', 'من')} type="date" required value={summaryFrom} onChange={setSummaryFrom} />
                        <Field label={t('To', 'إلى')} type="date" required value={summaryTo} onChange={setSummaryTo} />
                        {activeReportMeta.mode === 'range-group' && (
                          <Field
                            label={t('Group By', 'تجميع حسب')}
                            type="select"
                            value={summaryGroupBy}
                            onChange={setSummaryGroupBy}
                            options={[
                              { value: 'Day', label: t('Day', 'يوم') },
                              { value: 'Week', label: t('Week', 'أسبوع') },
                              { value: 'Month', label: t('Month', 'شهر') },
                            ]}
                          />
                        )}
                      </>
                    )}
                  </div>
                ) : (
                  <div className="grid g2">
                    {completedReportJobs.length > 0 ? (
                      <Field
                        label={t('Completed Report Job', 'مهمة التقرير المكتملة')}
                        type="select"
                        required
                        value={summaryReportJobId}
                        onChange={setSummaryReportJobId}
                        options={[
                          { value: '', label: t('Select a completed report job…', 'اختر مهمة تقرير مكتملة…') },
                          ...completedReportJobs.map((j) => ({
                            value: j.id,
                            label: `${j.id.slice(0, 8)} · ${toHumanDateTime(j.completedAt || j.createdAt)}`,
                          })),
                        ]}
                      />
                    ) : (
                      <Field
                        label={t('Completed Report Job ID', 'معرف مهمة التقرير المكتملة')}
                        required
                        value={summaryReportJobId}
                        onChange={setSummaryReportJobId}
                        placeholder="00000000-0000-0000-0000-000000000000"
                      />
                    )}
                  </div>
                )}
              </>
            )}

            {submitError && <div className="err-box mt">{submitError}</div>}

            <div className="mt" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 12, flexWrap: 'wrap' }}>
              <span className="muted" style={{ fontSize: 11 }}>
                {t(
                  'Results separate ERP calculatedFacts from Gemini commentary. Direct identifying client/employee details are redacted by the backend.',
                  'تفصل النتائج الحقائق المحسوبة عن تعليقات Gemini، ويقوم الخادم بحجب البيانات الشخصية المباشرة.',
                )}
              </span>
              <button className="btn primary" type="submit" disabled={submitting}>
                {submitting ? t('Submitting…', 'جارٍ الإرسال…') : t('Run AI Analysis', 'تشغيل التحليل')}
              </button>
            </div>
          </form>
        )}
      </div>

      <div className="grid g43">
        <div className="card">
          <div className="card-h">
            <div>
              <div className="card-t">{t('AI Job Queue', 'قائمة مهام الذكاء الاصطناعي')}</div>
              <div className="card-s">{t('Select a completed job to review facts & commentary.', 'اختر مهمة مكتملة لمراجعة الحقائق والتعليقات.')}</div>
            </div>
          </div>

          <div className="chips">
            {['All', 'Queued', 'Running', 'Succeeded', 'Failed', 'Cancelled'].map((s) => (
              <button
                key={s}
                type="button"
                className={`chip ${statusFilter === s ? 'on' : ''}`}
                onClick={() => updateParams({ status: s, page: 1 })}
              >
                {s === 'All' ? t('All', 'الكل') : t(JOB_STATUS[s].en, JOB_STATUS[s].ar)}
              </button>
            ))}
          </div>

          {!canReadAi ? (
            <div className="empty">{t('Permission Ai.Read is required to inspect AI jobs.', 'مطلوب صلاحية Ai.Read لعرض مهام الذكاء الاصطناعي.')}</div>
          ) : (
            <>
              <DataTable
                loading={jobs.loading}
                error={jobs.error}
                rows={jobsMeta.items}
                emptyText={t('No AI jobs submitted yet.', 'لا توجد مهام ذكاء اصطناعي بعد.')}
                columns={[
                  { key: 'type', header: t('Workflow', 'المسار') },
                  {
                    key: 'status',
                    header: t('Status', 'الحالة'),
                    render: (r) => (
                      <span className={`pill ${JOB_STATUS[r.status]?.cls ?? 'gray'}`}>
                        {t(JOB_STATUS[r.status]?.en ?? r.status, JOB_STATUS[r.status]?.ar ?? r.status)}
                      </span>
                    ),
                  },
                  { key: 'createdAt', header: t('Created', 'تاريخ الإنشاء'), render: (r) => toHumanDateTime(r.createdAt) },
                  {
                    key: 'actions',
                    header: t('Actions', 'إجراءات'),
                    align: 'end',
                    render: (r) => (
                      <span style={{ display: 'inline-flex', gap: 6 }}>
                        <button
                          type="button"
                          className="btn ghost"
                          style={{ padding: '4px 9px', fontSize: 11 }}
                          onClick={() => updateParams({ jobId: r.id })}
                        >
                          {t('Inspect', 'معاينة')}
                        </button>
                        {canCancelJobs && (r.status === 'Queued' || r.status === 'Running') && (
                          <button
                            type="button"
                            className="btn ghost"
                            style={{ padding: '4px 9px', fontSize: 11 }}
                            onClick={() => cancelJob(r.id)}
                          >
                            {t('Cancel', 'إلغاء')}
                          </button>
                        )}
                      </span>
                    ),
                  },
                ]}
              />
              <Pagination meta={jobsMeta} page={page} onPage={(p) => updateParams({ page: p })} labels={labels} />
            </>
          )}
        </div>

        <div className="card">
          <div className="card-h">
            <div>
              <div className="card-t">{t('Analysis Output', 'نتائج التحليل')}</div>
              <div className="card-s">
                {selectedJob
                  ? `${selectedJob.type} · ${toHumanDateTime(selectedJob.createdAt)}`
                  : t('Choose a job from the queue.', 'اختر مهمة من القائمة.')}
              </div>
            </div>
            {selectedJob && (
              <span className={`pill ${JOB_STATUS[selectedJob.status]?.cls ?? 'gray'}`}>
                {t(JOB_STATUS[selectedJob.status]?.en ?? selectedJob.status, JOB_STATUS[selectedJob.status]?.ar ?? selectedJob.status)}
              </span>
            )}
          </div>

          {!selectedJob && !resultError && (
            <div className="empty">
              {t('Submit an AI request or click a row in the queue to inspect structured ERP facts and Gemini commentary.', 'أرسل طلباً أو اختر صفاً من القائمة لعرض الحقائق المحسوبة وتعليقات Gemini.')}
            </div>
          )}

          {selectedJob && (selectedJob.status === 'Queued' || selectedJob.status === 'Running') && (
            <div className="empty" style={{ padding: '24px 12px' }}>
              <div style={{ marginBottom: 8 }}>
                {t('Processing on backend worker… Status updates automatically every 3 seconds.', 'جارٍ المعالجة في الخلفية… يتم التحديث تلقائياً كل 3 ثوانٍ.')}
              </div>
              <button type="button" className="btn ghost" onClick={() => loadJobDetails(selectedJob.id)}>
                {t('Check Status Now', 'فحص الحالة الآن')}
              </button>
            </div>
          )}

          {selectedJob?.status === 'Failed' && (
            <div className="err-box">
              <b>{t('Job Failed', 'فشلت المهمة')}</b>
              <div style={{ marginTop: 4 }}>{selectedJob.errorSummary || selectedJob.errorMessage || t('Execution failed on backend.', 'فشل التنفيذ في الخادم.')}</div>
            </div>
          )}

          {resultLoading && <div className="skeleton" style={{ height: 220 }} />}
          {resultError && <div className="err-box">{resultError}</div>}

          {parsedResult && (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
              <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
                <span className={`pill ${parsedResult.validation?.status === 'Passed' ? 'green' : 'amber'}`}>
                  {t('Validation', 'التحقق')}: {parsedResult.validation?.status ?? 'Unknown'}
                </span>
                {parsedResult.isEstimate && (
                  <span className="pill amber">{t('Estimate Only', 'تقدير فقط')}</span>
                )}
                <span className="muted" style={{ fontSize: 11 }}>
                  {t('Generated', 'أُنشئ')}: {toHumanDateTime(jobResult.completedAt || parsedResult.generatedAt)}
                </span>
              </div>

              {Array.isArray(parsedResult.validation?.flaggedItems) && parsedResult.validation.flaggedItems.length > 0 && (
                <div className="err-box ai-flag-box">
                  <b>{t('Validation Notice', 'ملاحظة التحقق')}</b>
                  <ul style={{ margin: '6px 0 0', paddingInlineStart: 18 }}>
                    {parsedResult.validation.flaggedItems.map((msg, i) => (
                      <li key={i}>{msg}</li>
                    ))}
                  </ul>
                </div>
              )}

              {/* Authoritative Calculated Facts */}
              <div className="ai-facts-box">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
                  <strong style={{ fontSize: 13 }}>{t('Calculated ERP Facts (Authoritative)', 'حقائق النظام المحسوبة (موثوقة)')}</strong>
                  <span className="pill green">{t('ERP Source', 'مصدر النظام')}</span>
                </div>

                {parsedResult.type === 'AiFinancialAnalysis' && Array.isArray(parsedResult.calculatedFacts) && (
                  <>
                    <div className="grid g3">
                      {parsedResult.calculatedFacts.map((fact, idx) => (
                        <div key={idx} className="card" style={{ padding: 12 }}>
                          <div className="muted" style={{ fontSize: 11 }}>{fact.label}</div>
                          <div className="kpi-val ai-analysis-number" style={{ marginTop: 4 }}>{formatMoney(fact.value)}</div>
                          <div className="muted" style={{ fontSize: 10, marginTop: 4 }}>
                            {fact.period?.from} → {fact.period?.to}
                          </div>
                        </div>
                      ))}
                    </div>
                    <div className="grid g2" style={{ marginTop: 12 }}>
                      {[
                        ['Net margin', parsedResult.metrics?.netMarginPercent],
                        ['Expenses / revenue', parsedResult.metrics?.expenseToRevenuePercent],
                      ].map(([label, value]) => (
                        <div className="card" key={label} style={{ padding: 12 }}>
                          <div className="muted" style={{ fontSize: 11 }}>{t(label, label === 'Net margin' ? 'هامش صافي الربح' : 'المصروفات إلى الإيرادات')}</div>
                          <div className="kpi-val ai-analysis-number" style={{ marginTop: 4 }}>
                            {value == null ? '—' : `${Number(value).toFixed(2)}%`}
                          </div>
                          {value == null && (
                            <div className="muted" style={{ fontSize: 10, marginTop: 4 }}>
                              {t('Unavailable when revenue is zero.', 'غير متاح عندما تكون الإيرادات صفرًا.')}
                            </div>
                          )}
                        </div>
                      ))}
                    </div>
                    {parsedResult.accountBreakdown && (
                      <div className="grid g2" style={{ marginTop: 12 }}>
                        {[
                          ['Revenue accounts', 'الإيرادات حسب الحساب', parsedResult.accountBreakdown.revenue],
                          ['Expense accounts', 'المصروفات حسب الحساب', parsedResult.accountBreakdown.expenses],
                        ].map(([title, titleAr, rows]) => (
                          <div className="card" key={title} style={{ padding: 12 }}>
                            <strong style={{ fontSize: 12 }}>{t(title, titleAr)}</strong>
                            {Array.isArray(rows) && rows.length > 0 ? (
                              <div className="table-wrap" style={{ marginTop: 8 }}>
                                <table>
                                  <thead>
                                    <tr>
                                      <th>{t('Account', 'الحساب')}</th>
                                      <th style={{ textAlign: 'end' }}>{t('Amount', 'القيمة')}</th>
                                    </tr>
                                  </thead>
                                  <tbody>
                                    {rows.map((row, idx) => (
                                      <tr key={`${row.account}-${idx}`}>
                                        <td>{row.account}</td>
                                        <td className="mono" style={{ textAlign: 'end' }}>{formatMoney(row.amount)}</td>
                                      </tr>
                                    ))}
                                  </tbody>
                                </table>
                              </div>
                            ) : (
                              <div className="muted" style={{ fontSize: 11, marginTop: 8 }}>
                                {t('No posted account lines in this period.', 'لا توجد قيود مرحّلة لهذا الحساب في الفترة.')}
                              </div>
                            )}
                          </div>
                        ))}
                      </div>
                    )}
                  </>
                )}

                {parsedResult.type === 'AiAnomalyDetection' && (
                  <>
                    {Array.isArray(parsedResult.calculatedFacts) && parsedResult.calculatedFacts.length > 0 && (
                      <div className="table-wrap">
                        <table>
                          <thead>
                            <tr>
                              <th>{t('Currency', 'العملة')}</th>
                              <th>{t('Approved/Paid Count', 'عدد المصروفات')}</th>
                              <th style={{ textAlign: 'end' }}>{t('Total Amount', 'الإجمالي')}</th>
                            </tr>
                          </thead>
                          <tbody>
                            {parsedResult.calculatedFacts.map((row, idx) => (
                              <tr key={idx}>
                                <td>{row.currency}</td>
                                <td>{row.expenseCount}</td>
                                <td className="mono" style={{ textAlign: 'end' }}>{formatMoney(row.totalAmount, row.currency)}</td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                    <div style={{ marginTop: 12 }}>
                      <div style={{ fontSize: 12, fontWeight: 600, marginBottom: 6 }}>
                        {t('Advisory Expense Review Candidates', 'مصروفات مرشحة للمراجعة الاستشارية')} ({parsedResult.flags?.length ?? 0})
                      </div>
                      {!parsedResult.flags?.length ? (
                        <div className="muted" style={{ fontSize: 12 }}>
                          {t('No unusual expense amounts were flagged in this period.', 'لم يتم رصد مصروفات غير اعتيادية في هذه الفترة.')}
                        </div>
                      ) : (
                        <div className="table-wrap">
                          <table>
                            <thead>
                              <tr>
                                <th>{t('Expense ID', 'معرف المصروف')}</th>
                                <th>{t('Confidence', 'الثقة')}</th>
                                <th>{t('Reason', 'السبب')}</th>
                              </tr>
                            </thead>
                            <tbody>
                              {parsedResult.flags.map((f, idx) => (
                                <tr key={idx}>
                                  <td><code>{String(f.expenseId).slice(0, 8)}</code></td>
                                  <td>{Math.round((Number(f.confidence) || 0) * 100)}%</td>
                                  <td>{f.reason}</td>
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        </div>
                      )}
                      <div className="muted" style={{ fontSize: 11, marginTop: 8 }}>
                        {t(
                          'Flags are advisory only; the backend does not currently support persistent false-positive dismissal.',
                          'هذه التنبيهات استشارية فقط ولا يدعم الخادم حالياً حفظ تجاهل التنبيهات الخاطئة.',
                        )}
                      </div>
                    </div>
                  </>
                )}

                {parsedResult.type === 'AiCashFlowForecast' && parsedResult.calculatedFacts && (
                  <>
                    <div className="grid g3 mb">
                      <div className="card" style={{ padding: 12 }}>
                        <div className="muted" style={{ fontSize: 11 }}>{t('Historical Inflow (365d)', 'التدفق الداخل')}</div>
                        <div className="kpi-val" style={{ fontSize: 18 }}>{formatMoney(parsedResult.calculatedFacts.historicalInflow)}</div>
                      </div>
                      <div className="card" style={{ padding: 12 }}>
                        <div className="muted" style={{ fontSize: 11 }}>{t('Historical Outflow (365d)', 'التدفق الخارج')}</div>
                        <div className="kpi-val" style={{ fontSize: 18 }}>{formatMoney(parsedResult.calculatedFacts.historicalOutflow)}</div>
                      </div>
                      <div className="card" style={{ padding: 12 }}>
                        <div className="muted" style={{ fontSize: 11 }}>{t('Historical Net (365d)', 'صافي التدفق')}</div>
                        <div className="kpi-val" style={{ fontSize: 18 }}>{formatMoney(parsedResult.calculatedFacts.historicalNet)}</div>
                      </div>
                    </div>
                    {Array.isArray(parsedResult.assumptions) && (
                      <ul className="muted" style={{ fontSize: 11, margin: '0 0 10px', paddingInlineStart: 18 }}>
                        {parsedResult.assumptions.map((a, i) => <li key={i}>{a}</li>)}
                      </ul>
                    )}
                    {Array.isArray(parsedResult.series) && parsedResult.series.length > 0 && (
                      <>
                        <div className="table-wrap">
                          <table>
                            <thead>
                              <tr>
                                <th>{t('Date', 'التاريخ')}</th>
                                <th style={{ textAlign: 'end' }}>{t('Daily Net', 'الصافي اليومي')}</th>
                                <th style={{ textAlign: 'end' }}>{t('Cumulative Net', 'الصافي التراكمي')}</th>
                              </tr>
                            </thead>
                            <tbody>
                              {(showAllForecastRows ? parsedResult.series : parsedResult.series.slice(0, 10)).map((pt, idx) => (
                                <tr key={idx}>
                                  <td>{pt.date}</td>
                                  <td className="mono" style={{ textAlign: 'end' }}>{formatMoney(pt.net)}</td>
                                  <td className="mono" style={{ textAlign: 'end' }}>{formatMoney(pt.cumulativeNet)}</td>
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        </div>
                        {parsedResult.series.length > 10 && (
                          <button
                            type="button"
                            className="btn ghost mt"
                            style={{ fontSize: 11 }}
                            onClick={() => setShowAllForecastRows((s) => !s)}
                          >
                            {showAllForecastRows
                              ? t('Show first 10 days', 'عرض أول 10 أيام')
                              : t(`Show all ${parsedResult.series.length} days`, `عرض كل الأيام (${parsedResult.series.length})`)}
                          </button>
                        )}
                      </>
                    )}
                  </>
                )}

                {parsedResult.type === 'AiReportSummary' && parsedResult.calculatedFacts && (
                  <pre className="ai-json mono">
                    {JSON.stringify(parsedResult.calculatedFacts, null, 2)}
                  </pre>
                )}
              </div>

              {/* Advisory AI Commentary */}
              <div className="ai-commentary-box">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
                  <strong style={{ fontSize: 13 }}>{t('Gemini AI Commentary (Advisory)', 'تعليقات Gemini (استشارية)')}</strong>
                  <span className="pill gray">{t('Non-authoritative', 'تفسير استشاري')}</span>
                </div>
                <p style={{ margin: '0 0 10px', lineHeight: 1.65, fontSize: 13 }}>
                  {parsedResult.aiCommentary?.summary || t('No narrative summary returned.', 'لم يتم إرجاع ملخص نصي.')}
                </p>
                {Array.isArray(parsedResult.aiCommentary?.recommendations) && parsedResult.aiCommentary.recommendations.length > 0 && (
                  <>
                    <div className="muted" style={{ fontSize: 11, fontWeight: 600, marginBottom: 4 }}>
                      {t('Recommendations', 'التوصيات')}
                    </div>
                    <ul style={{ margin: 0, paddingInlineStart: 18, fontSize: 12, lineHeight: 1.6 }}>
                      {parsedResult.aiCommentary.recommendations.map((rec, idx) => (
                        <li key={idx}>{rec}</li>
                      ))}
                    </ul>
                  </>
                )}
              </div>

              {Array.isArray(parsedResult.limitations) && parsedResult.limitations.length > 0 && (
                <div className="muted" style={{ fontSize: 11 }}>
                  <b>{t('Limitations', 'القيود')}:</b> {parsedResult.limitations.join(' · ')}
                </div>
              )}
            </div>
          )}
        </div>
      </div>
    </>
  );
}
