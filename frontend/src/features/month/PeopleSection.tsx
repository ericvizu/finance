import { useState } from "react";
import { Link } from "react-router";
import { ArrowRight, Check, Copy } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { LoadingState } from "../../components/ui/Feedback";
import { formatCents } from "../../lib/money";
import type { CategoryLookup } from "../transactions/categoryLookup";
import { useTransactions, type TransactionLine } from "../transactions/transactionsApi";
import { AccountRow } from "./AccountsPanel";
import type { PersonBalance } from "./summaryApi";
import styles from "./AccountsPanel.module.css";
import pageStyles from "./MonthPage.module.css";

// Quanto mandar e quanto receber no mês, somando todas as pessoas
export function PeopleStat({ people }: { people: PersonBalance[] }) {
  const send = people.filter((p) => p.balance > 0).reduce((sum, p) => sum + p.balance, 0);
  const receive = people.filter((p) => p.balance < 0).reduce((sum, p) => sum - p.balance, 0);
  const pending = people.filter((p) => p.balance !== 0).length;
  return (
    <div className={pageStyles.stat}>
      <div className={pageStyles.statWide}>
        <div className={pageStyles.statLabel}>Acertos com pessoas</div>
        <div className={pageStyles.pair}>
          <div>
            <small>a enviar</small>
            <span className={`${pageStyles.statValue} num`} style={{ color: "var(--accent)" }}>
              {formatCents(send)}
            </span>
          </div>
          <div>
            <small>a receber</small>
            <span className={`${pageStyles.statValue} num pos`}>{formatCents(receive)}</span>
          </div>
        </div>
        <div className={pageStyles.statSub}>
          {pending === 0 ? "tudo acertado" : `${pending} ${pending === 1 ? "pessoa" : "pessoas"} com pendência`}
        </div>
      </div>
    </div>
  );
}

interface PeopleSectionProps {
  people: PersonBalance[];
  from: string;
  to: string;
  /** "Dezembro de 2026", para o resumo copiado */
  label: string;
  categories: CategoryLookup;
}

// "Pessoas (acertos)" no painel Por conta: o pix do mês de cada pessoa, abrindo no que entrou na conta
export function PeopleSection({ people, from, to, label, categories }: PeopleSectionProps) {
  const [open, setOpen] = useState<ReadonlySet<string>>(new Set());
  const toggle = (id: string) =>
    setOpen((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });

  return (
    <>
      <div className={styles.group}>Pessoas (acertos)</div>
      {people.map((person) => (
        <AccountRow
          key={person.accountId}
          name={person.name}
          badge="Pessoa"
          value={<BalanceText balance={person.balance} />}
          note={
            person.paidForYou || person.youPaid
              ? `pagou ${formatCents(person.paidForYou)} por você · você pagou ${formatCents(person.youPaid)}`
              : "nada no mês"
          }
          open={open.has(person.accountId)}
          onToggle={() => toggle(person.accountId)}
        >
          <PersonDetails person={person} from={from} to={to} label={label} categories={categories} />
        </AccountRow>
      ))}
    </>
  );
}

function BalanceText({ balance }: { balance: number }) {
  if (balance > 0)
    return (
      <span className="num" style={{ color: "var(--accent)" }}>
        enviar {formatCents(balance)}
      </span>
    );
  if (balance < 0) return <span className="num pos">receber {formatCents(-balance)}</span>;
  return <span className="muted">acertado</span>;
}

// Texto da linha: a descrição, ou a categoria quando não tem
const lineText = (line: TransactionLine, categories: CategoryLookup) =>
  line.description || categories.get(line.categoryId)?.name || line.categoryName || "Sem descrição";

// O que ela pagou por você (+) e o que você pagou por ela (−) no mês, e o resumo para mandar no WhatsApp
function PersonDetails({
  person,
  from,
  to,
  label,
  categories,
}: {
  person: PersonBalance;
  from: string;
  to: string;
  label: string;
  categories: CategoryLookup;
}) {
  const transactions = useTransactions({ from, to, type: null, accountId: person.accountId, categoryId: null }, 1, 100);
  const [copied, setCopied] = useState(false);
  if (transactions.isPending) return <LoadingState />;
  // Do mais antigo para o mais novo, como se conta a história do mês
  const lines = [...(transactions.data?.lines ?? [])].reverse();
  const signed = (line: TransactionLine) => `${line.type === "Expense" ? "+" : "−"}${formatCents(line.amount)}`;
  const totalLabel = person.balance >= 0 ? "A enviar" : "A receber";

  function copy() {
    const text = [
      `${person.name} — ${label.toLowerCase()}`,
      ...lines.map((l) => `${signed(l)} ${lineText(l, categories)}`),
      `${totalLabel}: ${formatCents(Math.abs(person.balance))}`,
    ].join("\n");
    navigator.clipboard.writeText(text).then(() => {
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    });
  }

  if (lines.length === 0) return <p className={styles.empty}>Nada com {person.name} neste mês.</p>;
  return (
    <>
      {lines.map((line) => (
        <div key={line.key} className={styles.line}>
          <span>{lineText(line, categories)}</span>
          <span className={`num ${line.type === "Income" ? "pos" : ""}`}>{signed(line)}</span>
        </div>
      ))}
      <div className={`${styles.line} ${styles.total}`}>
        <span>{totalLabel}</span>
        <span className="num">{formatCents(Math.abs(person.balance))}</span>
      </div>
      <div className={styles.settle}>
        <Button size="sm" onPress={copy}>
          {copied ? <Check size={14} aria-hidden /> : <Copy size={14} aria-hidden />}
          {copied ? "Copiado" : "Copiar resumo"}
        </Button>
        <Link to={`/transactions?from=${from}&to=${to}&account=${person.accountId}`} className={styles.more}>
          ver lançamentos <ArrowRight size={12} aria-hidden />
        </Link>
      </div>
    </>
  );
}
