import { useState } from "react";
import { Button as AriaButton, ListBox, ListBoxItem, Popover, Select, SelectValue } from "react-aria-components";
import { ArrowRight, Check, ChevronDown } from "lucide-react";
import { formatCents } from "../../lib/money";
import { useSavingsGoals } from "../savings-goals/savingsGoalsApi";
import fieldStyles from "../../components/ui/field.module.css";
import styles from "./SavingsPreview.module.css";

// Cofrinho escolhido para a prévia (fica guardado neste navegador)
const STORAGE_KEY = "finance.month.previewGoal";

// Prévia no card Sobra: quanto um cofrinho teria se a sobra do mês entrasse nele (ou, negativa, saísse dele para
// fechar o mês). Só uma conta: nada é lançado. O que já foi guardado nos cofrinhos este mês já saiu da sobra
// (transferência não é despesa), então é descontado para não contar duas vezes
export function SavingsPreview({ sobra }: { sobra: number }) {
  const goals = useSavingsGoals();
  const [savedId, setSavedId] = useState(() => localStorage.getItem(STORAGE_KEY));
  const list = goals.data ?? [];
  if (list.length === 0) return null;

  // Sem escolha guardada (ou o cofrinho saiu): o que tem mais dinheiro, o mais provável de cobrir o mês
  const goal =
    list.find((g) => g.accountId === savedId) ?? list.reduce((best, g) => (g.balance > best.balance ? g : best));
  const alreadySaved = list.reduce((sum, g) => sum + g.savedThisMonth, 0);
  const toMove = sobra - alreadySaved;
  const after = goal.balance + toMove;

  const explanation =
    (toMove >= 0
      ? `Se os ${formatCents(toMove)} que sobram forem para ${goal.accountName}`
      : `Se os ${formatCents(-toMove)} que faltam saírem de ${goal.accountName}`) +
    (alreadySaved !== 0 ? ` (a sobra menos os ${formatCents(alreadySaved)} já guardados este mês)` : "") +
    ". Só uma prévia: nada é lançado.";

  return (
    <div className={styles.preview} title={explanation} role="group" aria-label={explanation}>
      <Select
        aria-label="Cofrinho da prévia"
        selectedKey={goal.accountId}
        onSelectionChange={(key) => {
          const id = String(key);
          setSavedId(id);
          localStorage.setItem(STORAGE_KEY, id);
        }}
        className={styles.select}
      >
        <AriaButton className={styles.trigger}>
          <SelectValue className={styles.name} />
          {list.length > 1 && <ChevronDown size={12} aria-hidden />}
        </AriaButton>
        <Popover className={fieldStyles.popover} offset={4} placement="bottom start">
          <ListBox className={fieldStyles.listbox} items={list.map((g) => ({ id: g.accountId, name: g.accountName }))}>
            {(item) => (
              <ListBoxItem id={item.id} textValue={item.name} className={fieldStyles.option}>
                {({ isSelected }) => (
                  <>
                    {item.name}
                    {isSelected && <Check size={14} className={fieldStyles.check} aria-hidden />}
                  </>
                )}
              </ListBoxItem>
            )}
          </ListBox>
        </Popover>
      </Select>
      <span className={styles.values}>
        <span className="num">{formatCents(goal.balance)}</span>
        <ArrowRight size={12} aria-hidden className={styles.arrow} />
        <span className={`num ${styles.after} ${after < 0 ? "neg" : ""}`}>{formatCents(after)}</span>
      </span>
    </div>
  );
}
