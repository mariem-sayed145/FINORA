/**
 * The backend returns three different page shapes. This normalizer maps all
 * of them to one form every screen can rely on.
 *
 *   PaginatedList<T>     → {items, pageNumber, pageSize, totalCount, totalPages, ...}
 *   DocumentPageDto      → {items, totalCount, pageNumber, pageSize}            (no totalPages)
 *   Embedded paging      → LedgerDto / AccountsReceivableDto carry page/pageSize/totalCount/totalPages directly
 *
 * Result: { items, total, page, pages }
 */
export function normalizePage(data) {
  if (!data) return { items: [], total: 0, page: 1, pages: 1 };

  // Plain array (unpaginated endpoint such as /roles or /permissions).
  if (Array.isArray(data)) return { items: data, total: data.length, page: 1, pages: 1 };

  const items = Array.isArray(data.items) ? data.items : [];
  const total = Number(data.totalCount ?? data.total ?? items.length) || 0;
  const page = Number(data.pageNumber ?? data.page ?? 1) || 1;
  const size = Number(data.pageSize ?? 10) || 10;
  const pages =
    Number(data.totalPages ?? data.pages) || Math.max(1, Math.ceil(total / size)) || 1;

  return { items, total, page, pages };
}
