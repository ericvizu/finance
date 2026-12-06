import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { toCents } from "../../lib/money";
import type { AccountType } from "../accounts/accountsApi";

// Resumo de um mês (GET /api/Summary/monthly): valores em centavos, como no resto da tela

export interface AccountSummary {
  accountId: string;
  name: string;
  type: AccountType;
  income: number;
  expense: number;
}

export interface CategorySummary {
  /** null = sem categoria */
  categoryId: string | null;
  name: string | null;
  parentId: string | null;
  total: number;
  count: number;
}

export interface MonthlySummary {
  totalIncome: number;
  /** Despesas já descontado o que você pagou por pessoas (peopleDeduction) */
  totalExpense: number;
  peopleDeduction: number;
  remaining: number;
  accounts: AccountSummary[];
  /** Somam totalExpense + peopleDeduction; compra mista conta pelos itens */
  expenseCategories: CategorySummary[];
  incomeCategories: CategorySummary[];
}

// Acerto do mês com uma pessoa (conta do tipo Pessoa): balance positivo = você manda o pix; negativo = ela te deve
export interface PersonBalance {
  accountId: string;
  name: string;
  /** Despesas na conta dela: o que ela pagou por você */
  paidForYou: number;
  /** Quantos lançamentos (ou itens, na compra mista) ela pagou */
  paidForYouCount: number;
  /** Receitas na conta dela: o que você pagou por ela */
  youPaid: number;
  youPaidCount: number;
  balance: number;
}

export const summaryKeys = {
  all: ["summary"] as const,
  monthly: (year: number, month: number) => ["summary", "monthly", year, month] as const,
  people: (year: number, month: number) => ["summary", "people", year, month] as const,
};

type CategoryResponse = components["schemas"]["CategorySummaryResponse"];

const toCategory = (c: CategoryResponse): CategorySummary => ({
  categoryId: c.categoryId ?? null,
  name: c.name ?? null,
  parentId: c.parentId ?? null,
  total: toCents(c.total ?? 0),
  count: c.count ?? 0,
});

export function useMonthlySummary(year: number, month: number) {
  return useQuery({
    queryKey: summaryKeys.monthly(year, month),
    queryFn: async (): Promise<MonthlySummary> => {
      const r = await unwrap(api.GET("/api/Summary/monthly", { params: { query: { Year: year, Month: month } } }));
      return {
        totalIncome: toCents(r.totalIncome ?? 0),
        totalExpense: toCents(r.totalExpense ?? 0),
        peopleDeduction: toCents(r.peopleDeduction ?? 0),
        remaining: toCents(r.remaining ?? 0),
        accounts: (r.accounts ?? []).map((a) => ({
          accountId: a.accountId ?? "",
          name: a.name ?? "",
          type: a.type ?? "Bank",
          income: toCents(a.income ?? 0),
          expense: toCents(a.expense ?? 0),
        })),
        expenseCategories: (r.expenseCategories ?? []).map(toCategory),
        incomeCategories: (r.incomeCategories ?? []).map(toCategory),
      };
    },
    // Trocar de mês mantém os números anteriores na tela até os novos chegarem
    placeholderData: keepPreviousData,
  });
}

export function usePeopleBalance(year: number, month: number) {
  return useQuery({
    queryKey: summaryKeys.people(year, month),
    queryFn: async (): Promise<PersonBalance[]> => {
      const r = await unwrap(api.GET("/api/Summary/people", { params: { query: { Year: year, Month: month } } }));
      return (r.people ?? []).map((p) => ({
        accountId: p.accountId ?? "",
        name: p.name ?? "",
        paidForYou: toCents(p.paidForYou ?? 0),
        paidForYouCount: p.paidForYouCount ?? 0,
        youPaid: toCents(p.youPaid ?? 0),
        youPaidCount: p.youPaidCount ?? 0,
        balance: toCents(p.balance ?? 0),
      }));
    },
    placeholderData: keepPreviousData,
  });
}
