import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import api from '../api.js';
import { useAsync, useCurrentUser, useMutation } from '../hooks.js';
import Modal, { CancelButton } from '../components/Modal.jsx';
import DataTable from '../components/DataTable.jsx';
import Pagination from '../components/Pagination.jsx';
import { PERMS, hasPermission } from '../lib/auth.js';
import { normalizePage } from '../lib/pagination.js';
import { toHumanDateTime } from '../lib/http.js';

const STATUS = {
  Queued: { cls: 'gray', en: 'Queued', ar: 'في الانتظار' },
  Running: { cls: 'blue', en: 'Running', ar: 'قيد التشغيل' },
  Succeeded: { cls: 'green', en: 'Succeeded', ar: 'نجحت' },
  Failed: { cls: 'red', en: 'Failed', ar: 'فشلت' },
  Cancelled: { cls: 'gray', en: 'Cancelled', ar: 'ملغاة' },
};

const FILTERS = ['All', 'Queued', 'Running', 'Succeeded', 'Failed', 'Cancelled'];

export default function Jobs({ labels }) {
  const t = labels.get;
  const user = useCurrentUser();
  const canCancel = hasPermission(PERMS.JobsCancel, user);
  const [searchParams, setSearchParams] = useSearchParams();
  const filter = searchParams.get('status') ?? 'All';
  const page = Math.max(1, Number(searchParams.get('page') ?? 1) || 1);
  const [result, setResult] = useState(null);
  const [confirm, setConfirm] = useState(null);

  const updateParams = (next) => {
    const merged = new URLSearchParams(searchParams);
    for (const [k, v] of Object.entries(next)) {
      if (!v || (k === 'page' && Number(v) <= 1) || (k === 'status' && v === 'All')) {
        merged.delete(k);
      } else {
        merged.set(k, String(v));
      }
    }
    setSearchParams(merged, { replace: true });
  };

  const list = useAsync(
    () => {
      const params = { PageNumber: page, PageSize: 10 };
      if (filter !== 'All') params.Status = filter;
      return api.get('/jobs', { params });
    },
    [filter, page],
  );
  const meta = normalizePage(list.data);

  const cancelJob = useMutation((id) => api.post(`/jobs/${id}/cancel`));

  async function doCancel() {
    try {
      await cancelJob.mutate(confirm);
      setConfirm(null);
      list.reload();
    } catch {
      /* keep dialog open on failure */
    }
  }

  async function showResult(job) {
    try {
      const data = await api.get(`/jobs/${job.id}/result`);
      setResult(data);
    } catch (err) {
      setResult({ error: err.message });
    }
  }

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">{t('Background Jobs', 'المهام الخلفية')}</h1>
          <div className="page-sub">
            {t('Long-running tasks and their results.', 'المهام طويلة التشغيل ونتائجها.')}
          </div>
        </div>
        <div className="head-actions">
          <button className="btn ghost" onClick={() => list.reload()}>
            ⟳ {t('Refresh', 'تحديث')}
          </button>
        </div>
      </div>

      <div className="chips">
        {FILTERS.map((f) => (
          <button
            key={f}
            className={`chip ${filter === f ? 'on' : ''}`}
            onClick={() => updateParams({ status: f, page: 1 })}
          >
            {f === 'All' ? t('All', 'الكل') : t(STATUS[f].en, STATUS[f].ar)}
          </button>
        ))}
      </div>

      <div className="card">
        <DataTable
          columns={[
            { key: 'type', header: t('Job', 'المهمة') },
            {
              key: 'status',
              header: t('Status', 'الحالة'),
              render: (r) => (
                <span className={`pill ${STATUS[r.status]?.cls ?? 'gray'}`}>
                  {t(STATUS[r.status]?.en ?? r.status, STATUS[r.status]?.ar ?? r.status)}
                </span>
              ),
            },
            { key: 'createdAt', header: t('Created', 'أُنشئت'), render: (r) => toHumanDateTime(r.createdAt) },
            { key: 'startedAt', header: t('Started', 'بدأت'), render: (r) => toHumanDateTime(r.startedAt) },
            { key: 'completedAt', header: t('Finished', 'انتهت'), render: (r) => toHumanDateTime(r.completedAt) },
            { key: 'errorSummary', header: t('Details', 'التفاصيل'), render: (r) => r.errorSummary ?? r.parametersSummary ?? '—' },
            {
              key: 'actions',
              header: '',
              align: 'end',
              render: (r) => (
                <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
                  {r.resultAvailable && (
                    <button className="btn sm" onClick={() => showResult(r)}>
                      {t('Result', 'النتيجة')}
                    </button>
                  )}
                  {canCancel && (r.status === 'Queued' || r.status === 'Running') && (
                    <button className="btn sm danger" onClick={() => { cancelJob.reset(); setConfirm(r.id); }}>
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
          emptyText={t('No jobs found.', 'لا توجد مهام.')}
        />
        <Pagination meta={meta} page={page} onPage={(p) => updateParams({ page: p })} labels={labels} />
      </div>

      <p className="note" style={{ marginTop: 14 }}>
        {t(
          'Jobs are scoped to the requesting user; another user’s job returns 404.',
          'المهام محصورة على المستخدم الطالب؛ مهمة مستخدم آخر ترجع 404.',
        )}
      </p>

      <Modal
        open={!!result}
        title={t('Job Result', 'نتيجة المهمة')}
        onClose={() => setResult(null)}
        size="lg"
        footer={<CancelButton onClose={() => setResult(null)} labels={labels} />}
      >
        {result?.error ? (
          <div className="err-box">{result.error}</div>
        ) : (
          <pre
            className="mono"
            style={{
              whiteSpace: 'pre-wrap',
              wordBreak: 'break-word',
              fontSize: 11,
              maxHeight: '50vh',
              overflow: 'auto',
            }}
          >
            {typeof result?.result === 'string'
              ? result.result
              : JSON.stringify(result, null, 2)}
          </pre>
        )}
      </Modal>

      <Modal
        open={!!confirm}
        title={t('Cancel Job', 'إلغاء المهمة')}
        onClose={() => setConfirm(null)}
        size="sm"
        loading={cancelJob.loading}
        footer={
          <>
            <button className="btn" onClick={() => setConfirm(null)} type="button">
              {t('Keep', 'إبقاء')}
            </button>
            <button className="btn danger" onClick={doCancel} disabled={cancelJob.loading} type="button">
              {t('Cancel job', 'إلغاء المهمة')}
            </button>
          </>
        }
      >
        {cancelJob.error && <div className="err-box" style={{ marginBottom: 12 }}>{cancelJob.error}</div>}
        <div className="note">
          {t(
            'Cancel a queued or running job. The job stops at its next checkpoint.',
            'إلغاء مهمة في الانتظار أو قيد التشغيل. تتوقف عند نقطة التحقق التالية.',
          )}
        </div>
      </Modal>
    </>
  );
}
