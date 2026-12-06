import { useMutation, useQueries, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

export type AccountType = components["schemas"]["AccountType"];

export interface Account {
  id: string;
  name: string;
  type: AccountType;
  /** Centavos */
  initialBalance: number;
}

export interface AccountInput {
  name: string;
  type: AccountType;
  /** Centavos */
  initialBalance: number;
}

// Tipos que aparecem em Contas; "Person" é cadastrado na tela Pessoas (F15)
export const ACCOUNT_TYPES: { value: Exclude<AccountType, "Person">; label: string }[] = [
  { value: "Bank", label: "Conta" },
  { value: "CreditCard", label: "Cartão de crédito" },
  { value: "Cash", label: "Dinheiro" },
];

const TYPE_LABELS: Record<AccountType, string> = {
  Bank: "Conta",
  CreditCard: "Cartão de crédito",
  Cash: "Dinheiro",
  Person: "Pessoa",
};

export const accountTypeLabel = (type: AccountType) => TYPE_LABELS[type];

type AccountResponse = components["schemas"]["AccountResponse"];

const toAccount = (r: AccountResponse): Account => ({
  id: r.id ?? "",
  name: r.name ?? "",
  type: r.type ?? "Bank",
  initialBalance: toCents(r.initialBalance ?? 0),
});

const keys = {
  all: ["accounts"] as const,
  balance: (id: string) => ["accounts", id, "balance"] as const,
};

export function useAccounts() {
  return useQuery({
    queryKey: keys.all,
    queryFn: async () => (await unwrap(api.GET("/api/Account"))).map(toAccount),
  });
}

// Saldo atual de cada conta (saldo inicial + receitas − despesas), em centavos; undefined enquanto carrega
export function useAccountBalances(ids: string[]): Record<string, number | undefined> {
  return useQueries({
    queries: ids.map((id) => ({
      queryKey: keys.balance(id),
      queryFn: async () => {
        const result = await unwrap(api.GET("/api/Account/{id}/balance", { params: { path: { id } } }));
        return toCents(result.balance ?? 0);
      },
    })),
    combine: (results) => Object.fromEntries(ids.map((id, i) => [id, results[i].data])),
  });
}

export function useSaveAccount() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: AccountInput }) => {
      const body = { name: input.name.trim(), type: input.type, initialBalance: fromCents(input.initialBalance) };
      const saved = id
        ? await unwrap(api.PUT("/api/Account/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/Account", { body }));
      return toAccount(saved);
    },
    // O prefixo "accounts" também invalida os saldos; os resumos (Mês, Ano, Pessoas) mostram o nome da conta
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: keys.all });
      queryClient.invalidateQueries({ queryKey: ["summary"] });
    },
  });
}

export function useDeleteAccount() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/Account/{id}", { params: { path: { id } } })),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: keys.all });
      queryClient.invalidateQueries({ queryKey: ["summary"] });
    },
  });
}
