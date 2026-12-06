// Anel de quanto do que entrou já saiu (passou de 100% fica vermelho)
export function Ring({ ratio }: { ratio: number }) {
  const r = 22;
  const length = 2 * Math.PI * r;
  const filled = Math.min(Math.max(ratio, 0), 1) * length;
  return (
    <svg width="54" height="54" viewBox="0 0 54 54" aria-hidden style={{ flex: "none" }}>
      <circle cx="27" cy="27" r={r} fill="none" stroke="var(--surface-2)" strokeWidth="6" />
      <circle
        cx="27"
        cy="27"
        r={r}
        fill="none"
        stroke={ratio > 1 ? "var(--neg)" : "var(--accent)"}
        strokeWidth="6"
        strokeLinecap="round"
        strokeDasharray={`${filled} ${length}`}
        transform="rotate(-90 27 27)"
      />
      <text x="27" y="31" textAnchor="middle" style={{ font: "600 11px var(--font)", fill: "var(--text)" }}>
        {Math.round(ratio * 100)}%
      </text>
    </svg>
  );
}
