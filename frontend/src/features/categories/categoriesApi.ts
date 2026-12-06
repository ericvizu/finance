import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";

export type CategoryType = components["schemas"]["CategoryType"];

export interface Category {
  id: string;
  name: string;
  type: CategoryType;
  /** Grupo da categoria; null nos grupos e nas categorias soltas */
  parentId: string | null;
  color: string | null;
  /** Minúsculos, em ordem alfabética */
  aliases: string[];
}

export interface CategoryInput {
  name: string;
  parentId: string | null;
  color: string | null;
  aliases: string[];
}

// Grupo (categoria de cima) com as subcategorias, na ordem do nome
export interface CategoryGroup {
  category: Category;
  children: Category[];
}

// As mesmas regras da API (AliasNormalizer e ValidAliases)
export const MAX_ALIASES = 10;
export const MAX_ALIAS_LENGTH = 30;
export const normalizeAlias = (alias: string) => alias.trim().replace(/\s+/g, " ").toLowerCase();

// Cores dos grupos (as do mockup)
export const GROUP_COLORS = ["#d1495b", "#e9a23b", "#5b6ee1", "#8e6cc4", "#2a9d8f", "#8d99ae", "#2f8a4c"];

type CategoryResponse = components["schemas"]["CategoryResponse"];

const toCategory = (r: CategoryResponse): Category => ({
  id: r.id ?? "",
  name: r.name ?? "",
  type: r.type ?? "Expense",
  parentId: r.parentId ?? null,
  color: r.color ?? null,
  aliases: r.aliases ?? [],
});

// A API já devolve em ordem de nome; aqui as subcategorias vão para baixo do grupo.
// Uma subcategoria cujo grupo não veio (não deveria acontecer) aparece solta, para não sumir.
export function buildTree(categories: Category[]): CategoryGroup[] {
  const ids = new Set(categories.map((c) => c.id));
  const tops = categories.filter((c) => c.parentId === null || !ids.has(c.parentId));
  return tops.map((category) => ({
    category,
    children: categories.filter((c) => c.parentId === category.id),
  }));
}

const keys = {
  all: ["categories"] as const,
  byType: (type: CategoryType) => ["categories", type] as const,
};

export function useCategories(type: CategoryType) {
  return useQuery({
    queryKey: keys.byType(type),
    queryFn: async () => (await unwrap(api.GET("/api/Category", { params: { query: { type } } }))).map(toCategory),
  });
}

export function useSaveCategory() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, type, input }: { id?: string; type: CategoryType; input: CategoryInput }) => {
      // No PUT grupo e cor são trocados pelo que vai (null tira); os apelidos vão sempre, a lista substitui a anterior
      const body = {
        name: input.name.trim(),
        parentId: input.parentId,
        color: input.color,
        aliases: input.aliases,
      };
      const saved = id
        ? await unwrap(api.PUT("/api/Category/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/Category", { body: { ...body, type } }));
      return toCategory(saved);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

export function useDeleteCategory() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/Category/{id}", { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}
