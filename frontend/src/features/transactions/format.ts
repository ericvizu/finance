import { formatCents } from "../../lib/money";
import type { TransactionType } from "./transactionsApi";

// Valor com sinal: despesa "−17,24", receita "+1.897,03"
export function signedText(type: TransactionType, cents: number): string {
  return `${type === "Expense" ? "−" : "+"}${formatCents(Math.abs(cents))}`;
}
