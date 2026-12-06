import { useNavigate } from "react-router";
import { Panel } from "../../components/ui/Panel";
import { monthName } from "../../lib/date";
import { formatCents } from "../../lib/money";
import type { MonthTotals } from "./yearApi";
import styles from "./YearPage.module.css";

interface YearChartProps {
  year: number;
  months: MonthTotals[];
  /** Mês em andamento (barras mais claras) */
  currentMonth: number | null;
  /** Meses que já passaram ou estão em andamento; um mês depois deles, sem movimento, fica sem a sobra */
  elapsed: number;
}

const W = 960;
const BASE = 190;
const PLOT = 160;
const BAR = 22;
const STEP = W / 12;

// Teto "redondo" do gráfico e o passo das linhas de grade (ex.: 3.200 → teto 4.000, linhas a cada 1.000)
function scale(maxCents: number): { top: number; step: number } {
  const max = Math.max(maxCents / 100, 100);
  const magnitude = 10 ** Math.floor(Math.log10(max));
  const step = [1, 2, 5, 10].map((m) => m * magnitude).find((s) => max / s <= 4) ?? magnitude * 10;
  return { top: Math.ceil(max / step) * step, step };
}

const axisLabel = (reais: number) => (reais >= 1000 ? `${String(reais / 1000).replace(".", ",")} mil` : String(reais));

// Entrou × saiu de cada mês, com a sobra embaixo; clicar num mês abre a tela do Mês
export function YearChart({ year, months, currentMonth, elapsed }: YearChartProps) {
  const navigate = useNavigate();
  const { top, step } = scale(Math.max(...months.flatMap((m) => [m.income, m.expense])));
  const height = (cents: number) => (cents / 100 / top) * PLOT;
  const lines = Array.from({ length: Math.round(top / step) }, (_, i) => (i + 1) * step);
  const empty = (m: MonthTotals) => m.month > elapsed && m.income === 0 && m.expense === 0;
  const open = (month: number) => navigate(`/?month=${year}-${String(month).padStart(2, "0")}`);

  return (
    <Panel
      title="Entrou × saiu por mês"
      subtitle={`sobra embaixo de cada mês${currentMonth ? ` · ${monthName(currentMonth).toLowerCase()} em andamento` : ""}`}
    >
      <div className={styles.chart}>
        <svg
          viewBox={`0 0 ${W} 230`}
          role="img"
          aria-label={`Entradas e saídas de ${year} por mês; os valores estão na tabela abaixo`}
        >
          {lines.map((v) => (
            <g key={v}>
              <line x1="0" x2={W} y1={BASE - (v / top) * PLOT} y2={BASE - (v / top) * PLOT} stroke="var(--line)" />
              <text x="0" y={BASE - (v / top) * PLOT - 4}>
                {axisLabel(v)}
              </text>
            </g>
          ))}
          <line x1="0" x2={W} y1={BASE} y2={BASE} stroke="var(--line)" />
          {months.map((m) => {
            const x = (m.month - 1) * STEP + STEP / 2;
            const hi = height(m.income);
            const ho = height(m.expense);
            const current = m.month === currentMonth;
            const name = monthName(m.month);
            return (
              <g key={m.month} className={styles.chartMonth} onClick={() => open(m.month)}>
                <title>
                  {`${name}: entrou ${formatCents(m.income)}, saiu ${formatCents(m.expense)}, sobra ${formatCents(m.remaining)}`}
                </title>
                {/* Área clicável do mês inteiro */}
                <rect x={x - STEP / 2} y={0} width={STEP} height={230} fill="transparent" />
                <rect
                  x={x - BAR - 2}
                  y={BASE - hi}
                  width={BAR}
                  height={hi}
                  rx="4"
                  fill="var(--pos)"
                  opacity={current ? 0.35 : 0.55}
                />
                <rect
                  x={x + 2}
                  y={BASE - ho}
                  width={BAR}
                  height={ho}
                  rx="4"
                  fill="var(--accent)"
                  opacity={current ? 0.45 : 1}
                />
                <text x={x} y={BASE + 16} textAnchor="middle">
                  {name.slice(0, 3).toLowerCase()}
                </text>
                {!empty(m) && (
                  <text
                    x={x}
                    y={BASE + 32}
                    textAnchor="middle"
                    className={styles.chartLeft}
                    style={{ fill: m.remaining < 0 ? "var(--neg)" : m.remaining > 0 ? "var(--pos)" : undefined }}
                  >
                    {`${m.remaining < 0 ? "−" : m.remaining > 0 ? "+" : ""}${Math.round(Math.abs(m.remaining) / 100).toLocaleString("pt-BR")}`}
                  </text>
                )}
              </g>
            );
          })}
        </svg>
        <div className={styles.legend}>
          <span>
            <i style={{ background: "var(--pos)", opacity: 0.55 }} />
            Entrou
          </span>
          <span>
            <i style={{ background: "var(--accent)" }} />
            Saiu
          </span>
        </div>
      </div>
    </Panel>
  );
}
