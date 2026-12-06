import { useSyncExternalStore } from "react";
import { todayIso } from "../../lib/date";
import type { ItemDraft } from "./itemsDraft";
import type { TransactionType } from "./transactionsApi";

// Rascunho do lançamento rápido, fora da tela: ir criar uma conta ou categoria (e voltar) não perde o que foi
// digitado. Fica no sessionStorage, então também aguenta recarregar a página (some ao fechar a aba).

const LAST_ACCOUNT_KEY = "finance.quick.lastAccount";
const STORAGE_KEY = "finance.quick.draft";

export interface QuickDraft {
  type: TransactionType;
  /** Centavos */
  amount: number | null;
  categoryId: string | null;
  accountId: string | null;
  date: string | null;
  description: string;
  /** Compra mista: os itens (a categoria fica em cada um); null = lançamento comum */
  items: ItemDraft[] | null;
}

export type DraftField = keyof QuickDraft;

export interface QuickState {
  open: boolean;
  text: string;
  draft: QuickDraft;
  /** Campos mexidos à mão: o texto não passa por cima deles */
  touched: DraftField[];
  /** Última tela de lançamentos de onde saiu para um cadastro (caminho + filtros): o aviso "Voltar a ele" leva para lá */
  returnTo: string | null;
}

export const emptyDraft = (): QuickDraft => ({
  type: "Expense",
  amount: null,
  categoryId: null,
  accountId: localStorage.getItem(LAST_ACCOUNT_KEY),
  date: todayIso(),
  description: "",
  items: null,
});

const initial = (): QuickState => ({ open: false, text: "", draft: emptyDraft(), touched: [], returnTo: null });

function load(): QuickState {
  try {
    const saved = sessionStorage.getItem(STORAGE_KEY);
    return saved ? { ...initial(), ...(JSON.parse(saved) as QuickState) } : initial();
  } catch {
    return initial();
  }
}

let state = load();
const listeners = new Set<() => void>();

export function setQuick(update: Partial<QuickState> | ((current: QuickState) => Partial<QuickState>)) {
  const changes = typeof update === "function" ? update(state) : update;
  state = { ...state, ...changes };
  sessionStorage.setItem(STORAGE_KEY, JSON.stringify(state));
  listeners.forEach((listener) => listener());
}

export function useQuick(): QuickState {
  return useSyncExternalStore(
    (listener) => {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    () => state,
  );
}

// Depois de salvar: começa de novo, lembrando a última conta usada
export function resetQuick(lastAccountId?: string) {
  if (lastAccountId) localStorage.setItem(LAST_ACCOUNT_KEY, lastAccountId);
  setQuick((current) => ({ ...initial(), open: current.open }));
}

// Tem algo digitado ou escolhido que se perderia?
export function quickHasContent(s: QuickState): boolean {
  const d = s.draft;
  return Boolean(s.text.trim() || d.amount || d.categoryId || d.description.trim() || s.touched.length);
}

// Voltando do cadastro: a conta ou categoria criada já entra escolhida
export function finishQuickCreate(field: "accountId" | "categoryId", id: string) {
  setQuick((current) => ({
    open: true,
    draft: { ...current.draft, [field]: id },
    touched: current.touched.includes(field) ? current.touched : [...current.touched, field],
  }));
}

// O que vai na navegação para o cadastro: o nome digitado, o tipo do lançamento e para onde voltar
export interface QuickCreate {
  name: string;
  type: TransactionType;
  returnTo: string;
}

export function readQuickCreate(state: unknown): QuickCreate | null {
  const value = (state as { quickCreate?: QuickCreate } | null)?.quickCreate;
  return value && typeof value.name === "string" && typeof value.returnTo === "string" ? value : null;
}
