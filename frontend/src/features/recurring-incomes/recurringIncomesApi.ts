import { useEffect, useRef } from "react";
import { useMutation, useQuery, useQueryClient, type QueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";
import { generateRecurringTransfers } from "../recurring-transfers/recurringTransfersApi";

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
      // Um mês que já começou é lançado na hora (o mesmo que acontece ao abrir o app), e as transferências
      // fixas que esperavam por essa receita vão junto
      await generateRecurringIncomes().catch(() => undefined);
      await generateRecurringTransfers().catch(() => undefined);
      return toRecurringIncome(saved);
    },
    onSuccess: () => refreshGenerated(queryClient),
  });
}

export function useDeleteRecurringIncome() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/RecurringIncome/{id}", { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

// Lança o que falta até o mês atual (receitas no dia; de salário, o holerite do mês). Rodar de novo não cria nada
async function generateRecurringIncomes() {
  return unwrap(api.POST("/api/RecurringIncome/generate"));
}

// O que foi lançado aparece no mês, nos lançamentos, nos saldos e nos holerites sem recarregar a página
function refreshGenerated(queryClient: QueryClient) {
  return Promise.all([
    queryClient.invalidateQueries({ queryKey: keys.all }),
    queryClient.invalidateQueries({ queryKey: ["transactions"] }),
    queryClient.invalidateQueries({ queryKey: ["summary"] }),
    queryClient.invalidateQueries({ queryKey: ["accounts"] }),
    queryClient.invalidateQueries({ queryKey: ["payslips"] }),
    queryClient.invalidateQueries({ queryKey: ["recurringTransfers"] }),
  ]);
}

// Ao abrir o app (uma vez por sessão do navegador): lança os meses que faltam, depois as transferências fixas (que
// podem levar o valor de uma receita do mês), e atualiza as telas se algo entrou
export function useGenerateRecurringIncomesOnOpen() {
  const queryClient = useQueryClient();
  const started = useRef(false);
  useEffect(() => {
    if (started.current) return;
    started.current = true;
    generateRecurringIncomes()
      .then(async (result) => {
        const transfers = await generateRecurringTransfers().catch(() => null);
        const created =
          (result.incomesCreated ?? 0) + (result.payslipsCreated ?? 0) + (transfers?.transfersCreated ?? 0);
        if (created > 0) return refreshGenerated(queryClient);
      })
      // Sem rede ou API fora do ar: a próxima abertura tenta de novo, e nada se perde
      .catch(() => undefined);
  }, [queryClient]);
}
