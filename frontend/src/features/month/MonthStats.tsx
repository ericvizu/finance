import { Link } from "react-router";
import { Currency } from "../../components/ui/Currency";
import { shortPeriod } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { Ring } from "./Ring";
import type { MonthlySummary, PersonBalance } from "./summaryApi";
import styles from "./MonthPage.module.css";

interface MonthStatsProps {
  summary: MonthlySummary | undefined;
  /** Quantas despesas no mês (para o "Saiu") */
  expenseCount: number | undefined;
  /** Acertos com as pessoas no mês */
  people: PersonBalance[] | undefined;
}

const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`;

// Indicadores do mês, na ordem do que mais importa: o restante (a coluna "Restante" da planilha), a fatura do
// mês de cada cartão, o pix a fazer para cada pessoa e, por fim, o que entrou e o que saiu
export function MonthStats({ summary, expenseCount, people }: MonthStatsProps) {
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
  // Cartões com vencimento e fechamento: a fatura do mês (compras − estornos do período)
  const invoices = (summary?.accounts ?? []).filter((a) => a.periodFrom && a.periodTo && a.expense !== 0);
  const settlements = (people ?? []).filter((p) => p.pending !== 0);

  return (
    <div className={styles.stats}>
      <div className={styles.stat}>
        {spent !== null && <Ring ratio={spent} />}
        <div>
          <div className={styles.statLabel}>{remaining < 0 ? "Negativo" : "Restante"}</div>
          <div className={`${styles.statValue} num ${remaining < 0 ? "neg" : ""}`}>
            {summary ? <Currency cents={remaining} signed /> : "—"}
          </div>
          <div className={styles.statSub}>
            {spent !== null
              ? `gastou ${(spent * 100).toFixed(1).replace(".", ",")}% do que entrou`
              : summary && "sem receitas no mês"}
          </div>
        </div>
      </div>
      {invoices.map((card) => (
        <div key={card.accountId} className={styles.stat}>
          <div>
            <div className={styles.statLabel}>Fatura {card.name}</div>
            <div className={`${styles.statValue} num`}>
              <Currency cents={card.expense} />
            </div>
            <div className={styles.statSub}>
              <Link
                to={`/transactions?from=${card.periodFrom}&to=${card.periodTo}&account=${card.accountId}`}
                className={styles.statLink}
              >
                compras de {shortPeriod(card.periodFrom!, card.periodTo!)}
              </Link>
            </div>
          </div>
        </div>
      ))}
      {settlements.map((person) => (
        <div key={person.accountId} className={styles.stat}>
          <div>
            <div className={styles.statLabel}>
              {person.pending > 0 ? `Pix para ${person.name}` : `${person.name} te manda`}
            </div>
            <div className={`${styles.statValue} num ${person.pending < 0 ? "pos" : ""}`}>
              <Currency cents={Math.abs(person.pending)} />
            </div>
            <div className={styles.statSub}>
              {person.carriedOver !== 0 && `inclui ${formatCents(Math.abs(person.carriedOver))} de antes`}
              {person.carriedOver !== 0 && person.pixKey && " · "}
              {person.pixKey && person.pending > 0 && `chave ${person.pixKey}`}
            </div>
          </div>
        </div>
      ))}
      {people && people.length > 0 && settlements.length === 0 && (
        <div className={styles.stat}>
          <div>
            <div className={styles.statLabel}>Acertos com pessoas</div>
            <div className={`${styles.statValue} num`}>
              <Currency cents={0} />
            </div>
            <div className={styles.statSub}>tudo acertado</div>
          </div>
        </div>
      )}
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
    </div>
  );
}
