import type { ComboOption } from "../../components/ui/ComboBox";
import { useTags, type Tag } from "./tagsApi";

export interface TagLookup {
  get: (id: string | null | undefined) => Tag | undefined;
  /** Opções do combobox: nome e apelidos (a busca acha pelo apelido também) */
  options: ComboOption[];
  all: Tag[];
}

export function useTagLookup(): TagLookup {
  const tags = useTags();
  const all = tags.data ?? [];
  const byId = new Map(all.map((t) => [t.id, t]));
  return {
    get: (id) => (id ? byId.get(id) : undefined),
    options: all.map((t) => ({ id: t.id, name: t.name, aliases: t.aliases })),
    all,
  };
}
