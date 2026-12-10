/**
 * Prev/Next pager driven by the normalized page shape from lib/pagination.
 */
export default function Pagination({ meta, page, onPage, labels }) {
  const t = labels.get;
  if (!meta || meta.pages <= 1) return null;

  return (
    <div
      style={{
        display: 'flex',
        alignItems: 'center',
        gap: 12,
        marginTop: 14,
        fontSize: 11,
        color: 'var(--muted)',
      }}
    >
      <button className="btn sm" disabled={page <= 1} onClick={() => onPage(page - 1)}>
        ← {t('Prev', 'السابق')}
      </button>
      <span>
        {page} / {meta.pages} · {meta.total}
      </span>
      <button className="btn sm" disabled={page >= meta.pages} onClick={() => onPage(page + 1)}>
        {t('Next', 'التالي')} →
      </button>
    </div>
  );
}
