import { useState, type FormEvent } from "react";
import { Undo2 } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { PanelActions, PanelNote, SidePanel } from "../../components/ui/SidePanel";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatDateTime, todayIso } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { lineKey, useDeleteTransactions } from "./transactionsApi";
import { useRefund, useSaveRefund, type Refund } from "./refundsApi";
import styles from "./TransactionPanel.module.css";

const MAX_DESCRIPTION = 255;

interface RefundPanelProps {
  accountOptions: ComboOption[];
  /** Fora da tabela não dá para escolher vários: o painel avisa */
  multiSelectNote: boolean;
  onClose: () => void;
}

// Um estorno escolhido na lista: valor, conta, data e descrição; a categoria é a da despesa
export function RefundEditPanel({ id, ...props }: RefundPanelProps & { id: string }) {
  const refund = useRefund(id);
  return (
    <SidePanel title="Editar estorno" badge="editando" onClose={props.onClose}>
      {refund.isPending ? (
        <LoadingState />
      ) : refund.isError ? (
        <ErrorState message={errorMessage(refund.error)} onRetry={() => refund.refetch()} />
      ) : (
        <RefundForm key={id} refund={refund.data} {...props} />
      )}
    </SidePanel>
  );
}

function RefundForm({ refund, accountOptions, multiSelectNote, onClose }: RefundPanelProps & { refund: Refund }) {
  const [amount, setAmount] = useState<number | null>(refund.amount);
  const [accountId, setAccountId] = useState<string | null>(refund.accountId);
  const [date, setDate] = useState<string | null>(refund.date);
  const [description, setDescription] = useState(refund.description);
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const save = useSaveRefund();
  const remove = useDeleteTransactions();
  // O máximo deste estorno: o que falta mais o que ele já devolve
  const max = (save.data?.remaining ?? refund.remaining) + (save.data?.amount ?? refund.amount);

  const errors = {
    amount: !amount ? "Informe o valor." : amount > max ? `No máximo ${formatCents(max)}.` : undefined,
    account: accountId ? undefined : "Escolha a conta.",
    date: datePending ? "Data inválida." : date ? undefined : "Informe a data.",
    description: description.trim().length > MAX_DESCRIPTION ? `Até ${MAX_DESCRIPTION} caracteres.` : undefined,
  };
  const hasErrors = Object.values(errors).some(Boolean);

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
    if (hasErrors) return;
    save.mutate(
      { id: refund.id, input: { amount: amount!, accountId: accountId!, date: date!, description } },
      {
        onSuccess: (saved) => {
          setDescription(saved.description);
          setNotice("Salvo.");
          setSubmitted(false);
        },
      },
    );
  }

  return (
    <form onSubmit={submit} noValidate className={styles.form}>
      <PanelNote>
        Estorno de <b>{refund.expenseDescription || "despesa sem descrição"}</b> ({formatCents(refund.expenseAmount)}
        ). Não conta como receita: abate a despesa no resumo do mês, na categoria dela.
      </PanelNote>
      <FormGrid>
        <TextField
          label="Descrição"
          value={description}
          onChange={edit(setDescription)}
          errorMessage={submitted ? errors.description : undefined}
        />
        <MoneyField
          label="Valor"
          value={amount}
          onChange={edit(setAmount)}
          isRequired
          errorMessage={submitted ? errors.amount : undefined}
        />
        <ComboBox
          label="Conta"
          options={accountOptions}
          value={accountId}
          onChange={edit(setAccountId)}
          placeholder="Onde o dinheiro voltou"
          isRequired
          errorMessage={submitted ? errors.account : undefined}
        />
        <DateField
          label="Data"
          value={date}
          onChange={edit(setDate)}
          onPendingChange={setDatePending}
          isRequired
          errorMessage={submitted ? errors.date : undefined}
        />
      </FormGrid>
      {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
      <PanelActions>
        <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
          Salvar alterações
        </Button>
        <ConfirmDelete
          question="Excluir este estorno?"
          isPending={remove.isPending}
          onConfirm={() => {
            save.reset();
            remove.mutate(
              [
                {
                  type: "Income",
                  id: refund.id,
                  key: lineKey("Income", refund.id),
                  refundOfExpenseId: refund.expenseId,
                },
              ],
              {
                onSuccess: (result) => {
                  if (result.failed.length === 0) onClose();
                },
              },
            );
          }}
        />
        {notice && !save.isPending && (
          <span className={styles.saved} role="status">
            {notice}
          </span>
        )}
      </PanelActions>
      {remove.data && remove.data.failed.length > 0 && (
        <InlineError>{errorMessage(remove.data.firstError)}</InlineError>
      )}
      {multiSelectNote && <PanelNote>Para selecionar vários lançamentos, use a visualização em tabela.</PanelNote>}
      <div className={styles.meta}>Criado em {formatDateTime(refund.createdAt)}</div>
    </form>
  );
}

// No painel da despesa: quanto já voltou e o botão de estornar (o que falta, hoje, na conta da despesa)
export function RefundSection({
  expense,
  accountOptions,
}: {
  expense: { id: string; amount: number; accountId: string; refundedAmount: number };
  accountOptions: ComboOption[];
}) {
  const remaining = expense.amount - expense.refundedAmount;
  const [open, setOpen] = useState(false);
  const [amount, setAmount] = useState<number | null>(remaining);
  const [accountId, setAccountId] = useState<string | null>(expense.accountId);
  const [date, setDate] = useState<string | null>(todayIso());
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const save = useSaveRefund();

  const errors = {
    amount: !amount ? "Informe o valor." : amount > remaining ? `No máximo ${formatCents(remaining)}.` : undefined,
    account: accountId ? undefined : "Escolha a conta.",
    date: datePending ? "Data inválida." : date ? undefined : "Informe a data.",
  };

  function create() {
    setSubmitted(true);
    if (Object.values(errors).some(Boolean)) return;
    save.mutate(
      { expenseId: expense.id, input: { amount: amount!, accountId: accountId!, date: date!, description: "" } },
      {
        onSuccess: () => {
          setOpen(false);
          setSubmitted(false);
        },
      },
    );
  }

  const refunded =
    expense.refundedAmount > 0 ? (
      <PanelNote>
        {remaining <= 0
          ? `Estornada por inteiro (${formatCents(expense.refundedAmount)}).`
          : `Estornado: ${formatCents(expense.refundedAmount)} de ${formatCents(expense.amount)}.`}{" "}
        Os estornos aparecem na lista como receitas ligadas a esta despesa.
      </PanelNote>
    ) : null;

  if (remaining <= 0) return refunded;
  if (!open) {
    return (
      <>
        {refunded}
        {save.isSuccess && (
          <span className={styles.saved} role="status">
            Estorno registrado.
          </span>
        )}
        <div>
          <Button
            size="sm"
            onPress={() => {
              setAmount(remaining);
              setDate(todayIso());
              setAccountId(expense.accountId);
              save.reset();
              setOpen(true);
            }}
          >
            <Undo2 size={14} aria-hidden />
            Estornar
          </Button>
        </div>
      </>
    );
  }
  return (
    <section aria-label="Estornar" className={styles.form}>
      {refunded}
      <FormGrid>
        <MoneyField
          label="Valor do estorno"
          value={amount}
          onChange={setAmount}
          isRequired
          errorMessage={submitted ? errors.amount : undefined}
        />
        <ComboBox
          label="Voltou para"
          options={accountOptions}
          value={accountId}
          onChange={setAccountId}
          placeholder="Buscar conta, cartão ou pessoa…"
          isRequired
          errorMessage={submitted ? errors.account : undefined}
        />
        <DateField
          label="Data do estorno"
          value={date}
          onChange={setDate}
          onPendingChange={setDatePending}
          isRequired
          errorMessage={submitted ? errors.date : undefined}
        />
      </FormGrid>
      {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
      <PanelActions>
        <Button size="sm" variant="primary" onPress={create} isPending={save.isPending}>
          Registrar estorno
        </Button>
        <Button size="sm" variant="ghost" onPress={() => setOpen(false)} isDisabled={save.isPending}>
          Cancelar
        </Button>
      </PanelActions>
    </section>
  );
}
