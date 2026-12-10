/**
 * Status → pill color map used by every list screen.
 * Pass a per-screen MAP: { Draft: { cls, en, ar }, ... }.
 */
export default function StatusPill({ value, map, labels }) {
  const t = labels.get;
  const entry = map?.[value];
  if (!entry) return <span className="pill gray">{value}</span>;
  return <span className={`pill ${entry.cls}`}>{t(entry.en, entry.ar)}</span>;
}
