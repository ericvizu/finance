import { formatCents } from "../../lib/money";
import styles from "./InstallmentTag.module.css";

// Ao lado da descrição: "estorno" na linha do estorno; "estornado" (ou parcial) na despesa que teve dinheiro de volta
export function RefundTag({
  line,
}: {
  line: { type: string; amount: number; refundOfExpenseId: string | null; refundedAmount: number };
}) {
  if (line.refundOfExpenseId) {
    return (
      <span className={styles.tag} title="Dinheiro de uma despesa que voltou: abate a despesa, não conta como receita">
        estorno
      </span>
    );
  }
  if (line.type !== "Expense" || line.refundedAmount <= 0) return null;
  const whole = line.refundedAmount >= line.amount;
  return (
    <span
      className={styles.tag}
      title={`Estornado: ${formatCents(line.refundedAmount)} de ${formatCents(line.amount)}`}
    >
      {whole ? "estornada" : "estorno parcial"}
    </span>
  );
}
