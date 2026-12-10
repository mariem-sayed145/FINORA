import { useEffect, useState } from 'react';
import { subscribeToasts } from '../lib/toast.js';

export default function ToastHost() {
  const [items, setItems] = useState([]);

  useEffect(() => {
    return subscribeToasts((item) => {
      setItems((prev) => [...prev, item]);
      setTimeout(
        () => setItems((prev) => prev.filter((x) => x.id !== item.id)),
        6000,
      );
    });
  }, []);

  if (items.length === 0) return null;

  return (
    <div
      style={{
        position: 'fixed',
        insetInlineEnd: 20,
        bottom: 20,
        zIndex: 200,
        display: 'flex',
        flexDirection: 'column',
        gap: 8,
        maxWidth: 380,
      }}
    >
      {items.map((item) => (
        <div
          key={item.id}
          className="err-box"
          role="alert"
          style={{
            background: item.tone === 'success' ? 'var(--ok-bg)' : undefined,
            borderColor: item.tone === 'success' ? 'var(--ok-border)' : undefined,
            color: item.tone === 'success' ? 'var(--ok-fg)' : undefined,
            boxShadow: 'var(--shadow-pop)',
            cursor: 'pointer',
          }}
          onClick={() =>
            setItems((prev) => prev.filter((x) => x.id !== item.id))
          }
        >
          {item.message}
        </div>
      ))}
    </div>
  );
}
