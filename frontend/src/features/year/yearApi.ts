import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { toCents } from "../../lib/money";
import type { AccountType } from "../accounts/accountsApi";

// O ano mês a mês (GET /api/Summary/yearly), em centavos

export interface YearAccount {
  accountId: string;
  name: string;
  type: AccountType;
  /** Total que saiu da conta no ano */
  expense: number;
}

export interface MonthTotals {
  /** 1 a 12 */
  month: number;
  income: number;
  /** Já descontado o que você pagou por pessoas */
  expense: number;
  peopleDeduction: number;
  remaining: number;
  /** Quanto saiu de cada conta no mês (só as que gastaram) */
  byAccount: Record<string, number>;
}

// Uma linha de categoria no ano: o total e os 12 meses (zero quando não houve gasto); categoryId null = sem categoria
export interface YearCategory {
  categoryId: string | null;
  name: string | null;
  total: number;
  /** Sempre 12 valores, janeiro primeiro */
  months: number[];
}

// Um grupo no ano: o gasto direto nele mais o das subcategorias, mês a mês; as linhas dele, a maior primeiro
export interface YearCategoryGroup extends YearCategory {
  color: string | null;
  categories: YearCategory[];
}

export interface YearlySummary {
  totalIncome: number;
  totalExpense: number;
  peopleDeduction: number;
  remaining: number;
  /** Colunas da tabela: contas que gastaram no ano, a que mais gastou primeiro */
  accounts: YearAccount[];
  /** Sempre os 12 meses */
  months: MonthTotals[];
  /** O que saiu por grupo de categorias, mês a mês (antes do desconto de pessoas); o maior primeiro */
  expenseGroups: YearCategoryGroup[];
}

type YearCategoryResponse = components["schemas"]["YearCategoryResponse"];

const toYearCategory = (c: YearCategoryResponse): YearCategory => ({
  categoryId: c.categoryId ?? null,
  name: c.name ?? null,
  total: toCents(c.total ?? 0),
  months: Array.from({ length: 12 }, (_, i) => toCents(c.months?.[i] ?? 0)),
});

export function useYearlySummary(year: number) {
  return useQuery({
    // Debaixo de "summary": salvar um lançamento atualiza o ano também
    queryKey: ["summary", "yearly", year],
    queryFn: async (): Promise<YearlySummary> => {
      const r = await unwrap(api.GET("/api/Summary/yearly", { params: { query: { Year: year } } }));
      return {
        totalIncome: toCents(r.totalIncome ?? 0),
        totalExpense: toCents(r.totalExpense ?? 0),
        peopleDeduction: toCents(r.peopleDeduction ?? 0),
        remaining: toCents(r.remaining ?? 0),
        accounts: (r.accounts ?? []).map((a) => ({
          accountId: a.accountId ?? "",
          name: a.name ?? "",
          type: a.type ?? "Bank",
          expense: toCents(a.expense ?? 0),
        })),
        months: (r.months ?? []).map((m) => ({
          month: m.month ?? 0,
          income: toCents(m.income ?? 0),
          expense: toCents(m.expense ?? 0),
          peopleDeduction: toCents(m.peopleDeduction ?? 0),
          remaining: toCents(m.remaining ?? 0),
          byAccount: Object.fromEntries((m.accounts ?? []).map((a) => [a.accountId ?? "", toCents(a.expense ?? 0)])),
        })),
        expenseGroups: (r.expenseGroups ?? []).map((g) => ({
          ...toYearCategory(g),
          color: g.color ?? null,
          categories: (g.categories ?? []).map(toYearCategory),
        })),
      };
    },
    placeholderData: keepPreviousData,
  });
}
