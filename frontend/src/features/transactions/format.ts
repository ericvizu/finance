import { formatCents } from "../../lib/money";
import type { CategoryLookup } from "./categoryLookup";
import type { ExpenseItem, TransactionLine, TransactionType } from "./transactionsApi";

export const TYPE_OPTIONS = [
  { value: "Expense", label: "Despesa" },
  { value: "Income", label: "Receita" },
] as const;

// Valor com sinal: despesa "−17,24", receita "+1.897,03"
export function signedText(type: TransactionType, cents: number): string {
  return `${type === "Expense" ? "−" : "+"}${formatCents(Math.abs(cents))}`;
}

// Cor da bolinha na linha do tempo: a da categoria, ou a do primeiro item
export function lineColor(line: TransactionLine, items: ExpenseItem[] | undefined, categories: CategoryLookup) {
  const id = line.itemCount > 0 ? items?.[0]?.categoryId : line.categoryId;
  return categories.get(id)?.color ?? "var(--faint)";
}

// Texto curto da categoria (linha do tempo): "Comida › Mercado" ou "Energético + Pão de queijo"
export function lineCategoryText(line: TransactionLine, items: ExpenseItem[] | undefined, categories: CategoryLookup) {
  if (line.itemCount > 0) {
    if (!items) return `${line.itemCount} itens`;
    return items.map((i) => categories.get(i.categoryId)?.name ?? "Sem categoria").join(" + ");
  }
  const category = categories.get(line.categoryId);
  if (!category) return line.categoryName ?? "Sem categoria";
  return category.groupName ? `${category.groupName} › ${category.name}` : category.name;
}
