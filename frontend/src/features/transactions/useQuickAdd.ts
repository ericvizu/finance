import { useCallback, useEffect, useRef } from "react";
import { useLocation } from "react-router";
import { setQuick } from "./quickDraftStore";

// O lançamento rápido numa página (Mês ou Lançamentos): atalho N, foco no texto ao voltar de um cadastro
// aberto por ele e a função que abre o painel já com o foco no campo
export function useQuickAdd() {
  const inputRef = useRef<HTMLInputElement>(null);
  const location = useLocation();

  // Abre o lançamento rápido com o foco no texto (o campo só existe depois de abrir)
  const open = useCallback(() => {
    setQuick({ open: true });
    requestAnimationFrame(() => inputRef.current?.focus());
  }, []);

  // Voltando de um cadastro aberto pelo lançamento rápido (ou do aviso "Voltar a ele"): foco no texto
  const focusQuick = (location.state as { focusQuick?: boolean } | null)?.focusQuick === true;
  useEffect(() => {
    if (focusQuick) requestAnimationFrame(() => inputRef.current?.focus());
  }, [focusQuick, location.key]);

  // Atalho N: abre o lançamento rápido, desde que não esteja digitando em outro campo
  useEffect(() => {
    function onKeyDown(e: KeyboardEvent) {
      if (e.key.toLowerCase() !== "n" || e.ctrlKey || e.metaKey || e.altKey) return;
      const target = e.target as HTMLElement | null;
      if (target?.closest("input, textarea, select, [contenteditable=true]")) return;
      e.preventDefault();
      open();
    }
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [open]);

  return { inputRef, open };
}
