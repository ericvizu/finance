import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

export interface RecurringIncome {
  id: string;
  description: string;
  /** Centavos; null quando ligada a um salário (o holerite calcula o líquido) */
  amount: number | null;
  /** Centavos: o valor, ou o líquido do salário */
  estimated: number;
  dayOfMonth: number;
  accountId: string;
  categoryId: string | null;
  salaryId: string | null;
  salaryName: string | null;
  /** "aaaa-mm-01" */
  startMonth: string;
  /** "aaaa-mm-01"; null = sem fim */
  endMonth: string | null;
  /** Último mês já lançado ("aaaa-mm-01") */
  lastGeneratedMonth: string | null;
  isActive: boolean;
}

export type RecurringIncomeInput = Pick<
  RecurringIncome,
  "description" | "amount" | "dayOfMonth" | "accountId" | "categoryId" | "salaryId" | "startMonth" | "endMonth"
>;

type RecurringIncomeResponse = components["schemas"]["RecurringIncomeResponse"];

const toRecurringIncome = (r: RecurringIncomeResponse): RecurringIncome => ({
  id: r.id ?? "",
  description: r.description ?? "",
  amount: r.amount == null ? null : toCents(r.amount),
  estimated: toCents(r.estimatedAmount ?? 0),
  dayOfMonth: r.dayOfMonth ?? 1,
  accountId: r.accountId ?? "",
  categoryId: r.categoryId ?? null,
  salaryId: r.salaryId ?? null,
  salaryName: r.salaryName ?? null,
  startMonth: r.startMonth ?? "",
  endMonth: r.endMonth ?? null,
  lastGeneratedMonth: r.lastGeneratedMonth ?? null,
  isActive: r.isActive ?? false,
});

const toBody = (input: RecurringIncomeInput) => ({
  description: input.description.trim(),
  amount: input.salaryId || input.amount === null ? null : fromCents(input.amount),
  dayOfMonth: input.dayOfMonth,
  accountId: input.accountId,
  categoryId: input.categoryId,
  salaryId: input.salaryId,
  startMonth: input.startMonth,
  endMonth: input.endMonth,
});

const keys = { all: ["recurringIncomes"] as const };

export function useRecurringIncomes() {
  return useQuery({
    queryKey: keys.all,
    queryFn: async () => (await unwrap(api.GET("/api/RecurringIncome"))).map(toRecurringIncome),
  });
}

export function useSaveRecurringIncome() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: RecurringIncomeInput }) => {
      const body = toBody(input);
      const saved = id
        ? await unwrap(api.PUT("/api/RecurringIncome/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/RecurringIncome", { body }));
      return toRecurringIncome(saved);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

export function useDeleteRecurringIncome() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/RecurringIncome/{id}", { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}
