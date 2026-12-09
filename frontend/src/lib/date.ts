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

const MONTHS = [
  "janeiro",
  "fevereiro",
  "março",
  "abril",
  "maio",
  "junho",
  "julho",
  "agosto",
  "setembro",
  "outubro",
  "novembro",
  "dezembro",
];
const WEEKDAYS = ["Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado"];

const capitalize = (text: string) => text.charAt(0).toUpperCase() + text.slice(1);

// 3 → "Março"
export const monthName = (month: number) => capitalize(MONTHS[month - 1]);

// Primeiro e último dia do mês da data: "2026-11-18" → { from: "2026-11-01", to: "2026-11-30" }
export function monthBounds(iso: string): { from: string; to: string } {
  const [y, m] = iso.split("-").map(Number);
  return { from: toIsoDate(y, m, 1), to: toIsoDate(y, m, new Date(y, m, 0).getDate()) };
}

// Mesmo cálculo, andando meses: ("2026-11-01", -1) → outubro inteiro
export function shiftMonth(iso: string, months: number): { from: string; to: string } {
  const [y, m] = iso.split("-").map(Number);
  const date = new Date(y, m - 1 + months, 1);
  return monthBounds(toIsoDate(date.getFullYear(), date.getMonth() + 1, 1));
}

// O período é um mês inteiro?
export function isWholeMonth(from: string, to: string): boolean {
  const bounds = monthBounds(from);
  return bounds.from === from && bounds.to === to;
}

// "Novembro de 2026" para um mês inteiro; "01/11/2026 – 15/11/2026" para o resto
export function periodLabel(from: string, to: string): string {
  if (isWholeMonth(from, to)) {
    const [y, m] = from.split("-").map(Number);
    return `${capitalize(MONTHS[m - 1])} de ${y}`;
  }
  return `${formatDate(from)} – ${formatDate(to)}`;
}

// "2026-11-28", "2026-12-28" → "28/11 a 28/12" (dia e mês, para o período de uma fatura)
export function shortPeriod(from: string, to: string): string {
  const short = (iso: string) => formatDate(iso).slice(0, 5);
  return `${short(from)} a ${short(to)}`;
}

// "2026-11-30" → "Segunda, 30 de novembro"
export function dayLabel(iso: string): string {
  const [y, m, d] = iso.split("-").map(Number);
  return `${WEEKDAYS[new Date(y, m - 1, d).getDay()]}, ${d} de ${MONTHS[m - 1]}`;
}

// "2026-11-30" → "seg"
export function weekdayShort(iso: string): string {
  const [y, m, d] = iso.split("-").map(Number);
  return WEEKDAYS[new Date(y, m - 1, d).getDay()].slice(0, 3).toLowerCase();
}

// Data e hora de um carimbo da API (UTC) no fuso de quem está usando: "30/11/2026 às 14:05"
export function formatDateTime(iso: string | null | undefined): string {
  if (!iso) return "";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "";
  return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()} às ${pad(d.getHours())}:${pad(d.getMinutes())}`;
}
