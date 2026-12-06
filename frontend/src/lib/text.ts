// Texto comparável em buscas: sem acentos, minúsculo e com espaços simples ("Pão  de Queijo" = "pao de queijo")
export function normalizeSearch(text: string): string {
  return text
    .normalize("NFD")
    .replace(/\p{Diacritic}/gu, "")
    .toLowerCase()
    .replace(/\s+/g, " ")
    .trim();
}
