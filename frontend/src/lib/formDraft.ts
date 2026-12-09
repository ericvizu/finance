import { useEffect } from "react";

// Rascunho de um formulário de criação (despesa fixa, receita fixa, parcelado): o que foi preenchido fica no
// sessionStorage, então ir criar uma categoria (ou trocar de tela) e voltar não perde nada. Some ao salvar, ao fechar
// o painel ou ao fechar a aba.

const PREFIX = "finance.form.";

export function loadFormDraft<T>(key: string): Partial<T> | null {
  try {
    const saved = sessionStorage.getItem(PREFIX + key);
    return saved ? (JSON.parse(saved) as Partial<T>) : null;
  } catch {
    return null;
  }
}

export function clearFormDraft(key: string) {
  sessionStorage.removeItem(PREFIX + key);
}

// Voltando do cadastro: a categoria (ou conta) criada já entra escolhida no rascunho
export function finishFormCreate(key: string, field: string, id: string) {
  const draft = loadFormDraft<Record<string, unknown>>(key) ?? {};
  sessionStorage.setItem(PREFIX + key, JSON.stringify({ ...draft, [field]: id }));
}

// Guarda o formulário a cada mudança; key null (edição de algo que já existe) não guarda
export function useFormDraft<T>(key: string | null, value: T) {
  const json = JSON.stringify(value);
  useEffect(() => {
    if (key) sessionStorage.setItem(PREFIX + key, json);
  }, [key, json]);
}

// Na volta do cadastro, a tela abre de novo o formulário deste rascunho
export function readResumeDraft(state: unknown): string | null {
  const value = (state as { resumeDraft?: unknown } | null)?.resumeDraft;
  return typeof value === "string" ? value : null;
}
