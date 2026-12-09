import { Link } from "react-router";

export default function NotFoundPage() {
  return (
    <div style={{ padding: 32 }}>
      <h1>Página não encontrada</h1>
      <p className="muted">
        <Link to="/">Voltar para o início</Link>
      </p>
    </div>
  );
}
