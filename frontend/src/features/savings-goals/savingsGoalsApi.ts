import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

// Cofrinho: a meta de uma conta (Conta ou Dinheiro). O dinheiro é o saldo da conta, que as transferências alimentam
export interface SavingsGoal {
  accountId: string;
  accountName: string;
  /** Centavos */
  targetAmount: number;
  /** "aaaa-mm-dd"; null = sem prazo */
  targetDate: string | null;
  /** Centavos: o saldo da conta */
  balance: number;
  /** Centavos: o que falta (0 quando chegou) */
  remaining: number;
  /** Percentual (passa de 100 quando sobra) */
  progress: number;
  reached: boolean;
  /** Centavos: transferências que entraram − saíram neste mês */
  savedThisMonth: number;
  /** Meses até o prazo, contando este */
  monthsLeft: number | null;
  /** Centavos por mês para chegar no prazo */
  monthlyNeeded: number | null;
}

export interface SavingsGoalInput {
  /** Centavos */
  targetAmount: number;
  targetDate: string | null;
}

type SavingsGoalResponse = components["schemas"]["SavingsGoalResponse"];

const toGoal = (r: SavingsGoalResponse): SavingsGoal => ({
  accountId: r.accountId ?? "",
  accountName: r.accountName ?? "",
  targetAmount: toCents(r.targetAmount ?? 0),
  targetDate: r.targetDate ?? null,
  balance: toCents(r.balance ?? 0),
  remaining: toCents(r.remaining ?? 0),
  progress: r.progress ?? 0,
  reached: r.reached ?? false,
  savedThisMonth: toCents(r.savedThisMonth ?? 0),
  monthsLeft: r.monthsLeft ?? null,
  monthlyNeeded: r.monthlyNeeded == null ? null : toCents(r.monthlyNeeded),
});

export const savingsGoalKeys = { all: ["savingsGoals"] as const };

export function useSavingsGoals() {
  return useQuery({
    queryKey: savingsGoalKeys.all,
    queryFn: async () => (await unwrap(api.GET("/api/SavingsGoal"))).map(toGoal),
  });
}

export function useSaveSavingsGoal() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ accountId, input }: { accountId: string; input: SavingsGoalInput }) =>
      toGoal(
        await unwrap(
          api.PUT("/api/SavingsGoal/{accountId}", {
            params: { path: { accountId } },
            body: { targetAmount: fromCents(input.targetAmount), targetDate: input.targetDate },
          }),
        ),
      ),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: savingsGoalKeys.all }),
  });
}

// Tira só a meta: a conta e o dinheiro ficam
export function useDeleteSavingsGoal() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (accountId: string) =>
      unwrap(api.DELETE("/api/SavingsGoal/{accountId}", { params: { path: { accountId } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: savingsGoalKeys.all }),
  });
}
