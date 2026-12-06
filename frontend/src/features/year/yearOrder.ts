// Ordem da tabela "Mês a mês" (fica guardada neste navegador): janeiro primeiro ou o mais recente primeiro
const STORAGE_KEY = "finance.year.order";

export function loadNewestFirst(): boolean {
  return localStorage.getItem(STORAGE_KEY) === "desc";
}

export function saveNewestFirst(newestFirst: boolean) {
  localStorage.setItem(STORAGE_KEY, newestFirst ? "desc" : "asc");
}
