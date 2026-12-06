import { ACCENTS, useTheme } from "./theme/theme";

// Prévia temporária dos tokens; substituída pela estrutura do app no próximo passo
export default function App() {
  const { theme, setTheme, accent, setAccent } = useTheme();
  return (
    <main style={{ padding: 32, display: "grid", gap: 16, maxWidth: 520 }}>
      <h1>Finance</h1>
      <p className="muted">
        Tema: {theme} · destaque: {accent}
      </p>
      <div style={{ display: "flex", gap: 8 }}>
        {(["light", "dark", "system"] as const).map((t) => (
          <button key={t} onClick={() => setTheme(t)}>
            {t}
          </button>
        ))}
      </div>
      <div style={{ display: "flex", gap: 8 }}>
        {ACCENTS.map((a) => (
          <button key={a.value} onClick={() => setAccent(a.value)}>
            {a.label}
          </button>
        ))}
      </div>
      <div
        style={{
          background: "var(--surface)",
          border: "1px solid var(--line)",
          borderRadius: "var(--radius)",
          padding: 16,
        }}
      >
        <span style={{ color: "var(--accent)", fontWeight: 600 }}>Destaque</span> ·{" "}
        <span className="num pos">+1.897,03</span> · <span className="num neg">−2.159,31</span>
      </div>
    </main>
  );
}
