import { useId, useState } from 'react';

/**
 * Schema-driven form.
 *
 * Field descriptor:
 *   { name, label, type, required, options, hint, note, placeholder, min, max, step, maxLength, autoComplete, disabled }
 *
 * type: text | number | date | select | multiselect | textarea | password | email | checkbox
 */
export default function Form({
  schema,
  values = {},
  onChange,
  onSubmit,
  submitLabel,
  labels,
  hideSubmit = false,
}) {
  const t = labels.get;
  const formId = useId();
  const [touched, setTouched] = useState(false);

  const isMissing = (f) => {
    if (!f.required) return false;
    const v = values[f.name];
    if (f.type === 'multiselect') return !Array.isArray(v) || v.length === 0;
    return v === undefined || v === null || v === '';
  };

  const missing = schema.filter(isMissing);

  function handleSubmit(e) {
    e.preventDefault();
    setTouched(true);
    if (missing.length > 0) return;
    onSubmit?.(values);
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      {schema.map((f) => {
        const inputId = `${formId}-${f.name}`;
        const val = values[f.name] ?? (f.type === 'checkbox' ? false : f.type === 'multiselect' ? [] : '');
        const showError = touched && isMissing(f);
        const fieldLabel = f.labelEnAr ? t(f.labelEnAr[0], f.labelEnAr[1]) : f.label;

        return (
          <div className="field" key={f.name}>
            {f.type !== 'checkbox' && (
              <label htmlFor={inputId}>
                {fieldLabel}
                {f.required && <span style={{ color: 'var(--danger)' }}> *</span>}
              </label>
            )}

            {f.type === 'select' ? (
              <select
                id={inputId}
                value={val}
                disabled={f.disabled}
                onChange={(e) => onChange?.(f.name, e.target.value)}
              >
                <option value="">{t('Select…', 'اختر…')}</option>
                {(f.options ?? []).map((o) => (
                  <option key={o.value} value={o.value}>
                    {o.en !== undefined ? t(o.en, o.ar) : o.label}
                  </option>
                ))}
              </select>
            ) : f.type === 'multiselect' ? (
              <div
                id={inputId}
                style={{
                  display: 'flex',
                  flexWrap: 'wrap',
                  gap: 10,
                  padding: '8px 10px',
                  background: 'var(--input-bg)',
                  border: '1px solid var(--border)',
                  borderRadius: 8,
                }}
              >
                {(f.options ?? []).length === 0 && (
                  <span className="muted" style={{ fontSize: 11 }}>{t('No options available.', 'لا توجد خيارات.')}</span>
                )}
                {(f.options ?? []).map((o) => {
                  const arr = Array.isArray(val) ? val : [];
                  const checked = arr.includes(o.value);
                  return (
                    <label
                      key={o.value}
                      style={{ display: 'inline-flex', alignItems: 'center', gap: 6, color: 'var(--text)', cursor: 'pointer' }}
                    >
                      <input
                        type="checkbox"
                        checked={checked}
                        disabled={f.disabled}
                        onChange={(e) => {
                          const next = e.target.checked
                            ? [...arr, o.value]
                            : arr.filter((x) => x !== o.value);
                          onChange?.(f.name, next);
                        }}
                      />
                      {o.en !== undefined ? t(o.en, o.ar) : o.label}
                    </label>
                  );
                })}
              </div>
            ) : f.type === 'textarea' ? (
              <textarea
                id={inputId}
                value={val}
                placeholder={f.placeholder}
                maxLength={f.maxLength}
                disabled={f.disabled}
                onChange={(e) => onChange?.(f.name, e.target.value)}
              />
            ) : f.type === 'checkbox' ? (
              <label htmlFor={inputId} style={{ display: 'flex', alignItems: 'center', gap: 8, color: 'var(--text)' }}>
                <input
                  id={inputId}
                  type="checkbox"
                  checked={!!val}
                  disabled={f.disabled}
                  onChange={(e) => onChange?.(f.name, e.target.checked)}
                />
                {f.checkLabel ? t(f.checkLabel.en, f.checkLabel.ar) : fieldLabel}
              </label>
            ) : (
              <input
                id={inputId}
                type={f.type ?? 'text'}
                value={val}
                placeholder={f.placeholder}
                min={f.min}
                max={f.max}
                step={f.step}
                maxLength={f.maxLength}
                autoComplete={f.autoComplete}
                disabled={f.disabled}
                onChange={(e) => onChange?.(f.name, e.target.value)}
              />
            )}

            {showError && (
              <span style={{ fontSize: 11, color: 'var(--danger)' }}>
                {t('This field is required.', 'هذا الحقل مطلوب.')}
              </span>
            )}
            {f.hint && !showError && <span className="hint">{f.hint}</span>}
            {f.note && <span className="note">{f.note}</span>}
          </div>
        );
      })}

      {touched && missing.length > 0 && (
        <div className="note" style={{ marginBottom: 12 }}>
          {t('Please fill in all required fields.', 'يرجى ملء جميع الحقول المطلوبة.')}
        </div>
      )}

      {!hideSubmit && (
        <div style={{ display: 'flex', gap: 9, justifyContent: 'flex-end' }}>
          <button className="btn primary" type="submit">
            {submitLabel ?? t('Save', 'حفظ')}
          </button>
        </div>
      )}
    </form>
  );
}
