import { formatCents } from "../../lib/money";

// O pix do mês: positivo = você manda, negativo = a pessoa te manda
export function BalanceText({ balance }: { balance: number }) {
  if (balance > 0)
    return (
      <span className="num" style={{ color: "var(--accent)" }}>
        enviar {formatCents(balance)}
      </span>
    );
  if (balance < 0) return <span className="num pos">receber {formatCents(-balance)}</span>;
  return <span className="muted">acertado</span>;
}
