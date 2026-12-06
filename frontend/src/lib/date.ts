// Datas do app: a API usa "aaaa-mm-dd" (DateOnly); a tela mostra "dd/mm/aaaa"

const pad = (n: number) => String(n).padStart(2, "0");

export function toIsoDate(year: number, month: number, day: number): string {
  return `${year}-${pad(month)}-${pad(day)}`;
}

// Hoje no fuso de quem está usando (não em UTC: à noite o UTC já seria amanhã)
export function todayIso(offsetDays = 0): string {
  const d = new Date();
  d.setDate(d.getDate() + offsetDays);
  return toIsoDate(d.getFullYear(), d.getMonth() + 1, d.getDate());
}

// "2026-03-01" + (-1) → "2026-02-28"
export function addDays(iso: string, days: number): string {
  const [y, m, d] = iso.split("-").map(Number);
  const date = new Date(y, m - 1, d + days);
  return toIsoDate(date.getFullYear(), date.getMonth() + 1, date.getDate());
}

// "2026-03-15" → "15/03/2026"
export function formatDate(iso: string | null | undefined): string {
  if (!iso) return "";
  const [y, m, d] = iso.split("-");
  return `${d}/${m}/${y}`;
}

function isValidDate(year: number, month: number, day: number): boolean {
  if (year < 1900 || year > 2100 || month < 1 || month > 12 || day < 1) return false;
  return day <= new Date(year, month, 0).getDate();
}

// Máscara enquanto digita: "15032026" ou "15/03/2026" viram "15/03/2026"; as barras entram sozinhas e não duplicam.
// Dia ou mês de um dígito seguido de barra ganham o zero ("1/3/" → "01/03/"). Palavras ("hoje", "ontem") passam direto.
export function maskDate(raw: string): string {
  if (/\p{L}/u.test(raw)) return raw.slice(0, 10);
  const parts = raw.split("/");
  const digits = parts
    .map((part, i) => {
      const d = part.replace(/\D/g, "");
      const closed = i < parts.length - 1;
      return closed && i < 2 && d.length === 1 ? `0${d}` : d;
    })
    .join("")
    .slice(0, 8);
  const slash = raw.endsWith("/");
  let out = digits.slice(0, 2);
  if (digits.length > 2 || (digits.length === 2 && slash)) out += `/${digits.slice(2, 4)}`;
  if (digits.length > 4 || (digits.length === 4 && slash)) out += `/${digits.slice(4, 8)}`;
  return out;
}

// Texto completo "dd/mm/aaaa" → ISO; qualquer outra coisa → null
export function parseDate(text: string): string | null {
  const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(text.trim());
  if (!match) return null;
  const [day, month, year] = [Number(match[1]), Number(match[2]), Number(match[3])];
  return isValidDate(year, month, day) ? toIsoDate(year, month, day) : null;
}

// Ao sair do campo, aceita também atalhos: "hoje", "ontem", "15/03" (ano atual) e "15" (mês atual)
export function resolveDate(text: string): string | null {
  const t = text.trim().toLowerCase();
  if (t === "hoje") return todayIso();
  if (t === "ontem") return todayIso(-1);
  const full = parseDate(t);
  if (full) return full;
  const now = new Date();
  const short = /^(\d{1,2})(?:\/(\d{1,2}))?\/?$/.exec(t);
  if (!short) return null;
  const day = Number(short[1]);
  const month = short[2] ? Number(short[2]) : now.getMonth() + 1;
  const year = now.getFullYear();
  return isValidDate(year, month, day) ? toIsoDate(year, month, day) : null;
}

// Mês/ano que o texto já indica (para o calendário abrir no mês digitado)
export function partialMonth(text: string): { year: number; month: number } | null {
  const match = /^\d{2}\/(\d{2})(?:\/(\d{4}))?/.exec(text);
  if (!match) return null;
  const month = Number(match[1]);
  const year = match[2] ? Number(match[2]) : new Date().getFullYear();
  return month >= 1 && month <= 12 && year >= 1900 && year <= 2100 ? { year, month } : null;
}
