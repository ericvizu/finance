import { useEffect, useRef } from "react";
import { useMutation, useQuery, useQueryClient, type QueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

export interface RecurringExpense {
  id: string;
  description: string;
  /** Centavos: o valor padrão de cada mês */
  amount: number;
  dayOfMonth: number;
  accountId: string;
  categoryId: string | null;
  /** "aaaa-mm-01" */
  startMonth: string;
  /** "aaaa-mm-01"; null = sem fim */
  endMonth: string | null;
  /** Último mês já lançado ("aaaa-mm-01") */
  lastGeneratedMonth: string | null;
  isActive: boolean;
}

export type RecurringExpenseInput = Pick<
  RecurringExpense,
  "description" | "amount" | "dayOfMonth" | "accountId" | "categoryId" | "startMonth" | "endMonth"
>;

type RecurringExpenseResponse = components["schemas"]["RecurringExpenseResponse"];

const toRecurringExpense = (r: RecurringExpenseResponse): RecurringExpense => ({
  id: r.id ?? "",
  description: r.description ?? "",
  amount: toCents(r.amount ?? 0),
  dayOfMonth: r.dayOfMonth ?? 1,
  accountId: r.accountId ?? "",
  categoryId: r.categoryId ?? null,
  startMonth: r.startMonth ?? "",
  endMonth: r.endMonth ?? null,
  lastGeneratedMonth: r.lastGeneratedMonth ?? null,
  isActive: r.isActive ?? false,
});

const toBody = (input: RecurringExpenseInput) => ({
  description: input.description.trim(),
  amount: fromCents(input.amount),
  dayOfMonth: input.dayOfMonth,
  accountId: input.accountId,
  categoryId: input.categoryId,
  startMonth: input.startMonth,
  endMonth: input.endMonth,
});

const keys = { all: ["recurringExpenses"] as const };

export function useRecurringExpenses() {
  return useQuery({
    queryKey: keys.all,
    queryFn: async () => (await unwrap(api.GET("/api/RecurringExpense"))).map(toRecurringExpense),
  });
}

export function useSaveRecurringExpense() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: RecurringExpenseInput }) => {
      const body = toBody(input);
      const saved = id
        ? await unwrap(api.PUT("/api/RecurringExpense/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/RecurringExpense", { body }));
      // Um mês que já começou é lançado na hora (o mesmo que acontece ao abrir o app)
      await generateRecurringExpenses().catch(() => undefined);
      return toRecurringExpense(saved);
    },
    onSuccess: () => refreshGenerated(queryClient),
  });
}

export function useDeleteRecurringExpense() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/RecurringExpense/{id}", { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

// Lança o que falta até o mês atual (uma despesa por mês, no dia escolhido). Rodar de novo não cria nada
async function generateRecurringExpenses() {
  return unwrap(api.POST("/api/RecurringExpense/generate"));
}

// O que foi lançado aparece no mês, nos lançamentos, nos saldos e nas faturas sem recarregar a página
function refreshGenerated(queryClient: QueryClient) {
  return Promise.all([
    queryClient.invalidateQueries({ queryKey: keys.all }),
    queryClient.invalidateQueries({ queryKey: ["transactions"] }),
    queryClient.invalidateQueries({ queryKey: ["summary"] }),
    queryClient.invalidateQueries({ queryKey: ["accounts"] }),
    queryClient.invalidateQueries({ queryKey: ["invoices"] }),
  ]);
}

// Ao abrir o app (uma vez por sessão do navegador): lança os meses que faltam e atualiza as telas se algo entrou
export function useGenerateRecurringExpensesOnOpen() {
  const queryClient = useQueryClient();
  const started = useRef(false);
  useEffect(() => {
    if (started.current) return;
    started.current = true;
    generateRecurringExpenses()
      .then((result) => {
        if ((result.expensesCreated ?? 0) > 0) return refreshGenerated(queryClient);
      })
      // Sem rede ou API fora do ar: a próxima abertura tenta de novo, e nada se perde
      .catch(() => undefined);
  }, [queryClient]);
}
