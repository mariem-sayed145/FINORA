/**
 * HTTP helpers shared by every screen.
 */

/** Generate an Idempotency-Key (8–128 chars) for safe financial commands. */
export function genIdempotencyKey() {
  if (crypto?.randomUUID) return crypto.randomUUID();
  const s = 'abcdefghijklmnopqrstuvwxyz0123456789';
  let out = '';
  for (let i = 0; i < 32; i++) out += s[Math.floor(Math.random() * s.length)];
  return out;
}

/** Format a Date or ISO string as yyyy-MM-dd (DateOnly on the backend). */
export function toDateOnly(value) {
  if (!value) return '';
  const d = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(d.getTime())) return '';
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(
    d.getDate(),
  ).padStart(2, '0')}`;
}

/** Human date: "Nov 30, 2026" / keeps null → '—'. */
export function toHumanDate(value) {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
}

/** "yyyy-MM-dd HH:mm" for timestamps. */
export function toHumanDateTime(value) {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '—';
  return `${toDateOnly(d)} ${String(d.getHours()).padStart(2, '0')}:${String(
    d.getMinutes(),
  ).padStart(2, '0')}`;
}

/** USD-style currency formatting. */
export function toCurrency(value, { dash = '—' } = {}) {
  if (value === null || value === undefined || value === '') return dash;
  const n = Number(value);
  if (Number.isNaN(n)) return dash;
  return n.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}
