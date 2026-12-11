import { useMutation, useQuery, useQueryClient, type QueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

export interface RecurringTransfer {
  id: string;
  description: string;
  /** Centavos; null quando leva o valor de uma receita fixa */
  amount: number | null;
  recurringIncomeId: string | null;
  recurringIncomeDescription: string | null;
  /** Centavos: o valor, ou o que a receita fixa deve trazer no mês */
  estimated: number;
  dayOfMonth: number;
  fromAccountId: string;
  toAccountId: string;
  /** "aaaa-mm-01" */
  startMonth: string;
  /** "aaaa-mm-01"; null = sem fim */
  endMonth: string | null;
  /** Último mês já lançado ("aaaa-mm-01") */
  lastGeneratedMonth: string | null;
  isActive: boolean;
}

export type RecurringTransferInput = Pick<
  RecurringTransfer,
  | "description"
  | "amount"
  | "recurringIncomeId"
  | "dayOfMonth"
  | "fromAccountId"
  | "toAccountId"
  | "startMonth"
  | "endMonth"
>;

type RecurringTransferResponse = components["schemas"]["RecurringTransferResponse"];

const toRecurringTransfer = (r: RecurringTransferResponse): RecurringTransfer => ({
  id: r.id ?? "",
  description: r.description ?? "",
  amount: r.amount == null ? null : toCents(r.amount),
  recurringIncomeId: r.recurringIncomeId ?? null,
  recurringIncomeDescription: r.recurringIncomeDescription ?? null,
  estimated: toCents(r.estimatedAmount ?? 0),
  dayOfMonth: r.dayOfMonth ?? 1,
  fromAccountId: r.fromAccountId ?? "",
  toAccountId: r.toAccountId ?? "",
  startMonth: r.startMonth ?? "",
  endMonth: r.endMonth ?? null,
  lastGeneratedMonth: r.lastGeneratedMonth ?? null,
  isActive: r.isActive ?? false,
});

// Um valor fixo ou a receita fixa de onde vem o valor: nunca os dois
const toBody = (input: RecurringTransferInput) => ({
  description: input.description.trim(),
  amount: input.recurringIncomeId || input.amount === null ? null : fromCents(input.amount),
  recurringIncomeId: input.recurringIncomeId,
  dayOfMonth: input.dayOfMonth,
  fromAccountId: input.fromAccountId,
  toAccountId: input.toAccountId,
  startMonth: input.startMonth,
  endMonth: input.endMonth,
});

const keys = { all: ["recurringTransfers"] as const };

export function useRecurringTransfers() {
  return useQuery({
    queryKey: keys.all,
    queryFn: async () => (await unwrap(api.GET("/api/RecurringTransfer"))).map(toRecurringTransfer),
  });
}

export function useSaveRecurringTransfer() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: RecurringTransferInput }) => {
      const body = toBody(input);
      const saved = id
        ? await unwrap(api.PUT("/api/RecurringTransfer/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/RecurringTransfer", { body }));
      // Um mês que já começou é lançado na hora (o mesmo que acontece ao abrir o app)
      await generateRecurringTransfers().catch(() => undefined);
      return toRecurringTransfer(saved);
    },
    onSuccess: () => refreshGenerated(queryClient),
  });
}

export function useDeleteRecurringTransfer() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/RecurringTransfer/{id}", { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

// Lança o que falta até o mês atual (as receitas fixas antes, porque uma transferência pode levar o valor de uma).
// Rodar de novo não cria nada
export async function generateRecurringTransfers() {
  return unwrap(api.POST("/api/RecurringTransfer/generate"));
}

// O que foi lançado aparece nos lançamentos e nos saldos sem recarregar a página
function refreshGenerated(queryClient: QueryClient) {
  return Promise.all([
    queryClient.invalidateQueries({ queryKey: keys.all }),
    queryClient.invalidateQueries({ queryKey: ["transactions"] }),
    queryClient.invalidateQueries({ queryKey: ["summary"] }),
    queryClient.invalidateQueries({ queryKey: ["accounts"] }),
  ]);
}
