import { Currency } from "../../components/ui/Currency";
import type { ReactNode } from "react";
import { formatCents } from "../../lib/money";
import { Ring } from "./Ring";
import { SavingsPreview } from "./SavingsPreview";
import type { MonthlySummary } from "./summaryApi";
import styles from "./MonthPage.module.css";

interface MonthStatsProps {
  summary: MonthlySummary | undefined;
  /** Quantas despesas no mês (para o "Saiu") */
  expenseCount: number | undefined;
  /** Mês atual: mostra a prévia do cofrinho com a sobra (nos outros meses a conta não faz sentido) */
  showSavingsPreview?: boolean;
  /** Cartões a mais no fim da linha (ex.: acertos com pessoas) */
  children?: ReactNode;
}

const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`;

// Indicadores do mês: o que entrou, o que saiu e a sobra
export function MonthStats({ summary, expenseCount, showSavingsPreview, children }: MonthStatsProps) {
  const income = summary?.totalIncome ?? 0;
  const expense = summary?.totalExpense ?? 0;
  const remaining = summary?.remaining ?? 0;
  const spent = income > 0 ? expense / income : null;
  // As maiores receitas dão nome ao "Entrou" (ex.: "Salário · Adicional")
  const incomeNames = (summary?.incomeCategories ?? [])
    .slice(0, 2)
    .map((c) => c.name ?? "Sem categoria")
    .join(" · ");
  const value = (cents: number) => (summary ? <Currency cents={cents} /> : "—");

  return (
    <div className={styles.stats}>
      <div className={styles.stat}>
        <div>
          <div className={styles.statLabel}>Entrou</div>
          <div className={`${styles.statValue} num pos`}>{value(income)}</div>
          <div className={styles.statSub}>{summary && (incomeNames || "nada entrou ainda")}</div>
        </div>
      </div>
      <div className={styles.stat}>
        <div>
          <div className={styles.statLabel}>Saiu</div>
          <div className={`${styles.statValue} num neg`}>{value(expense)}</div>
          <div className={styles.statSub}>
            {expenseCount !== undefined && plural(expenseCount, "despesa", "despesas")}
            {summary && summary.peopleDeduction > 0 && ` · ${formatCents(summary.peopleDeduction)} abatidos de pessoas`}
          </div>
        </div>
      </div>
      <div className={styles.stat}>
        {spent !== null && <Ring ratio={spent} />}
        <div>
          <div className={styles.statLabel}>Sobra</div>
          <div className={`${styles.statValue} num ${remaining < 0 ? "neg" : ""}`}>
            {summary ? <Currency cents={remaining} signed /> : "—"}
          </div>
          <div className={styles.statSub}>
            {spent !== null
              ? `gastou ${(spent * 100).toFixed(1).replace(".", ",")}% do que entrou`
              : summary && "sem receitas no mês"}
          </div>
          {summary && showSavingsPreview && <SavingsPreview sobra={remaining} />}
        </div>
      </div>
      {children}
    </div>
  );
}
