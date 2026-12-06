import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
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

export interface YearlySummary {
  totalIncome: number;
  totalExpense: number;
  peopleDeduction: number;
  remaining: number;
  /** Colunas da tabela: contas que gastaram no ano, a que mais gastou primeiro */
  accounts: YearAccount[];
  /** Sempre os 12 meses */
  months: MonthTotals[];
}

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
      };
    },
    placeholderData: keepPreviousData,
  });
}
