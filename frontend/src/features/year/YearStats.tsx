import type { ReactNode } from "react";
import { Currency } from "../../components/ui/Currency";
import { monthName } from "../../lib/date";
import { formatCents } from "../../lib/money";
import type { YearlySummary } from "./yearApi";
import styles from "../month/MonthPage.module.css";

interface YearStatsProps {
  summary: YearlySummary | undefined;
  /** Meses que já passaram ou estão em andamento (base das médias) */
  elapsed: number;
}

// Indicadores do ano: entrou, saiu, sobra e o mês mais caro
export function YearStats({ summary, elapsed }: YearStatsProps) {
  const months = (summary?.months ?? []).filter((m) => m.month <= elapsed);
  const average = (cents: number) => (elapsed > 0 ? `média ${formatCents(Math.round(cents / elapsed))} por mês` : "");
  const positive = months.filter((m) => m.remaining > 0).length;
  const priciest = (summary?.months ?? []).reduce<YearlySummary["months"][number] | null>(
    (best, m) => (m.expense > 0 && (!best || m.expense > best.expense) ? m : best),
    null,
  );
  const value = (content: ReactNode) => (summary ? content : "—");

  return (
    <div className={styles.stats}>
      <div className={styles.stat}>
        <div>
          <div className={styles.statLabel}>Entrou no ano</div>
          <div className={`${styles.statValue} num pos`}>{value(<Currency cents={summary?.totalIncome ?? 0} />)}</div>
          <div className={styles.statSub}>{summary && average(summary.totalIncome)}</div>
        </div>
      </div>
      <div className={styles.stat}>
        <div>
          <div className={styles.statLabel}>Saiu no ano</div>
          <div className={`${styles.statValue} num neg`}>{value(<Currency cents={summary?.totalExpense ?? 0} />)}</div>
          <div className={styles.statSub}>{summary && average(summary.totalExpense)}</div>
        </div>
      </div>
      <div className={styles.stat}>
        <div>
          <div className={styles.statLabel}>Sobra no ano</div>
          <div className={`${styles.statValue} num ${(summary?.remaining ?? 0) < 0 ? "neg" : "pos"}`}>
            {value(<Currency cents={summary?.remaining ?? 0} signed />)}
          </div>
          <div className={styles.statSub}>
            {summary && elapsed > 0 && `${positive} de ${elapsed} ${elapsed === 1 ? "mês" : "meses"} no positivo`}
          </div>
        </div>
      </div>
      <div className={styles.stat}>
        <div>
          <div className={styles.statLabel}>Mês mais caro</div>
          <div className={styles.statValue}>{priciest ? monthName(priciest.month) : "—"}</div>
          <div className={`${styles.statSub} num`}>{priciest && `saiu ${formatCents(priciest.expense)}`}</div>
        </div>
      </div>
    </div>
  );
}
