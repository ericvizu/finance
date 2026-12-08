import { useState } from "react";
import { useNavigate } from "react-router";
import { Panel } from "../../components/ui/Panel";
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { ErrorState, LoadingState } from "../../components/ui/Feedback";
import { errorMessage } from "../../lib/api/errors";
import { monthName } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { useProjection } from "./projectionApi";
import styles from "./YearTable.module.css";

type Range = "6" | "12";

const RANGES = [
  { value: "6", label: "6 meses" },
  { value: "12", label: "12 meses" },
] as const;

const signed = (cents: number) => `${cents > 0 ? "+" : ""}${formatCents(cents)}`;
const tone = (cents: number) => (cents < 0 ? "neg" : cents > 0 ? "pos" : "");

function Money({ cents, className = "" }: { cents: number; className?: string }) {
  return cents === 0 ? (
    <span className={styles.empty}>—</span>
  ) : (
    <span className={className}>{formatCents(cents)}</span>
  );
}

// Os meses depois do atual, como previsão: o que já está lançado neles (parcelas, contas com data futura) mais as
// receitas fixas, as despesas fixas e o salário que ainda vão entrar; clicar abre o mês
export function YearProjection({ year }: { year: number }) {
  const navigate = useNavigate();
  const [range, setRange] = useState<Range>("6");
  const projection = useProjection(Number(range));
  const label = (y: number, m: number) => (y === year ? monthName(m) : `${monthName(m)} ${y}`);

  return (
    <Panel
      title="Próximos meses"
      subtitle="previsão: o que já está lançado mais as receitas e despesas fixas e o salário ainda por vir"
      actions={<SegmentedControl aria-label="Quantos meses" options={RANGES} value={range} onChange={setRange} />}
    >
      {projection.isError ? (
        <ErrorState message={errorMessage(projection.error)} onRetry={() => projection.refetch()} />
      ) : !projection.data ? (
        <LoadingState />
      ) : (
        <div className={styles.scroll}>
          <table className={`${styles.table} num`}>
            <thead>
              <tr>
                <th>Mês</th>
                <th className={styles.r} title="Líquido previsto: bruto menos os descontos do último holerite">
                  Salário
                </th>
                <th className={styles.r} title="Receitas fixas e o que já foi lançado como receita no mês">
                  Outras entradas
                </th>
                <th className={styles.r} title="Parcelas e lançamentos que já estão no mês">
                  Já lançado
                </th>
                <th className={styles.r} title="Despesas fixas que ainda vão ser geradas">
                  Fixas
                </th>
                <th className={styles.r}>Sobra</th>
                <th className={styles.r} title="As sobras somadas desde o primeiro mês da previsão">
                  Acumulado
                </th>
              </tr>
            </thead>
            <tbody>
              {projection.data.months.map((m) => (
                <tr
                  key={`${m.year}-${m.month}`}
                  onClick={() => navigate(`/?month=${m.year}-${String(m.month).padStart(2, "0")}`)}
                >
                  <td className={styles.month}>{label(m.year, m.month)}</td>
                  <td className={styles.r}>
                    <Money cents={m.salary} className="pos" />
                  </td>
                  <td className={styles.r}>
                    <Money cents={m.registeredIncome + m.recurringIncome} className="pos" />
                  </td>
                  <td className={styles.r}>
                    <Money cents={m.registeredExpense} className="neg" />
                  </td>
                  <td className={styles.r}>
                    <Money cents={m.recurringExpense} className="neg" />
                  </td>
                  <td className={`${styles.r} ${tone(m.remaining)}`}>
                    {m.remaining === 0 ? <span className={styles.empty}>—</span> : signed(m.remaining)}
                  </td>
                  <td className={`${styles.r} ${tone(m.accumulated)}`}>{signed(m.accumulated)}</td>
                </tr>
              ))}
            </tbody>
            <tfoot>
              <tr>
                <td className={styles.month}>Total</td>
                <td className={styles.r}>
                  {formatCents(projection.data.months.reduce((sum, m) => sum + m.salary, 0))}
                </td>
                <td className={styles.r}>
                  {formatCents(
                    projection.data.months.reduce((sum, m) => sum + m.registeredIncome + m.recurringIncome, 0),
                  )}
                </td>
                <td className={styles.r}>
                  {formatCents(projection.data.months.reduce((sum, m) => sum + m.registeredExpense, 0))}
                </td>
                <td className={styles.r}>
                  {formatCents(projection.data.months.reduce((sum, m) => sum + m.recurringExpense, 0))}
                </td>
                <td className={`${styles.r} ${tone(projection.data.totalRemaining)}`}>
                  {signed(projection.data.totalRemaining)}
                </td>
                <td />
              </tr>
            </tfoot>
          </table>
        </div>
      )}
    </Panel>
  );
}
