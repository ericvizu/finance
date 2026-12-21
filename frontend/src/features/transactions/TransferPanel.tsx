import { useState, type FormEvent } from "react";
import { Copy } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { PanelActions, PanelNote, SidePanel } from "../../components/ui/SidePanel";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatDateTime, todayIso } from "../../lib/date";
import { lineKey, useDeleteTransactions } from "./transactionsApi";
import { useSaveTransfer, useTransfer, type Transfer } from "./transfersApi";
import styles from "./TransactionPanel.module.css";

const MAX_DESCRIPTION = 255;
const OUTSIDE_APP = "Fora do app";

interface TransferPanelProps {
  /** Contas que podem entrar numa transferência (com uma pessoa de um lado, é o acerto com ela) */
  accountOptions: ComboOption[];
  /** Fora da tabela não dá para escolher vários: o painel avisa */
  multiSelectNote: boolean;
  onClose: () => void;
  /** Escolhe a linha da transferência salva (ex.: depois de criar ou duplicar) */
  onSelect: (key: string) => void;
}

// Nova transferência: de uma conta para outra, com a data de hoje
export function NewTransferPanel(props: TransferPanelProps) {
  return (
    <SidePanel title="Nova transferência" badge="criando" onClose={props.onClose}>
      <TransferForm {...props} />
    </SidePanel>
  );
}

// Uma transferência escolhida na lista: carrega a completa e mostra o formulário
export function TransferEditPanel({ id, ...props }: TransferPanelProps & { id: string }) {
  const transfer = useTransfer(id);
  return (
    <SidePanel title="Editar transferência" badge="editando" onClose={props.onClose}>
      {transfer.isPending ? (
        <LoadingState />
      ) : transfer.isError ? (
        <ErrorState message={errorMessage(transfer.error)} onRetry={() => transfer.refetch()} />
      ) : (
        <TransferForm key={id} transfer={transfer.data} {...props} />
      )}
    </SidePanel>
  );
}

function TransferForm({
  transfer,
  accountOptions,
  multiSelectNote,
  onClose,
  onSelect,
}: TransferPanelProps & { transfer?: Transfer }) {
  // "Fora do app" (o outro lado do dinheiro que entra ou sai de um cofrinho) não está na lista de contas: entra
  // como opção só na transferência que já a usa
  const listed = new Set(accountOptions.map((o) => o.id));
  const options = [
    ...accountOptions,
    ...[transfer?.fromAccountId, transfer?.toAccountId]
      .filter((id): id is string => !!id && !listed.has(id))
      .map((id) => ({ id, name: OUTSIDE_APP })),
  ];
  const [description, setDescription] = useState(transfer?.description ?? "");
  const [amount, setAmount] = useState<number | null>(transfer?.amount ?? null);
  const [fromAccountId, setFromAccountId] = useState<string | null>(transfer?.fromAccountId ?? null);
  const [toAccountId, setToAccountId] = useState<string | null>(transfer?.toAccountId ?? null);
  const [date, setDate] = useState<string | null>(transfer?.date ?? todayIso());
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const save = useSaveTransfer();
  const remove = useDeleteTransactions();

  const errors = {
    amount: amount ? undefined : "Informe o valor.",
    from: fromAccountId ? undefined : "Escolha de onde sai.",
    to: !toAccountId ? "Escolha para onde vai." : toAccountId === fromAccountId ? "Escolha outra conta." : undefined,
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

  const input = () => ({
    fromAccountId: fromAccountId!,
    toAccountId: toAccountId!,
    amount: amount!,
    description,
    date: date!,
  });

  function send(id: string | undefined, values: ReturnType<typeof input>, after: (saved: Transfer) => void) {
    setSubmitted(true);
    remove.reset();
    if (hasErrors) return;
    save.mutate({ id, input: values }, { onSuccess: after });
  }

  function submit(e: FormEvent) {
    e.preventDefault();
    send(transfer?.id, input(), (saved) => {
      if (transfer) {
        setNotice("Salvo.");
        setSubmitted(false);
      } else onSelect(lineKey("Transfer", saved.id));
    });
  }

  // Cópia com a data de hoje (ex.: o mesmo valor guardado todo mês)
  const duplicate = () =>
    send(undefined, { ...input(), date: todayIso() }, (copy) => onSelect(lineKey("Transfer", copy.id)));

  return (
    <form onSubmit={submit} noValidate className={styles.form}>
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
          label="De"
          options={options}
          value={fromAccountId}
          onChange={edit(setFromAccountId)}
          placeholder="Conta de onde sai…"
          isRequired
          errorMessage={submitted ? errors.from : undefined}
        />
        <ComboBox
          label="Para"
          options={options}
          value={toAccountId}
          onChange={edit(setToAccountId)}
          placeholder="Conta para onde vai…"
          isRequired
          errorMessage={submitted ? errors.to : undefined}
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
      <PanelNote>Muda o saldo das duas contas, mas não entra nas receitas e despesas do mês.</PanelNote>

      {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
      <PanelActions>
        <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
          {transfer ? "Salvar alterações" : "Transferir"}
        </Button>
        {transfer && (
          <>
            <Button size="sm" onPress={duplicate} isDisabled={save.isPending}>
              <Copy size={14} aria-hidden />
              Duplicar
            </Button>
            <ConfirmDelete
              question="Excluir esta transferência?"
              isPending={remove.isPending}
              onConfirm={() => {
                save.reset();
                const key = lineKey("Transfer", transfer.id);
                remove.mutate([{ type: "Transfer", id: transfer.id, key }], {
                  onSuccess: (result) => {
                    if (result.failed.length === 0) onClose();
                  },
                });
              }}
            />
          </>
        )}
        {notice && !save.isPending && (
          <span className={styles.saved} role="status">
            {notice}
          </span>
        )}
      </PanelActions>
      {remove.data && remove.data.failed.length > 0 && (
        <InlineError>{errorMessage(remove.data.firstError)}</InlineError>
      )}
      {multiSelectNote && transfer && (
        <PanelNote>Para selecionar vários lançamentos, use a visualização em tabela.</PanelNote>
      )}
      {transfer && <div className={styles.meta}>Criado em {formatDateTime(transfer.createdAt)}</div>}
    </form>
  );
}
