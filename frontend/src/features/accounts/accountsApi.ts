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
  /** Para onde mandar o pix (usada nas pessoas) */
  pixKey: string | null;
}

export interface AccountInput {
  name: string;
  type: AccountType;
  /** Centavos */
  initialBalance: number;
  /** undefined mantém a atual; vazio tira */
  pixKey?: string;
}

// Limite e datas de um cartão de crédito. O vencimento é fixo; o fechamento é só uma estimativa
// ("fecha N dias antes do vencimento"), porque o banco muda a data
export interface CreditCard {
  accountId: string;
  /** Centavos */
  creditLimit: number;
  dueDay: number;
  closingDaysBeforeDue: number;
  /** Os dias do fechamento contam só os úteis (sem fins de semana e feriados bancários) */
  closingInBusinessDays: boolean;
  /** Fatura aberta hoje (onde cai uma compra de hoje): fechamento e vencimento estimados */
  estimatedClosingDate: string;
  estimatedDueDate: string;
}

export type CreditCardInput = Pick<
  CreditCard,
  "creditLimit" | "dueDay" | "closingDaysBeforeDue" | "closingInBusinessDays"
>;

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
  // A conta escondida do app (o outro lado do dinheiro de fora): nunca vem na lista
  External: "Fora do app",
};

export const accountTypeLabel = (type: AccountType) => TYPE_LABELS[type];

type AccountResponse = components["schemas"]["AccountResponse"];

const toAccount = (r: AccountResponse): Account => ({
  id: r.id ?? "",
  name: r.name ?? "",
  type: r.type ?? "Bank",
  initialBalance: toCents(r.initialBalance ?? 0),
  pixKey: r.pixKey ?? null,
});

const keys = {
  all: ["accounts"] as const,
  balance: (id: string) => ["accounts", id, "balance"] as const,
  // Dentro de "accounts": salvar ou excluir uma conta já atualiza os cartões
  creditCards: ["accounts", "credit-cards"] as const,
};

type CreditCardResponse = components["schemas"]["CreditCardResponse"];

const toCreditCard = (r: CreditCardResponse): CreditCard => ({
  accountId: r.accountId ?? "",
  creditLimit: toCents(r.creditLimit ?? 0),
  dueDay: r.dueDay ?? 1,
  closingDaysBeforeDue: r.closingDaysBeforeDue ?? 1,
  closingInBusinessDays: r.closingInBusinessDays ?? false,
  estimatedClosingDate: r.estimatedClosingDate ?? "",
  estimatedDueDate: r.estimatedDueDate ?? "",
});

// Cartões com limite e datas cadastrados, pelo id da conta
export function useCreditCards() {
  return useQuery({
    queryKey: keys.creditCards,
    queryFn: async (): Promise<Record<string, CreditCard>> => {
      const cards = (await unwrap(api.GET("/api/CreditCard"))).map(toCreditCard);
      return Object.fromEntries(cards.map((c) => [c.accountId, c]));
    },
  });
}

export function useAccounts() {
  return useQuery({
    queryKey: keys.all,
    queryFn: async () => (await unwrap(api.GET("/api/Account"))).map(toAccount),
  });
}

export interface AccountBalance {
  /** Centavos: saldo inicial + receitas − despesas ± transferências, só até hoje */
  balance: number;
  /** Centavos: quanto o saldo ainda muda com o que tem data depois de hoje (parcelas futuras: negativo) */
  upcoming: number;
}

// Saldo atual de cada conta; undefined enquanto carrega
export function useAccountBalances(ids: string[]): Record<string, AccountBalance | undefined> {
  return useQueries({
    queries: ids.map((id) => ({
      queryKey: keys.balance(id),
      queryFn: async () => {
        const result = await unwrap(api.GET("/api/Account/{id}/balance", { params: { path: { id } } }));
        return { balance: toCents(result.balance ?? 0), upcoming: toCents(result.upcoming ?? 0) };
      },
    })),
    combine: (results) => Object.fromEntries(ids.map((id, i) => [id, results[i].data])),
  });
}

export function useSaveAccount() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      id,
      input,
      card,
      hadCard,
    }: {
      id?: string;
      input: AccountInput;
      /** Limite e datas do cartão: null tira os que existiam */
      card?: CreditCardInput | null;
      /** A conta já tinha limite e datas salvos */
      hadCard?: boolean;
    }) => {
      // Deixar de ser cartão (ou esvaziar os campos) tira os dados do cartão antes: a API não troca o tipo com eles
      if (id && hadCard && (input.type !== "CreditCard" || !card)) {
        await unwrap(api.DELETE("/api/CreditCard/{accountId}", { params: { path: { accountId: id } } }));
      }
      const body = {
        name: input.name.trim(),
        type: input.type,
        initialBalance: fromCents(input.initialBalance),
        pixKey: input.pixKey?.trim(),
      };
      const saved = toAccount(
        id
          ? await unwrap(api.PUT("/api/Account/{id}", { params: { path: { id } }, body }))
          : await unwrap(api.POST("/api/Account", { body })),
      );
      if (input.type === "CreditCard" && card) {
        await unwrap(
          api.PUT("/api/CreditCard/{accountId}", {
            params: { path: { accountId: saved.id } },
            body: { ...card, creditLimit: fromCents(card.creditLimit) },
          }),
        );
      }
      return saved;
    },
    // O prefixo "accounts" também invalida os saldos e os cartões; os resumos (Mês, Ano, Pessoas) mostram o nome
    // da conta. onSettled: a conta pode ter sido salva mesmo se os dados do cartão falharem depois
    onSettled: () => {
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
