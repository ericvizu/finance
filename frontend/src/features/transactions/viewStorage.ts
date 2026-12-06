// Visualização escolhida na tela Lançamentos (fica guardada neste navegador)
export type TransactionView = "table" | "day" | "timeline";

const STORAGE_KEY = "finance.transactions.view";

export function loadView(): TransactionView {
  const saved = localStorage.getItem(STORAGE_KEY);
  return saved === "day" || saved === "timeline" ? saved : "table";
}

export function saveView(view: TransactionView) {
  localStorage.setItem(STORAGE_KEY, view);
}
