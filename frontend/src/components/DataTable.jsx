/**
 * Shared table with loading, error and empty states so list pages stop
 * re-implementing the same markup.
 *
 * columns: [{ key, header, render?(row), className?, align? }]
 */
export default function DataTable({ columns, rows, loading, error, emptyText = 'No data.' }) {
  if (loading) return <div className="skeleton" style={{ height: 180 }} />;
  if (error) return <div className="err-box">{error}</div>;

  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            {columns.map((c) => (
              <th
                key={c.key}
                style={c.align === 'end' ? { textAlign: 'end' } : undefined}
              >
                {c.header}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {(!rows || rows.length === 0) && (
            <tr key="__empty">
              <td colSpan={columns.length} className="empty">
                {emptyText}
              </td>
            </tr>
          )}
          {rows?.map((row, rowIndex) => (
            <tr key={row.id ?? row.key ?? `row-${rowIndex}`}>
              {columns.map((c) => (
                <td
                  key={c.key}
                  className={c.className}
                  style={c.align === 'end' ? { textAlign: 'end' } : undefined}
                >
                  {c.render ? c.render(row) : row[c.key]}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
