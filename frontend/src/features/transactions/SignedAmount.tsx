import { signedText } from "./format";
import type { TransactionType } from "./transactionsApi";

// Valor com sinal e cor: despesa em vermelho, receita em verde
export function SignedAmount({ line }: { line: { type: TransactionType; amount: number } }) {
  return <span className={`num ${line.type === "Expense" ? "neg" : "pos"}`}>{signedText(line.type, line.amount)}</span>;
}
