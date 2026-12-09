import { useLocation, useNavigate } from "react-router";
import type { EntryType } from "./transactionsApi";

// "Criar “nome”" no campo Categoria de um formulário com rascunho: abre o cadastro de categorias já preenchido e,
// ao salvar (ou cancelar), volta para a mesma tela, que reabre o formulário com a categoria nova escolhida.
// target null (edição de algo que já existe): sem o "Criar".
export function useCreateCategory(target: string | null, origin: string, type: EntryType) {
  const navigate = useNavigate();
  const location = useLocation();
  if (!target) return undefined;
  return (name: string) =>
    navigate("/categories", {
      state: { quickCreate: { name, type, returnTo: location.pathname + location.search, target, origin } },
    });
}
