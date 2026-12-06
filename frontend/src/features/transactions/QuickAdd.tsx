import { useRef, useState, type FormEvent, type RefObject } from "react";
import { Button as AriaButton, Input, TextField as AriaTextField } from "react-aria-components";
import { ChevronRight, CornerDownLeft, Search } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { InlineError } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { todayIso } from "../../lib/date";
import type { Account } from "../accounts/accountsApi";
import type { CategoryLookup } from "./categoryLookup";
import { signedText, TYPE_OPTIONS } from "./format";
import { parseQuick } from "./quickParser";
import { useSaveTransaction, type TransactionType } from "./transactionsApi";
import styles from "./QuickAdd.module.css";

const LAST_ACCOUNT_KEY = "finance.quick.lastAccount";

interface Draft {
  type: TransactionType;
  amount: number | null;
  categoryId: string | null;
  accountId: string | null;
  date: string | null;
  description: string;
}

type Field = keyof Draft;

const emptyDraft = (): Draft => ({
  type: "Expense",
  amount: null,
  categoryId: null,
  accountId: localStorage.getItem(LAST_ACCOUNT_KEY),
  date: todayIso(),
  description: "",
});

interface QuickAddProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  accounts: Account[];
  accountOptions: ComboOption[];
  categories: CategoryLookup;
  /** Referência do campo de texto (o atalho N põe o foco nele) */
  inputRef: RefObject<HTMLInputElement | null>;
}

// Lançamento rápido: digita "pdq 7 picpay", confere os campos já preenchidos e salva com Enter.
// O que for mexido à mão nos campos fica como está quando o texto muda.
export function QuickAdd({ open, onOpenChange, accounts, accountOptions, categories, inputRef }: QuickAddProps) {
  const [text, setText] = useState("");
  const [draft, setDraft] = useState<Draft>(emptyDraft);
  const touched = useRef(new Set<Field>());
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [lastSaved, setLastSaved] = useState<string | null>(null);
  const save = useSaveTransaction();

  const category = categories.get(draft.categoryId);
  const accountExists = !draft.accountId || accounts.some((a) => a.id === draft.accountId);

  function changeText(next: string) {
    setText(next);
    setLastSaved(null);
    const parsed = parseQuick(
      next,
      categories.all.map((c) => ({ id: c.id, name: c.name, type: c.type, aliases: c.aliases })),
      accounts,
      todayIso(),
    );
    const base = emptyDraft();
    setDraft((current) => {
      const pick = <K extends Field>(field: K, value: Draft[K]): Draft[K] =>
        touched.current.has(field) ? current[field] : value;
      return {
        type: pick("type", parsed.type ?? base.type),
        amount: pick("amount", parsed.amount),
        categoryId: pick("categoryId", parsed.categoryId),
        accountId: pick("accountId", parsed.accountId ?? base.accountId),
        date: pick("date", parsed.date ?? base.date),
        description: pick("description", parsed.description),
      };
    });
  }

  const edit =
    <K extends Field>(field: K) =>
    (value: Draft[K]) => {
      touched.current.add(field);
      setLastSaved(null);
      setDraft((d) => {
        const next = { ...d, [field]: value };
        // Trocar o tipo tira a categoria do outro tipo
        if (field === "type" && category && category.type !== value) next.categoryId = null;
        return next;
      });
    };

  const errors = {
    amount: draft.amount ? undefined : "Informe o valor.",
    account: draft.accountId && accountExists ? undefined : "Escolha a conta.",
    date: datePending ? "Data inválida." : draft.date ? undefined : "Informe a data.",
    category: category && category.type !== draft.type ? "Essa categoria é do outro tipo." : undefined,
  };
  const hasErrors = Object.values(errors).some(Boolean);

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    if (hasErrors || save.isPending) return;
    const input = {
      type: draft.type,
      accountId: draft.accountId!,
      categoryId: draft.categoryId,
      amount: draft.amount!,
      description: draft.description,
      date: draft.date!,
    };
    save.mutate(
      { input },
      {
        onSuccess: (saved) => {
          localStorage.setItem(LAST_ACCOUNT_KEY, saved.accountId);
          setLastSaved(
            `${saved.description || category?.name || "Lançamento"} ${signedText(saved.type, saved.amount)}`,
          );
          setText("");
          setDraft(emptyDraft());
          touched.current.clear();
          setSubmitted(false);
          inputRef.current?.focus();
        },
      },
    );
  }

  return (
    <section className={styles.panel} data-open={open || undefined}>
      <AriaButton className={styles.header} aria-expanded={open} onPress={() => onOpenChange(!open)}>
        <ChevronRight size={16} className={styles.chevron} aria-hidden />
        Lançamento rápido
        <span className={styles.hint}>
          abrir com <kbd className={styles.kbd}>N</kbd>
        </span>
      </AriaButton>
      {open && (
        <form className={styles.body} onSubmit={submit} noValidate>
          <AriaTextField
            aria-label="Lançamento rápido"
            value={text}
            onChange={changeText}
            className={styles.free}
            onKeyDown={(e) => {
              if (e.key === "Escape") onOpenChange(false);
            }}
          >
            <Search size={16} aria-hidden className={styles.freeIcon} />
            <Input ref={inputRef} className={styles.freeInput} placeholder="ex.: pdq 7 picpay" autoComplete="off" />
          </AriaTextField>
          <p className={styles.group}>Confira e ajuste antes de salvar</p>
          <div className={styles.form}>
            <FormGrid>
              <span className={styles.label}>Tipo</span>
              <span className={styles.control}>
                <SegmentedControl aria-label="Tipo" options={TYPE_OPTIONS} value={draft.type} onChange={edit("type")} />
              </span>
              <MoneyField
                label="Valor"
                value={draft.amount}
                onChange={edit("amount")}
                isRequired
                description="Digite só números: 1537 vira 15,37"
                errorMessage={submitted ? errors.amount : undefined}
              />
              <ComboBox
                label="Categoria"
                options={categories.options(draft.type)}
                value={draft.categoryId}
                onChange={edit("categoryId")}
                placeholder="Buscar categoria ou grupo…"
                errorMessage={submitted ? errors.category : undefined}
              />
              <ComboBox
                label="Conta"
                options={accountOptions}
                value={accountExists ? draft.accountId : null}
                onChange={edit("accountId")}
                placeholder="Buscar conta, cartão ou pessoa…"
                isRequired
                errorMessage={submitted ? errors.account : undefined}
              />
              <DateField
                label="Data"
                value={draft.date}
                onChange={edit("date")}
                onPendingChange={setDatePending}
                isRequired
                errorMessage={submitted ? errors.date : undefined}
              />
              <TextField label="Descrição" value={draft.description} onChange={edit("description")} />
            </FormGrid>
          </div>
          {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
          <div className={styles.actions}>
            <CornerDownLeft size={14} aria-hidden />
            <span>Enter salva · Tab percorre os campos</span>
            {lastSaved && (
              <span role="status" className={styles.saved}>
                Lançado: {lastSaved}
              </span>
            )}
            <span className={styles.spacer} />
            <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
              Salvar
            </Button>
          </div>
        </form>
      )}
    </section>
  );
}
