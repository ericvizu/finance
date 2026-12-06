import { keepPreviousData, useQueries, useQuery } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { toCents } from "../../lib/money";

export type TransactionType = components["schemas"]["TransactionType"];

// Linha da lista unificada (despesas e receitas)
export interface TransactionLine {
  /** Chave da linha: o tipo entra junto porque despesa e receita vêm de tabelas diferentes */
  key: string;
  id: string;
  type: TransactionType;
  accountId: string;
  accountName: string;
  categoryId: string | null;
  categoryName: string | null;
  /** Centavos, sempre positivo (o tipo diz se entrou ou saiu) */
  amount: number;
  description: string;
  date: string;
  createdAt: string;
  /** Quantos itens a despesa tem (0 = lançamento comum) */
  itemCount: number;
}

export interface TransactionFilters {
  from: string;
  to: string;
  type: TransactionType | null;
  accountId: string | null;
  categoryId: string | null;
}

export interface TransactionPage {
  lines: TransactionLine[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

// Parte de uma compra mista (ex.: Monster + pão de queijo): categoria e valor próprios
export interface ExpenseItem {
  id: string;
  /** null só se a categoria foi excluída depois */
  categoryId: string | null;
  /** Centavos */
  amount: number;
  description: string | null;
}

export const lineKey = (type: TransactionType, id: string) => `${type === "Expense" ? "e" : "i"}:${id}`;

type TransactionResponse = components["schemas"]["TransactionResponse"];

const toLine = (r: TransactionResponse): TransactionLine => ({
  key: lineKey(r.type ?? "Expense", r.id ?? ""),
  id: r.id ?? "",
  type: r.type ?? "Expense",
  accountId: r.accountId ?? "",
  accountName: r.accountName ?? "",
  categoryId: r.categoryId ?? null,
  categoryName: r.categoryName ?? null,
  amount: toCents(r.amount ?? 0),
  description: r.description ?? "",
  date: r.date ?? "",
  createdAt: r.createdAt ?? "",
  itemCount: r.itemCount ?? 0,
});

export const transactionKeys = {
  // Tudo que depende de lançamentos (lista, detalhes, saldos das contas) é invalidado junto
  all: ["transactions"] as const,
  list: (filters: TransactionFilters, page: number, pageSize: number) =>
    ["transactions", "list", filters, page, pageSize] as const,
  expense: (id: string) => ["transactions", "expense", id] as const,
};

type ExpenseResponse = components["schemas"]["ExpenseResponse"];

const toItems = (r: ExpenseResponse): ExpenseItem[] =>
  (r.items ?? []).map((i) => ({
    id: i.id ?? "",
    categoryId: i.categoryId ?? null,
    amount: toCents(i.amount ?? 0),
    description: i.description ?? null,
  }));

const fetchExpense = async (id: string) => unwrap(api.GET("/api/Expense/{id}", { params: { path: { id } } }));

// Itens das despesas mistas da página (a lista só traz quantos são); undefined enquanto carrega
export function useExpenseItems(lines: TransactionLine[]): Record<string, ExpenseItem[] | undefined> {
  const ids = lines.filter((l) => l.type === "Expense" && l.itemCount > 0).map((l) => l.id);
  return useQueries({
    queries: ids.map((id) => ({
      queryKey: transactionKeys.expense(id),
      queryFn: async () => toItems(await fetchExpense(id)),
    })),
    combine: (results) => Object.fromEntries(ids.map((id, i) => [id, results[i].data])),
  });
}

export function useTransactions(filters: TransactionFilters, page: number, pageSize: number) {
  return useQuery({
    queryKey: transactionKeys.list(filters, page, pageSize),
    queryFn: async (): Promise<TransactionPage> => {
      const result = await unwrap(
        api.GET("/api/Transaction", {
          params: {
            query: {
              From: filters.from,
              To: filters.to,
              Type: filters.type ?? undefined,
              AccountId: filters.accountId ?? undefined,
              CategoryId: filters.categoryId ?? undefined,
              Page: page,
              PageSize: pageSize,
            },
          },
        }),
      );
      return {
        lines: (result.items ?? []).map(toLine),
        page: result.page ?? page,
        pageSize: result.pageSize ?? pageSize,
        totalCount: result.totalCount ?? 0,
        totalPages: result.totalPages ?? 0,
      };
    },
    // Trocar de página ou filtro mantém a lista anterior na tela até a nova chegar
    placeholderData: keepPreviousData,
  });
}
