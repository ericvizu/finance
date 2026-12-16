import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";

// Marcador: o que foi comprado (Coca, Monster), à parte da categoria (onde entra no orçamento)
export interface Tag {
  id: string;
  name: string;
  /** Categoria que o lançamento rápido usa quando só o marcador é digitado ("5 coca" vai para Bebidas) */
  defaultCategoryId: string | null;
  /** Minúsculos, em ordem alfabética */
  aliases: string[];
}

export interface TagInput {
  name: string;
  defaultCategoryId: string | null;
  aliases: string[];
}

export interface TagTotal {
  tagId: string;
  amount: number;
  count: number;
  /** Quantidades somadas (3 pães de queijo numa compra contam 3); igual a count quando ninguém escreveu quantidade */
  units: number;
}

type TagResponse = components["schemas"]["TagResponse"];

const toTag = (r: TagResponse): Tag => ({
  id: r.id ?? "",
  name: r.name ?? "",
  defaultCategoryId: r.defaultCategoryId ?? null,
  aliases: r.aliases ?? [],
});

export const tagKeys = {
  all: ["tags"] as const,
  list: ["tags", "list"] as const,
  totals: (from: string, to: string) => ["tags", "totals", from, to] as const,
};

export function useTags() {
  return useQuery({
    queryKey: tagKeys.list,
    queryFn: async () => (await unwrap(api.GET("/api/Tag"))).map(toTag),
  });
}

// Quanto foi para cada marcador no período (os sem gasto no período não vêm)
export function useTagTotals(from: string, to: string) {
  return useQuery({
    queryKey: tagKeys.totals(from, to),
    queryFn: async () =>
      (await unwrap(api.GET("/api/Tag/totals", { params: { query: { from, to } } }))).map(
        (t): TagTotal => ({
          tagId: t.tagId ?? "",
          amount: Number(t.amount ?? 0),
          count: t.count ?? 0,
          units: t.units ?? t.count ?? 0,
        }),
      ),
  });
}

export function useSaveTag() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: TagInput }) => {
      const body = { name: input.name.trim(), aliases: input.aliases, defaultCategoryId: input.defaultCategoryId };
      const saved = id
        ? await unwrap(api.PUT("/api/Tag/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/Tag", { body }));
      return toTag(saved);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: tagKeys.all }),
  });
}

export function useDeleteTag() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/Tag/{id}", { params: { path: { id } } })),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: tagKeys.all });
      queryClient.invalidateQueries({ queryKey: ["transactions"] });
    },
  });
}

// Subcategoria vira marcador: os lançamentos dela vão para a categoria de destino, com o marcador
export function useConvertCategoryToTag() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ categoryId, targetCategoryId, name }: { categoryId: string; targetCategoryId: string; name: string }) =>
      toTag(
        await unwrap(
          api.POST("/api/Tag/from-category/{categoryId}", {
            params: { path: { categoryId } },
            body: { targetCategoryId, name: name.trim() || null },
          }),
        ),
      ),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: tagKeys.all });
      queryClient.invalidateQueries({ queryKey: ["categories"] });
      queryClient.invalidateQueries({ queryKey: ["transactions"] });
      queryClient.invalidateQueries({ queryKey: ["summary"] });
    },
  });
}
