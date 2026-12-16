import { formatCents } from "../../lib/money";
import type { ItemInput } from "./transactionsApi";

// Item sendo editado (no lançamento rápido ou no painel): pode estar incompleto até salvar
export interface ItemDraft {
  /** Chave da linha na tela */
  key: string;
  categoryId: string | null;
  /** Centavos */
  amount: number | null;
  description: string;
  /** Marcador do item (Coca); rascunhos antigos não têm */
  tagId?: string | null;
  /** Quantas unidades (2 Cocas); vazio vale 1 */
  quantity?: number | null;
}

// As mesmas regras da API (ExpenseService)
export const MIN_ITEMS = 2;
export const MAX_ITEMS = 20;

export const newItem = (
  categoryId: string | null = null,
  amount: number | null = null,
  description = "",
  tagId: string | null = null,
  quantity: number | null = null,
): ItemDraft => ({
  key: crypto.randomUUID(),
  categoryId,
  amount,
  description,
  tagId,
  quantity,
});

export const itemsSum = (items: readonly ItemDraft[]) => items.reduce((sum, i) => sum + (i.amount ?? 0), 0);

// Primeiro problema dos itens, ou undefined se dá para salvar
export function itemsError(items: readonly ItemDraft[], total: number | null): string | undefined {
  if (items.length < MIN_ITEMS) return `Uma compra mista precisa de pelo menos ${MIN_ITEMS} itens.`;
  if (items.length > MAX_ITEMS) return `No máximo ${MAX_ITEMS} itens.`;
  if (items.some((i) => !i.categoryId)) return "Escolha a categoria de cada item.";
  if (items.some((i) => !i.amount)) return "Informe o valor de cada item.";
  const sum = itemsSum(items);
  if (total !== null && sum !== total)
    return `Os itens somam ${formatCents(sum)}, mas o total é ${formatCents(total)}.`;
  return undefined;
}

export const toItemInputs = (items: readonly ItemDraft[]): ItemInput[] =>
  items.map((i) => ({
    categoryId: i.categoryId!,
    amount: i.amount!,
    description: i.description,
    tagId: i.tagId ?? null,
    quantity: i.quantity ?? null,
  }));
