import { useSyncExternalStore } from "react";
import { todayIso } from "../../lib/date";
import type { ItemDraft } from "./itemsDraft";
import type { EntryType } from "./transactionsApi";

// Rascunho do lançamento rápido, fora da tela: ir criar uma conta ou categoria (e voltar) não perde o que foi
// digitado. Fica no sessionStorage, então também aguenta recarregar a página (some ao fechar a aba).

const LAST_ACCOUNT_KEY = "finance.quick.lastAccount";
const STORAGE_KEY = "finance.quick.draft";

export interface QuickDraft {
  type: EntryType;
  /** Centavos */
  amount: number | null;
  categoryId: string | null;
  /** Marcador (Coca): só em despesa sem itens */
  tagId: string | null;
  accountId: string | null;
  date: string | null;
  description: string;
  /** Compra mista: os itens (a categoria fica em cada um); null = lançamento comum */
  items: ItemDraft[] | null;
  /** "3*pdq": quantas unidades (só despesa sem itens); null vale 1. Rascunhos antigos não têm */
  quantity?: number | null;
}

export type DraftField = keyof QuickDraft;

export interface QuickState {
  open: boolean;
  text: string;
  draft: QuickDraft;
  /** Campos mexidos à mão: o texto não passa por cima deles */
  touched: DraftField[];
  /** "Detalhar em itens" sem itens no texto: a divisão fica enquanto o texto não traz os itens (depois do "=") */
  split: boolean;
  /** Última tela de lançamentos de onde saiu para um cadastro (caminho + filtros): o aviso "Voltar a ele" leva para lá */
  returnTo: string | null;
}

export const emptyDraft = (): QuickDraft => ({
  type: "Expense",
  amount: null,
  categoryId: null,
  tagId: null,
  accountId: localStorage.getItem(LAST_ACCOUNT_KEY),
  date: todayIso(),
  description: "",
  items: null,
  quantity: null,
});

const initial = (): QuickState => ({
  open: false,
  text: "",
  draft: emptyDraft(),
  touched: [],
  split: false,
  returnTo: null,
});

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

// Rascunho que ficou vazio (texto e campos apagados): o que tinha sido mexido à mão nesses campos deixa de valer,
// para o texto voltar a preenchê-los
export const CONTENT_FIELDS: DraftField[] = ["amount", "categoryId", "tagId", "description", "items", "quantity"];

export function setQuick(update: Partial<QuickState> | ((current: QuickState) => Partial<QuickState>)) {
  const changes = typeof update === "function" ? update(state) : update;
  state = { ...state, ...changes };
  if (!quickHasContent(state) && (state.split || state.touched.some((field) => CONTENT_FIELDS.includes(field))))
    state = { ...state, split: false, touched: state.touched.filter((field) => !CONTENT_FIELDS.includes(field)) };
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

// Tem algo digitado que se perderia? Conta, data e tipo sozinhos não contam (já vêm preenchidos)
export function quickHasContent(s: QuickState): boolean {
  const d = s.draft;
  return Boolean(s.text.trim() || d.amount || d.categoryId || d.tagId || d.description.trim() || d.items?.length);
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
  type: EntryType;
  returnTo: string;
  /** Vindo de um formulário (despesa fixa, receita fixa, parcelado) e não do lançamento rápido: a chave do rascunho */
  target?: string;
  /** Nome do formulário de onde veio, para o aviso (ex.: "despesa fixa") */
  origin?: string;
}

export function readQuickCreate(state: unknown): QuickCreate | null {
  const value = (state as { quickCreate?: QuickCreate } | null)?.quickCreate;
  return value && typeof value.name === "string" && typeof value.returnTo === "string" ? value : null;
}
