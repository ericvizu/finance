import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

// Cofrinho: uma conta (Conta ou Dinheiro) marcada para guardar, com ou sem meta. O dinheiro é o saldo da conta, que
// as transferências alimentam
export interface SavingsGoal {
  accountId: string;
  accountName: string;
  /** Centavos; null = sem meta, só guardando */
  targetAmount: number | null;
  /** "aaaa-mm-dd"; null = sem prazo */
  targetDate: string | null;
  /** Centavos: o saldo da conta */
  balance: number;
  /** Centavos: o que falta (0 quando chegou; null sem meta) */
  remaining: number | null;
  /** Percentual (passa de 100 quando sobra; null sem meta) */
  progress: number | null;
  reached: boolean;
  /** Centavos: transferências que entraram − saíram neste mês */
  savedThisMonth: number;
  /** Meses até o prazo, contando este */
  monthsLeft: number | null;
  /** Centavos por mês para chegar no prazo */
  monthlyNeeded: number | null;
}

export interface SavingsGoalInput {
  /** Centavos; null = só guardando (aí o prazo também vai null) */
  targetAmount: number | null;
  targetDate: string | null;
}

type SavingsGoalResponse = components["schemas"]["SavingsGoalResponse"];

const toGoal = (r: SavingsGoalResponse): SavingsGoal => ({
  accountId: r.accountId ?? "",
  accountName: r.accountName ?? "",
  targetAmount: r.targetAmount == null ? null : toCents(r.targetAmount),
  targetDate: r.targetDate ?? null,
  balance: toCents(r.balance ?? 0),
  remaining: r.remaining == null ? null : toCents(r.remaining),
  progress: r.progress ?? null,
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
            body: {
              targetAmount: input.targetAmount == null ? null : fromCents(input.targetAmount),
              targetDate: input.targetDate,
            },
          }),
        ),
      ),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: savingsGoalKeys.all }),
  });
}

// Tira a conta dos cofrinhos: a conta e o dinheiro ficam
export function useDeleteSavingsGoal() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (accountId: string) =>
      unwrap(api.DELETE("/api/SavingsGoal/{accountId}", { params: { path: { accountId } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: savingsGoalKeys.all }),
  });
}

export interface SavingsMovementInput {
  /** Centavos */
  amount: number;
  date: string;
  /** Tirar (true) ou guardar (false) */
  withdraw: boolean;
  /** De onde sai (guardar) ou para onde vai (tirar); null = fora do app, nenhuma outra conta muda */
  otherAccountId: string | null;
}

// Guardar ou tirar: o servidor cria a transferência (com "Fora do app" quando não há outra conta)
export function useMoveSavings() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ accountId, input }: { accountId: string; input: SavingsMovementInput }) =>
      toGoal(
        await unwrap(
          api.POST("/api/SavingsGoal/{accountId}/movement", {
            params: { path: { accountId } },
            body: {
              amount: fromCents(input.amount),
              date: input.date,
              withdraw: input.withdraw,
              otherAccountId: input.otherAccountId,
            },
          }),
        ),
      ),
    // O saldo da outra conta, a lista do mês e o card Sobra mudam junto
    onSettled: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: savingsGoalKeys.all }),
        queryClient.invalidateQueries({ queryKey: ["transactions"] }),
        queryClient.invalidateQueries({ queryKey: ["accounts"] }),
        queryClient.invalidateQueries({ queryKey: ["summary"] }),
      ]),
  });
}
