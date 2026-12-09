import { useState } from "react";
import { suggestOption, type ComboOption } from "../../components/ui/comboSearch";

// Categoria sugerida pela descrição nos formulários (lançamento, parcelado, despesa e receita fixas): enquanto a
// categoria está vazia, ou ainda é a que foi sugerida, digitar a descrição preenche a categoria que bate pelo nome ou
// apelido. Uma categoria escolhida à mão nunca é trocada.
export function useCategorySuggestion(
  options: readonly ComboOption[],
  categoryId: string | null,
  setCategoryId: (id: string | null) => void,
) {
  const [suggested, setSuggested] = useState<string | null>(null);

  function describe(description: string) {
    if (categoryId !== null && categoryId !== suggested) return;
    const next = suggestOption(options, description)?.id ?? null;
    setSuggested(next);
    if (next !== categoryId) setCategoryId(next);
  }

  return {
    /** Chamar quando a descrição muda */
    describe,
    /** Texto de ajuda do campo Categoria quando ela veio da descrição */
    note: suggested !== null && categoryId === suggested ? "Sugerida pela descrição" : undefined,
  };
}
