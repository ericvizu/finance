import { formatCents } from "../../lib/money";
import type { CategoryLookup } from "./categoryLookup";
import type { ExpenseItem, TransactionLine, TransactionType } from "./transactionsApi";

export const TYPE_OPTIONS = [
  { value: "Expense", label: "Despesa" },
  { value: "Income", label: "Receita" },
] as const;

// Valor com sinal: despesa "−17,24", receita "+1.897,03" (transferência não tem sinal: só muda de conta)
export function signedText(type: TransactionType, cents: number): string {
  const sign = type === "Expense" ? "−" : type === "Income" ? "+" : "";
  return `${sign}${formatCents(Math.abs(cents))}`;
}

// Conta da linha; na transferência, de onde saiu e para onde foi: "Nubank → Cofrinho"
export const lineAccountText = (line: TransactionLine) =>
  line.type === "Transfer" ? `${line.accountName} → ${line.toAccountName ?? ""}` : line.accountName;

// Cor da bolinha na linha do tempo: a da categoria, ou a do primeiro item
export function lineColor(line: TransactionLine, items: ExpenseItem[] | undefined, categories: CategoryLookup) {
  const id = line.itemCount > 0 ? items?.[0]?.categoryId : line.categoryId;
  return categories.get(id)?.color ?? "var(--faint)";
}

// Texto curto da categoria (linha do tempo): "Comida › Mercado" ou "Energético + Pão de queijo"
export function lineCategoryText(line: TransactionLine, items: ExpenseItem[] | undefined, categories: CategoryLookup) {
  if (line.type === "Transfer") return "Transferência";
  if (line.itemCount > 0) {
    if (!items) return `${line.itemCount} itens`;
    return items.map((i) => categories.get(i.categoryId)?.name ?? "Sem categoria").join(" + ");
  }
  const category = categories.get(line.categoryId);
  if (!category) return line.categoryName ?? "Sem categoria";
  return category.groupName ? `${category.groupName} › ${category.name}` : category.name;
}
