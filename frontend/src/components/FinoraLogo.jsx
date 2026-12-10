/**
 * Official FINORA brand logo component.
 * Renders the supplied FINORA logo without distorting, stretching, or recoloring.
 * On dark backgrounds, places the full logo on a crisp white pill plate so the
 * original deep-navy wordmark maintains full contrast without modifying the asset.
 */
export default function FinoraLogo({ variant = 'full', height = 54, className = '' }) {
  const isMark = variant === 'mark';
  const src = isMark ? '/logo-mark.png' : '/logo-full.png';

  const img = (
    <img
      src={src}
      alt="FINORA"
      className={className}
      style={{
        height,
        width: 'auto',
        maxWidth: '100%',
        objectFit: 'contain',
        display: 'block',
        userSelect: 'none',
      }}
    />
  );

  if (isMark) return img;
  return <span className="logo-plate full">{img}</span>;
}
