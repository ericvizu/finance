import { useSearchParams } from "react-router";
import { todayIso } from "../../lib/date";

// Ano da tela na URL (/year?year=2025); sem ele (ou inválido), o ano atual.
// elapsed = meses que já passaram ou estão em andamento (12 num ano passado, 0 num ano futuro): as médias
// e o "meses no positivo" contam só esses
export function useYearParam() {
  const [params, setParams] = useSearchParams();
  const today = todayIso();
  const thisYear = Number(today.slice(0, 4));
  const thisMonth = Number(today.slice(5, 7));
  const raw = Number(params.get("year"));
  const year = Number.isInteger(raw) && raw >= 2000 && raw <= 2100 ? raw : thisYear;
  const elapsed = year < thisYear ? 12 : year > thisYear ? 0 : thisMonth;
  /** Mês em andamento (só no ano atual) */
  const currentMonth = year === thisYear ? thisMonth : null;

  const go = (next: number) => setParams(next === thisYear ? {} : { year: String(next) });
  return {
    year,
    elapsed,
    currentMonth,
    isCurrent: year === thisYear,
    shift: (delta: number) => go(year + delta),
    goToCurrent: () => go(thisYear),
  };
}
