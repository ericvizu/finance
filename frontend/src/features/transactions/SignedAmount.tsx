import { signedText } from "./format";
import type { TransactionType } from "./transactionsApi";

const COLOR: Record<TransactionType, string> = { Expense: "neg", Income: "pos", Transfer: "" };

// Valor com sinal e cor: despesa em vermelho, receita em verde, transferência sem sinal nem cor
export function SignedAmount({ line }: { line: { type: TransactionType; amount: number } }) {
  return <span className={`num ${COLOR[line.type]}`}>{signedText(line.type, line.amount)}</span>;
}
