import { normalizeSearch } from "../../lib/text";

export interface ComboOption {
  id: string;
  name: string;
  /** Grupo mostrado à direita (ex.: "Comida" para Mercado, "Cartão" para uma conta) */
  group?: string;
  /** Cor do grupo, se houver */
  color?: string | null;
  /** É o próprio grupo (categoria de cima): a bolinha dele é um pouco maior que a das subcategorias */
  isParent?: boolean;
  aliases?: readonly string[];
}

export interface ComboMatch {
  option: ComboOption;
  /** Apelido que achou a opção, quando o nome em si não bate com o que foi digitado */
  alias?: string;
}

// Busca do combobox: nome contém, apelido começa com, ou grupo contém o texto (sem acento, sem caixa).
// Ordem: nome ou apelido exatos, nome começando, apelido começando, nome contendo e, por fim, só o grupo.
export function searchOptions(options: readonly ComboOption[], query: string): ComboMatch[] {
  const q = normalizeSearch(query);
  if (!q) return options.map((option) => ({ option }));

  const ranked: { match: ComboMatch; rank: number }[] = [];
  for (const option of options) {
    const name = normalizeSearch(option.name);
    const aliases = (option.aliases ?? []).map((raw) => ({ raw, value: normalizeSearch(raw) }));
    const exactAlias = aliases.find((a) => a.value === q);
    const prefixAlias = aliases.find((a) => a.value.startsWith(q));

    let rank: number | null = null;
    let alias: string | undefined;
    if (name === q) rank = 0;
    else if (exactAlias) [rank, alias] = [0, exactAlias.raw];
    else if (name.startsWith(q)) rank = 1;
    else if (prefixAlias) [rank, alias] = [2, prefixAlias.raw];
    else if (name.includes(q)) rank = 3;
    else if (option.group && normalizeSearch(option.group).includes(q)) rank = 4;

    if (rank !== null) {
      ranked.push({ match: { option, alias: alias && !name.includes(q) ? alias : undefined }, rank });
    }
  }
  return ranked.sort((a, b) => a.rank - b.rank).map((r) => r.match);
}

// Opção cujo nome ou apelido é exatamente o texto (ex.: "pdq" → Pão de queijo)
export function findExact(options: readonly ComboOption[], text: string): ComboOption | undefined {
  const q = normalizeSearch(text);
  if (!q) return undefined;
  return (
    options.find((o) => normalizeSearch(o.name) === q) ??
    options.find((o) => o.aliases?.some((a) => normalizeSearch(a) === q))
  );
}

// Nome de grupo digitado por inteiro (ex.: "Comida") só filtra; não oferece "Criar"
export function isGroupName(options: readonly ComboOption[], text: string): boolean {
  const q = normalizeSearch(text);
  return options.some((o) => o.group !== undefined && normalizeSearch(o.group) === q);
}

// Categoria sugerida por uma descrição: a opção cujo nome ou apelido aparece na descrição como palavra (ou palavras)
// inteira, ex.: "Spotify" → Streaming (apelido "spotify"), "aluguel mãe" → Aluguel. Vale o trecho mais longo que bate;
// no empate, uma subcategoria (com grupo) antes de um grupo. Nada com menos de 3 letras, para não sugerir à toa.
export function suggestOption(options: readonly ComboOption[], description: string): ComboOption | null {
  const text = ` ${normalizeSearch(description)
    .replace(/[^a-z0-9]+/g, " ")
    .trim()} `;
  if (text.trim().length < 3) return null;
  let best: { option: ComboOption; size: number } | null = null;
  for (const option of options) {
    for (const raw of [option.name, ...(option.aliases ?? [])]) {
      const candidate = normalizeSearch(raw)
        .replace(/[^a-z0-9]+/g, " ")
        .trim();
      if (candidate.length < 3 || !text.includes(` ${candidate} `)) continue;
      const size = candidate.length + (option.group ? 0.5 : 0);
      if (!best || size > best.size) best = { option, size };
    }
  }
  return best?.option ?? null;
}
