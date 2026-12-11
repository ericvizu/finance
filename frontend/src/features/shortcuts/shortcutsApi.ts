import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";
import type { EntryType } from "../transactions/transactionsApi";

// Atalho: um lançamento pronto que se repete (Coca no Picpay, 8,75). Um clique preenche o lançamento rápido
export interface Shortcut {
  id: string;
  name: string;
  type: EntryType;
  accountId: string;
  categoryId: string | null;
  tagId: string | null;
  /** Centavos; null = digitado a cada vez (ex.: Uber) */
  amount: number | null;
  description: string;
}

export type ShortcutInput = Omit<Shortcut, "id">;

// A mesma regra da API (ShortcutService.MaxShortcuts)
export const MAX_SHORTCUTS = 12;

type ShortcutResponse = components["schemas"]["ShortcutResponse"];

const toShortcut = (r: ShortcutResponse): Shortcut => ({
  id: r.id ?? "",
  name: r.name ?? "",
  type: r.type ?? "Expense",
  accountId: r.accountId ?? "",
  categoryId: r.categoryId ?? null,
  tagId: r.tagId ?? null,
  amount: r.amount == null ? null : toCents(r.amount),
  description: r.description ?? "",
});

const keys = { all: ["shortcuts"] as const };

export function useShortcuts() {
  return useQuery({
    queryKey: keys.all,
    queryFn: async () => (await unwrap(api.GET("/api/Shortcut"))).map(toShortcut),
  });
}

export function useSaveShortcut() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: ShortcutInput }) => {
      const body = {
        name: input.name.trim(),
        type: input.type,
        accountId: input.accountId,
        categoryId: input.categoryId,
        // Marcador é só de despesa
        tagId: input.type === "Expense" ? input.tagId : null,
        amount: input.amount === null ? null : fromCents(input.amount),
        description: input.description.trim(),
      };
      const saved = id
        ? await unwrap(api.PUT("/api/Shortcut/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/Shortcut", { body }));
      return toShortcut(saved);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

export function useDeleteShortcut() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/Shortcut/{id}", { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

// Nova ordem: a lista com todos os atalhos. A tela já mostra a ordem nova antes da resposta
export function useReorderShortcuts() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (ordered: Shortcut[]) =>
      (await unwrap(api.PUT("/api/Shortcut/order", { body: { ids: ordered.map((s) => s.id) } }))).map(toShortcut),
    onMutate: (ordered) => queryClient.setQueryData(keys.all, ordered),
    onSettled: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}
