import { keepPreviousData, useQuery } from "@tanstack/react-query";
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
};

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
