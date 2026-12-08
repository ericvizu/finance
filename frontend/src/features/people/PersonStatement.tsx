import { useState } from "react";
import { Link } from "react-router";
import { ArrowRight, Check, Copy } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { LoadingState } from "../../components/ui/Feedback";
import { formatCents } from "../../lib/money";
import type { CategoryLookup } from "../transactions/categoryLookup";
import {
  useExpenseItems,
  useTransactions,
  type ExpenseItem,
  type TransactionLine,
} from "../transactions/transactionsApi";
import type { PersonBalance } from "../month/summaryApi";
import styles from "./PersonStatement.module.css";

interface PersonStatementProps {
  person: PersonBalance;
  from: string;
  to: string;
  /** "Dezembro de 2026", para o resumo copiado */
  label: string;
  categories: CategoryLookup;
}

// Texto da linha: a descrição, ou a categoria quando não tem
const lineText = (line: TransactionLine, categories: CategoryLookup) =>
  line.description || categories.get(line.categoryId)?.name || line.categoryName || "Sem descrição";

const itemText = (item: ExpenseItem, categories: CategoryLookup) =>
  item.description || categories.get(item.categoryId)?.name || "item";

// O que ela pagou por você (+) e o que você pagou por ela (−) no mês, com os itens das compras mistas; depois o que
// veio de meses anteriores e os pix já registrados (as transferências com ela), o pendente e o resumo para o WhatsApp
export function PersonStatement({ person, from, to, label, categories }: PersonStatementProps) {
  const transactions = useTransactions({ from, to, type: null, accountId: person.accountId, categoryId: null }, 1, 100);
  // Do mais antigo para o mais novo, como se conta a história do mês; os pix entram embaixo, somados
  const lines = [...(transactions.data?.lines ?? [])].filter((l) => l.type !== "Transfer").reverse();
  const items = useExpenseItems(lines);
  const [copied, setCopied] = useState(false);

  if (transactions.isPending) return <LoadingState />;
  const signed = (line: TransactionLine) => `${line.type === "Expense" ? "+" : "−"}${formatCents(line.amount)}`;
  const totalLabel = person.pending > 0 ? "A enviar" : person.pending < 0 ? "A receber" : "Acertado";
  // Do ponto de vista do que você deve a ela: + aumenta, − diminui
  const owed = (cents: number) => `${cents < 0 ? "−" : "+"}${formatCents(Math.abs(cents))}`;
  const extra = [
    ...(person.carriedOver !== 0 || person.settled !== 0 ? [{ text: "Do mês", value: person.balance, sub: true }] : []),
    ...(person.carriedOver !== 0 ? [{ text: "De meses anteriores", value: person.carriedOver, sub: false }] : []),
    ...(person.settled !== 0
      ? [{ text: person.settled > 0 ? "Pix que você enviou" : "Pix que recebeu", value: -person.settled, sub: false }]
      : []),
  ];

  function copy() {
    const text = [
      `${person.name} — ${label.toLowerCase()}`,
      ...lines.map((l) => {
        const parts = items[l.id]?.map((i) => `${itemText(i, categories)} ${formatCents(i.amount)}`);
        return `${signed(l)} ${lineText(l, categories)}${parts?.length ? ` (${parts.join(" + ")})` : ""}`;
      }),
      ...extra.map((e) => `${e.text}: ${owed(e.value)}`),
      `${totalLabel}: ${formatCents(Math.abs(person.pending))}`,
    ].join("\n");
    navigator.clipboard.writeText(text).then(() => {
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    });
  }

  if (lines.length === 0 && extra.length === 0)
    return <p className={styles.empty}>Nada com {person.name} neste mês.</p>;
  return (
    <div className={styles.statement}>
      {lines.map((line) => (
        <div key={line.key}>
          <div className={styles.line}>
            <span>{lineText(line, categories)}</span>
            <span className={`num ${line.type === "Income" ? "pos" : ""}`}>{signed(line)}</span>
          </div>
          {items[line.id]?.map((item) => (
            <div key={item.id} className={`${styles.line} ${styles.item}`}>
              <span>↳ {itemText(item, categories)}</span>
              <span className="num">{formatCents(item.amount)}</span>
            </div>
          ))}
        </div>
      ))}
      {extra.map((e) => (
        <div key={e.text} className={`${styles.line} ${e.sub ? styles.subtotal : ""}`}>
          <span>{e.text}</span>
          <span className="num">{owed(e.value)}</span>
        </div>
      ))}
      <div className={`${styles.line} ${styles.total}`}>
        <span>{totalLabel}</span>
        <span className="num">{formatCents(Math.abs(person.pending))}</span>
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
    </div>
  );
}
