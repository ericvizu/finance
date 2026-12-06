import { useSearchParams } from "react-router";
import { monthBounds, periodLabel, shiftMonth, todayIso } from "../../lib/date";

// Mês da tela na URL (?month=2026-12); sem ele (ou inválido), o mês atual
export function useMonthParam() {
  const [params, setParams] = useSearchParams();
  const raw = params.get("month");
  const valid = raw && /^\d{4}-(0[1-9]|1[0-2])$/.test(raw) ? raw : null;
  const { from, to } = monthBounds(valid ? `${valid}-01` : todayIso());
  const [year, month] = from.split("-").map(Number);
  const current = monthBounds(todayIso()).from === from;

  // Andar meses; voltar ao mês atual tira o parâmetro da URL
  function shift(delta: number) {
    const next = shiftMonth(from, delta).from;
    const isCurrent = monthBounds(todayIso()).from === next;
    setParams(isCurrent ? {} : { month: next.slice(0, 7) });
  }

  return { year, month, from, to, label: periodLabel(from, to), current, shift, goToCurrent: () => setParams({}) };
}
