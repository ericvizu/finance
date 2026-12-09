import { useState } from "react";
import { formatCents } from "../../lib/money";
import type { CategoryLookup } from "../transactions/categoryLookup";
import { PersonStatement } from "../people/PersonStatement";
import { BalanceText } from "../people/BalanceText";
import { AccountRow } from "./AccountsPanel";
import type { PersonBalance } from "./summaryApi";
import styles from "./AccountsPanel.module.css";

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
          value={<BalanceText balance={person.pending} />}
          note={
            person.paidForYou || person.youPaid
              ? `pagou ${formatCents(person.paidForYou)} por você · você pagou ${formatCents(person.youPaid)}`
              : "nada no mês"
          }
          open={open.has(person.accountId)}
          onToggle={() => toggle(person.accountId)}
        >
          <PersonStatement person={person} from={from} to={to} label={label} categories={categories} />
        </AccountRow>
      ))}
    </>
  );
}
