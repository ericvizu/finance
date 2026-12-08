import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import { toCents } from "../../lib/money";

// A previsão dos próximos meses (GET /api/Summary/projection), em centavos

export interface ProjectionMonth {
  year: number;
  /** 1 a 12 */
  month: number;
  income: number;
  expense: number;
  remaining: number;
  /** As sobras somadas desde o primeiro mês */
  accumulated: number;
  /** O que já está lançado no mês (parcelas, lançamentos com data futura) */
  registeredIncome: number;
  registeredExpense: number;
  /** Receitas e despesas fixas que ainda vão ser geradas */
  recurringIncome: number;
  recurringExpense: number;
  /** O líquido previsto dos salários que ainda não têm holerite no mês */
  salary: number;
}

export interface Projection {
  months: ProjectionMonth[];
  totalRemaining: number;
}

export function useProjection(months: number) {
  return useQuery({
    // Debaixo de "summary": salvar um lançamento atualiza a previsão também
    queryKey: ["summary", "projection", months],
    queryFn: async (): Promise<Projection> => {
      const r = await unwrap(api.GET("/api/Summary/projection", { params: { query: { Months: months } } }));
      return {
        months: (r.months ?? []).map((m) => ({
          year: m.year ?? 0,
          month: m.month ?? 0,
          income: toCents(m.income ?? 0),
          expense: toCents(m.expense ?? 0),
          remaining: toCents(m.remaining ?? 0),
          accumulated: toCents(m.accumulated ?? 0),
          registeredIncome: toCents(m.registeredIncome ?? 0),
          registeredExpense: toCents(m.registeredExpense ?? 0),
          recurringIncome: toCents(m.recurringIncome ?? 0),
          recurringExpense: toCents(m.recurringExpense ?? 0),
          salary: toCents(m.salary ?? 0),
        })),
        totalRemaining: toCents(r.totalRemaining ?? 0),
      };
    },
    placeholderData: keepPreviousData,
  });
}
