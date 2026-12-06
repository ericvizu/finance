import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { ArrowUpDown, ChevronRight } from "lucide-react";
import { Panel } from "../../components/ui/Panel";
import { monthName } from "../../lib/date";
import { formatCents } from "../../lib/money";
import type { YearlySummary } from "./yearApi";
import { loadNewestFirst, saveNewestFirst } from "./yearOrder";
import styles from "./YearTable.module.css";

interface YearTableProps {
  year: number;
  summary: YearlySummary;
  /** Mês em andamento (linha destacada) */
  currentMonth: number | null;
  /** Meses que já passaram ou estão em andamento (base da média) */
  elapsed: number;
}

const BAR_MAX = 48;

const signed = (cents: number) => `${cents > 0 ? "+" : ""}${formatCents(cents)}`;
const tone = (cents: number) => (cents < 0 ? "neg" : cents > 0 ? "pos" : "");

// Zero vira um traço para a tabela não ficar cheia de 0,00
function Money({ cents, className = "" }: { cents: number; className?: string }) {
  return cents === 0 ? (
    <span className={styles.empty}>—</span>
  ) : (
    <span className={className}>{formatCents(cents)}</span>
  );
}

// A tabela do ano, um mês por linha: entrou, quanto saiu de cada conta, saiu e a sobra; clicar abre o mês
export function YearTable({ year, summary, currentMonth, elapsed }: YearTableProps) {
  const navigate = useNavigate();
  const [newestFirst, setNewestFirst] = useState(loadNewestFirst);
  const rows = newestFirst ? [...summary.months].reverse() : summary.months;
  const accounts = summary.accounts;
  const maxLeft = Math.max(...summary.months.map((m) => Math.abs(m.remaining)), 1);
  const href = (month: number) => `/?month=${year}-${String(month).padStart(2, "0")}`;
  const average = (cents: number) => Math.round(cents / elapsed);

  const toggleOrder = () => {
    setNewestFirst(!newestFirst);
    saveNewestFirst(!newestFirst);
  };

  return (
    <Panel
      title="Mês a mês"
      subtitle="clique num mês para abrir"
      actions={
        <button type="button" className={styles.order} onClick={toggleOrder}>
          <ArrowUpDown size={13} />
          {newestFirst ? "Mais recente primeiro" : "Janeiro primeiro"}
        </button>
      }
    >
      <div className={styles.scroll}>
        <table className={`${styles.table} num`}>
          <thead>
            <tr>
              <th>Mês</th>
              <th className={styles.r}>Entrou</th>
              {accounts.map((a) => (
                <th key={a.accountId} className={styles.r}>
                  {a.name}
                </th>
              ))}
              <th className={styles.r}>Saiu</th>
              <th className={styles.r}>Sobra</th>
              <th className={styles.goCol} aria-label="Abrir" />
            </tr>
          </thead>
          <tbody>
            {rows.map((m) => {
              const current = m.month === currentMonth;
              return (
                <tr
                  key={m.month}
                  className={current ? styles.current : undefined}
                  onClick={() => navigate(href(m.month))}
                >
                  <td className={styles.month}>
                    {monthName(m.month)}
                    {current && <span className={styles.badge}>em andamento</span>}
                  </td>
                  <td className={styles.r}>
                    <Money cents={m.income} className="pos" />
                  </td>
                  {accounts.map((a) => (
                    <td key={a.accountId} className={styles.r}>
                      <Money cents={m.byAccount[a.accountId] ?? 0} />
                    </td>
                  ))}
                  <td className={styles.r}>
                    <Money cents={m.expense} className="neg" />
                  </td>
                  <td className={`${styles.r} ${tone(m.remaining)}`}>
                    {m.remaining === 0 ? <span className={styles.empty}>—</span> : signed(m.remaining)}
                    <span
                      className={`${styles.bar} ${m.remaining >= 0 ? styles.barPos : ""}`}
                      style={{ width: Math.round((Math.abs(m.remaining) / maxLeft) * BAR_MAX) }}
                    />
                  </td>
                  <td className={styles.go}>
                    <Link
                      to={href(m.month)}
                      aria-label={`Abrir ${monthName(m.month).toLowerCase()}`}
                      onClick={(e) => e.stopPropagation()}
                    >
                      <ChevronRight size={15} />
                    </Link>
                  </td>
                </tr>
              );
            })}
          </tbody>
          <tfoot>
            <tr>
              <td className={styles.month}>Total</td>
              <td className={`${styles.r} pos`}>{formatCents(summary.totalIncome)}</td>
              {accounts.map((a) => (
                <td key={a.accountId} className={styles.r}>
                  {formatCents(a.expense)}
                </td>
              ))}
              <td className={`${styles.r} neg`}>{formatCents(summary.totalExpense)}</td>
              <td className={`${styles.r} ${tone(summary.remaining)}`}>{signed(summary.remaining)}</td>
              <td />
            </tr>
            {elapsed > 0 && (
              <tr className={styles.avg}>
                <td className={styles.month} title={`Dividido pelos ${elapsed} meses que já passaram`}>
                  Média
                </td>
                <td className={styles.r}>{formatCents(average(summary.totalIncome))}</td>
                {accounts.map((a) => (
                  <td key={a.accountId} className={styles.r}>
                    {formatCents(average(a.expense))}
                  </td>
                ))}
                <td className={styles.r}>{formatCents(average(summary.totalExpense))}</td>
                <td className={styles.r}>{signed(average(summary.remaining))}</td>
                <td />
              </tr>
            )}
          </tfoot>
        </table>
      </div>
    </Panel>
  );
}
