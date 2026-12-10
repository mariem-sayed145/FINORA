import { useEffect, useState } from 'react';
import api from '../api.js';

/**
 * Editable permission matrix for one role.
 * Mount with key={roleId} so loading starts cleanly on role changes.
 */
export default function PermissionMatrix({ roleId, labels, onSaved, canEdit = false }) {
  const t = labels.get;
  const [all, setAll] = useState([]);
  const [selected, setSelected] = useState(new Set());
  const [loading, setLoading] = useState(Boolean(roleId));
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (!roleId) return;
    let cancelled = false;
    Promise.all([api.get('/permissions'), api.get(`/permissions/by-role/${roleId}`)])
      .then(([everyPerm, rolePerm]) => {
        if (cancelled) return;
        setAll(Array.isArray(everyPerm) ? everyPerm : []);
        setSelected(
          new Set((Array.isArray(rolePerm) ? rolePerm : []).map((p) => p.code)),
        );
        setLoading(false);
      })
      .catch((err) => {
        if (cancelled) return;
        setError(err.message);
        setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [roleId]);

  function toggle(code) {
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(code)) next.delete(code);
      else next.add(code);
      return next;
    });
  }

  async function save() {
    setSaving(true);
    setError(null);
    try {
      await api.put(`/roles/${roleId}/permissions`, {
        permissionCodes: [...selected],
      });
      onSaved?.();
    } catch (err) {
      setError(err.message);
    } finally {
      setSaving(false);
    }
  }

  if (loading) return <div className="skeleton" style={{ height: 200 }} />;
  if (error && all.length === 0) return <div className="err-box">{error}</div>;

  const groups = all.reduce((acc, perm) => {
    const module = perm.module || perm.code.split('.')[0];
    (acc[module] ??= []).push(perm);
    return acc;
  }, {});

  return (
    <>
      {error && <div className="err-box" style={{ marginBottom: 12 }}>{error}</div>}

      {Object.entries(groups).map(([module, perms]) => (
        <div key={module}>
          <div className="section-label">{module}</div>
          <div style={{ display: 'flex', gap: 16, flexWrap: 'wrap', fontSize: 12 }}>
            {perms.map((p) => (
              <label
                key={p.id}
                style={{ display: 'inline-flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}
                title={p.description ?? ''}
              >
                <input
                  type="checkbox"
                  checked={selected.has(p.code)}
                  onChange={() => toggle(p.code)}
                  disabled={!canEdit || saving}
                />
                {p.code}
              </label>
            ))}
          </div>
        </div>
      ))}

      {all.length === 0 && (
        <div className="empty">{t('No permissions defined.', 'لا توجد صلاحيات معرّفة.')}</div>
      )}

      {canEdit && (
        <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: 18 }}>
          <button className="btn primary" onClick={save} disabled={saving} type="button">
            {saving ? t('Saving…', 'جارٍ الحفظ…') : t('Save Permissions', 'حفظ الصلاحيات')}
          </button>
        </div>
      )}
    </>
  );
}
