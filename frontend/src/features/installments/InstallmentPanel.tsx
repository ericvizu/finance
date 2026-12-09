import { useState, type FormEvent } from "react";
import { clearFormDraft, loadFormDraft, useFormDraft } from "../../lib/formDraft";
import { useCreateCategory } from "../transactions/formCreate";
import { Button } from "../../components/ui/Button";
import { useCategorySuggestion } from "../transactions/categorySuggestion";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { Select } from "../../components/ui/Select";
import { PanelActions, PanelNote, SidePanel } from "../../components/ui/SidePanel";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatDate, toIsoDate, todayIso } from "../../lib/date";
import { formatCents } from "../../lib/money";
import type { CategoryLookup } from "../transactions/categoryLookup";
import {
  splitInstallments,
  useDeleteInstallment,
  useInstallment,
  useSaveInstallment,
  type Installment,
} from "./installmentsApi";
import styles from "./InstallmentPanel.module.css";

const MAX_DESCRIPTION = 255;
// Rascunho da compra nova (sessionStorage): sobrevive a ir criar uma categoria e voltar
export const INSTALLMENT_DRAFT = "installment";

interface Draft {
  description: string;
  total: number | null;
  count: number;
  categoryId: string | null;
  accountId: string | null;
  date: string | null;
}
// A lista vai até 12x; "Outro" deixa digitar até 72 (financiamentos, celular em 24x…)
const COUNTS = Array.from({ length: 11 }, (_, i) => i + 2);
const MAX_COUNT = 72;
const OTHER = "other";

// Data da última parcela: a mesma data, count − 1 meses depois (dia 31 cai no último dia dos meses curtos)
function lastDate(first: string, count: number): string {
  const [y, m, d] = first.split("-").map(Number);
  const months = m - 1 + count - 1;
  const year = y + Math.floor(months / 12);
  const month = (months % 12) + 1;
  return toIsoDate(year, month, Math.min(d, new Date(year, month, 0).getDate()));
}

export interface InstallmentPanelProps {
  accountOptions: ComboOption[];
  categories: CategoryLookup;
  onClose: () => void;
  /** Depois de criar ou salvar (as parcelas são refeitas, com ids novos) */
  onSaved: (installment: Installment) => void;
  onDeleted: () => void;
}

// Nova compra parcelada, com a data de hoje
export function NewInstallmentPanel(props: InstallmentPanelProps) {
  // Fechar desiste da compra: o rascunho vai junto
  const close = () => {
    clearFormDraft(INSTALLMENT_DRAFT);
    props.onClose();
  };
  return (
    <SidePanel title="Compra parcelada" badge="criando" onClose={close}>
      <InstallmentForm {...props} />
    </SidePanel>
  );
}

// Uma compra que já existe (aberta pela página de parcelados ou por uma das parcelas na lista)
export function InstallmentEditPanel({
  id,
  number,
  ...props
}: InstallmentPanelProps & { id: string; /** Parcela escolhida na lista */ number?: number }) {
  const installment = useInstallment(id);
  return (
    <SidePanel
      title="Compra parcelada"
      badge={number && installment.data ? `parcela ${number} de ${installment.data.count}` : "editando"}
      onClose={props.onClose}
    >
      {installment.isPending ? (
        <LoadingState />
      ) : installment.isError ? (
        <ErrorState message={errorMessage(installment.error)} onRetry={() => installment.refetch()} />
      ) : (
        <InstallmentForm key={installment.data.id} installment={installment.data} number={number} {...props} />
      )}
    </SidePanel>
  );
}

function InstallmentForm({
  installment,
  number,
  accountOptions,
  categories,
  onSaved,
  onDeleted,
}: InstallmentPanelProps & { installment?: Installment; number?: number }) {
  const draftKey = installment ? null : INSTALLMENT_DRAFT;
  const [draft] = useState(() => (draftKey ? loadFormDraft<Draft>(draftKey) : null));
  const createCategory = useCreateCategory(draftKey, "compra parcelada", "Expense");
  const [description, setDescription] = useState(installment?.description ?? draft?.description ?? "");
  const [total, setTotal] = useState<number | null>(installment?.totalAmount ?? draft?.total ?? null);
  const [count, setCount] = useState(installment?.count ?? draft?.count ?? 2);
  // "Outro": o número digitado (texto, para aceitar o campo vazio enquanto digita)
  const [otherCount, setOtherCount] = useState<string | null>(() => (count > 12 ? String(count) : null));
  const [categoryId, setCategoryId] = useState<string | null>(installment?.categoryId ?? draft?.categoryId ?? null);
  const suggestion = useCategorySuggestion(categories.options("Expense"), categoryId, setCategoryId);
  const [accountId, setAccountId] = useState<string | null>(installment?.accountId ?? draft?.accountId ?? null);
  const [date, setDate] = useState<string | null>(installment?.firstDate ?? draft?.date ?? todayIso());
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  useFormDraft<Draft>(draftKey, { description, total, count, categoryId, accountId, date });
  const save = useSaveInstallment();
  const remove = useDeleteInstallment();

  const split = total ? splitInstallments(total, count) : null;
  const countOptions = [
    ...COUNTS.map((n) => ({
      value: String(n),
      label: total ? `${n}x de ${formatCents(splitInstallments(total, n).each)}` : `${n}x`,
    })),
    { value: OTHER, label: "Outro…" },
  ];
  const otherError =
    otherCount === null
      ? undefined
      : !/^\d+$/.test(otherCount) || Number(otherCount) < 2 || Number(otherCount) > MAX_COUNT
        ? `Um número inteiro de 2 a ${MAX_COUNT}.`
        : undefined;

  const errors = {
    total: !total ? "Informe o valor total." : total < count ? "Pelo menos um centavo por parcela." : undefined,
    count: otherError,
    account: accountId ? undefined : "Escolha a conta ou o cartão.",
    date: datePending ? "Data inválida." : date ? undefined : "Informe a data da compra.",
    description: description.trim().length > MAX_DESCRIPTION ? `Até ${MAX_DESCRIPTION} caracteres.` : undefined,
  };

  const edit =
    <T,>(setter: (value: T) => void) =>
    (value: T) => {
      setter(value);
      setNotice(null);
    };

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    remove.reset();
    if (Object.values(errors).some(Boolean)) return;
    save.mutate(
      {
        id: installment?.id,
        input: { accountId: accountId!, categoryId, totalAmount: total!, count, firstDate: date!, description },
      },
      {
        onSuccess: (saved) => {
          if (draftKey) clearFormDraft(draftKey);
          setNotice("Salvo.");
          setSubmitted(false);
          onSaved(saved);
        },
      },
    );
  }

  return (
    <form onSubmit={submit} noValidate className={styles.form}>
      {installment && (
        <dl className={styles.summary}>
          <dt>Parcela atual</dt>
          <dd className="num">
            {installment.currentNumber === 0
              ? "ainda não começou"
              : installment.currentNumber === installment.count
                ? "terminou"
                : `${installment.currentNumber} de ${installment.count}`}
          </dd>
          <dt>Pago até hoje</dt>
          <dd className="num">{formatCents(installment.paid)}</dd>
          <dt>Falta</dt>
          <dd className="num">
            <b>{formatCents(installment.remaining)}</b>
          </dd>
        </dl>
      )}
      <FormGrid>
        <TextField
          label="Descrição"
          value={description}
          onChange={edit((text: string) => {
            setDescription(text);
            suggestion.describe(text);
          })}
          autoFocus={!installment}
          errorMessage={submitted ? errors.description : undefined}
        />
        <MoneyField
          label="Valor total"
          value={total}
          onChange={edit(setTotal)}
          isRequired
          errorMessage={submitted ? errors.total : undefined}
        />
        <Select
          label="Parcelas"
          options={countOptions}
          value={otherCount !== null ? OTHER : String(count)}
          onChange={(value) => {
            if (!value) return;
            setNotice(null);
            if (value === OTHER) setOtherCount(count > 12 ? String(count) : "");
            else {
              setOtherCount(null);
              setCount(Number(value));
            }
          }}
          description={
            otherCount === null && split && split.total !== total
              ? `Total pago: ${formatCents(split.total)} (parcelas arredondadas).`
              : undefined
          }
        />
        {otherCount !== null && (
          <TextField
            label="Quantas"
            value={otherCount}
            onChange={(text) => {
              const digits = text.replace(/\D/g, "").slice(0, 2);
              setNotice(null);
              setOtherCount(digits);
              if (digits && Number(digits) >= 2 && Number(digits) <= MAX_COUNT) setCount(Number(digits));
            }}
            inputMode="numeric"
            placeholder={`até ${MAX_COUNT}`}
            autoFocus
            description={
              !otherError && split
                ? `${count}x de ${formatCents(split.each)}${split.total !== total ? ` (total pago ${formatCents(split.total)})` : ""}`
                : undefined
            }
            errorMessage={submitted || (otherCount !== "" && otherError) ? otherError : undefined}
          />
        )}
        <ComboBox
          label="Categoria"
          options={categories.options("Expense")}
          value={categoryId}
          onChange={edit(setCategoryId)}
          placeholder="Buscar categoria ou grupo…"
          description={suggestion.note}
          onCreate={createCategory}
        />
        <ComboBox
          label="Conta"
          options={accountOptions}
          value={accountId}
          onChange={edit(setAccountId)}
          placeholder="Cartão ou conta…"
          isRequired
          errorMessage={submitted ? errors.account : undefined}
        />
        <DateField
          label="Data da compra"
          value={date}
          onChange={edit(setDate)}
          onPendingChange={setDatePending}
          isRequired
          errorMessage={submitted ? errors.date : undefined}
        />
      </FormGrid>
      <PanelNote>
        {date && !datePending
          ? `A primeira parcela cai em ${formatDate(date)} e as outras uma por mês, até ${formatDate(lastDate(date, count))}: no cartão, cada uma entra na fatura seguinte.`
          : "A primeira parcela cai na data da compra e as outras uma por mês."}
        {installment && " Salvar refaz todas as parcelas."}
      </PanelNote>

      {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
      <PanelActions>
        <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
          {installment ? "Salvar alterações" : "Lançar parcelas"}
        </Button>
        {installment && (
          <ConfirmDelete
            question={`Excluir a compra e as ${installment.count} parcelas?`}
            isPending={remove.isPending}
            onConfirm={() => {
              save.reset();
              remove.mutate(installment.id, { onSuccess: onDeleted });
            }}
          />
        )}
        {notice && !save.isPending && (
          <span className={styles.saved} role="status">
            {notice}
          </span>
        )}
      </PanelActions>
      {remove.isError && <InlineError>{errorMessage(remove.error)}</InlineError>}

      {installment && (
        <ol className={styles.items} aria-label="Parcelas">
          {installment.installments.map((item) => (
            <li
              key={item.expenseId}
              data-current={item.number === number || undefined}
              data-done={item.number <= installment.currentNumber || undefined}
            >
              <span className="num">
                {item.number} de {installment.count}
              </span>
              <span className="num muted">{formatDate(item.date)}</span>
              <span className="num">{formatCents(item.amount)}</span>
            </li>
          ))}
        </ol>
      )}
    </form>
  );
}
