import { Currency } from "../../components/ui/Currency";
import { useState, type FormEvent } from "react";
import { Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { Panel } from "../../components/ui/Panel";
import { Select } from "../../components/ui/Select";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { monthName, toIsoDate } from "../../lib/date";
import { MonthField } from "../../components/ui/MonthField";
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import { accountTypeLabel, useAccounts } from "../accounts/accountsApi";
import { useRecurringIncomes } from "../recurring-incomes/recurringIncomesApi";
import {
  useDeleteRecurringTransfer,
  useRecurringTransfers,
  useSaveRecurringTransfer,
  type RecurringTransfer,
} from "./recurringTransfersApi";
import styles from "./RecurringTransfersPage.module.css";

const NEW = "new";

// "2027-03-01" → "03/2027"
const monthLabel = (iso: string) => `${iso.slice(5, 7)}/${iso.slice(0, 4)}`;
const period = (r: RecurringTransfer) =>
  r.endMonth ? `${monthLabel(r.startMonth)} – ${monthLabel(r.endMonth)}` : `desde ${monthLabel(r.startMonth)}`;

function currentMonthIso() {
  const today = new Date();
  return toIsoDate(today.getFullYear(), today.getMonth() + 1, 1);
}

// Entra no total do mês: já começou e ainda não acabou
const countsThisMonth = (r: RecurringTransfer, month: string) =>
  r.startMonth <= month && (r.endMonth === null || r.endMonth >= month);

// Transferências fixas: dinheiro que muda de conta todo mês (o salário que cai no Itaú e vai por Pix para o Picpay).
// Não é gasto nem receita: muda só os saldos
export default function RecurringTransfersPage() {
  const recurring = useRecurringTransfers();
  const list = recurring.data ?? [];
  const accounts = useAccounts();
  const [selected, setSelected] = useState<string | null>(null);
  const editing = list.find((r) => r.id === selected);
  const month = currentMonthIso();
  const thisMonth = list.filter((r) => countsThisMonth(r, month));
  const total = thisMonth.reduce((sum, r) => sum + r.estimated, 0);
  const accountName = (id: string) => accounts.data?.find((a) => a.id === id)?.name ?? "";
  const route = (r: RecurringTransfer) => `${accountName(r.fromAccountId)} → ${accountName(r.toAccountId)}`;

  let panel;
  if (selected === NEW) {
    panel = <RecurringTransferPanel key={NEW} onClose={() => setSelected(null)} onSaved={setSelected} />;
  } else if (editing) {
    panel = (
      <RecurringTransferPanel
        key={editing.id}
        recurring={editing}
        onClose={() => setSelected(null)}
        onSaved={() => undefined}
        onDeleted={() => setSelected(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Transferências fixas" idle>
        <PanelNote>
          Cadastre o dinheiro que muda de conta todo mês, como o salário que cai num banco e vai por Pix para outro. Ao
          abrir o app, os meses que faltam são lançados como transferências no dia escolhido. O valor pode ser fixo ou o
          de uma receita fixa (o salário do mês, que acompanha o holerite). Clique numa transferência para editar.
        </PanelNote>
      </SidePanel>
    );
  }

  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Transferências fixas"
        actions={
          <Button variant="primary" onPress={() => setSelected(NEW)}>
            <Plus size={16} aria-hidden />
            Nova transferência fixa
          </Button>
        }
      />
      <SidePanelLayout panel={panel}>
        {recurring.isPending ? (
          <Panel>
            <LoadingState />
          </Panel>
        ) : recurring.isError ? (
          <Panel>
            <ErrorState message={errorMessage(recurring.error)} onRetry={() => recurring.refetch()} />
          </Panel>
        ) : (
          <>
            <Panel
              title="Todo mês"
              subtitle={`${monthName(Number(month.slice(5, 7))).toLowerCase()} de ${month.slice(0, 4)}`}
            >
              <div className={styles.total}>
                <div>
                  <small>Total do mês (previsto)</small>
                  <b className="num">
                    <Currency cents={total} />
                  </b>
                </div>
                <div>
                  <small>Transferências</small>
                  <b className="num">{thisMonth.length}</b>
                </div>
              </div>
            </Panel>
            <Panel title="Cadastradas" subtitle="em ordem de dia do mês">
              <DataTable
                aria-label="Transferências fixas"
                selectionMode="single"
                disallowEmptySelection
                selectedKeys={editing ? [editing.id] : []}
                onSelectionChange={(keys) => {
                  const [id] = keys === "all" ? [] : [...keys];
                  if (id !== undefined) setSelected(String(id));
                }}
              >
                <TableHeader>
                  <Column isRowHeader>Descrição</Column>
                  <Column>Dia</Column>
                  <Column>Período</Column>
                  <Column align="end">Valor</Column>
                </TableHeader>
                <TableBody
                  items={list}
                  dependencies={[accounts.data]}
                  renderEmptyState={() => "Nenhuma transferência fixa ainda. Cadastre em Nova transferência fixa."}
                >
                  {(r) => (
                    <Row id={r.id}>
                      <Cell>
                        <span className={r.isActive ? styles.description : styles.ended}>{r.description}</span>
                        <small className={styles.detail}>{route(r)}</small>
                      </Cell>
                      <Cell numeric>dia {r.dayOfMonth}</Cell>
                      <Cell>
                        {period(r)}
                        {!r.isActive && <small className={styles.detail}>encerrada</small>}
                      </Cell>
                      <Cell numeric align="end">
                        <span className={r.isActive ? undefined : "muted"}>{formatCents(r.estimated)}</span>
                        {r.recurringIncomeId && (
                          <small className={styles.detail}>valor de {r.recurringIncomeDescription}</small>
                        )}
                      </Cell>
                    </Row>
                  )}
                </TableBody>
              </DataTable>
            </Panel>
          </>
        )}
      </SidePanelLayout>
    </>
  );
}

const DAYS = Array.from({ length: 31 }, (_, i) => ({ value: String(i + 1), label: `dia ${i + 1}` }));

type AmountSource = "fixed" | "income";
const SOURCES = [
  { value: "fixed" as const, label: "Valor fixo" },
  { value: "income" as const, label: "O valor de uma receita fixa" },
];

interface RecurringTransferPanelProps {
  /** Sem transferência: criação */
  recurring?: RecurringTransfer;
  onClose: () => void;
  onSaved: (id: string) => void;
  onDeleted?: () => void;
}

function RecurringTransferPanel({ recurring, onClose, onSaved, onDeleted }: RecurringTransferPanelProps) {
  const accounts = useAccounts();
  const incomes = useRecurringIncomes();
  const [description, setDescription] = useState(recurring?.description ?? "");
  const [source, setSource] = useState<AmountSource>(recurring?.recurringIncomeId ? "income" : "fixed");
  const [amount, setAmount] = useState<number | null>(recurring?.amount ?? null);
  const [incomeId, setIncomeId] = useState<string | null>(recurring?.recurringIncomeId ?? null);
  // Na criação o dia começa vazio: é obrigatório e precisa ser escolhido
  const [day, setDay] = useState<number | null>(recurring?.dayOfMonth ?? null);
  const [fromId, setFromId] = useState<string | null>(recurring?.fromAccountId ?? null);
  const [toId, setToId] = useState<string | null>(recurring?.toAccountId ?? null);
  // Mês e ano juntos ("aaaa-mm-01"): o início já vem no mês atual; o fim vazio é "Sem fim"
  const [start, setStart] = useState<string | null>(recurring?.startMonth ?? currentMonthIso());
  const [end, setEnd] = useState<string | null>(recurring?.endMonth ?? null);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveRecurringTransfer();
  const remove = useDeleteRecurringTransfer();

  // Entre o próprio dinheiro: conta ou carteira (pagar fatura de cartão é pelo "Pagar" da tela Faturas)
  const accountOptions: ComboOption[] = (accounts.data ?? [])
    .filter((a) => a.type === "Bank" || a.type === "Cash")
    .map((a) => ({ id: a.id, name: a.name, group: accountTypeLabel(a.type) }));
  const incomeOptions: ComboOption[] = (incomes.data ?? []).map((i) => ({
    id: i.id,
    name: i.salaryName ? `${i.description} (salário)` : i.description,
  }));

  const errors = {
    description: nameError(description, 1, 255),
    amount: source === "fixed" && !amount ? "Informe o valor." : undefined,
    income: source === "income" && !incomeId ? "Escolha a receita fixa." : undefined,
    day: day ? undefined : "Escolha o dia do mês.",
    from: fromId ? undefined : "Escolha de onde sai o dinheiro.",
    to: !toId ? "Escolha para onde vai o dinheiro." : toId === fromId ? "Escolha uma conta diferente da de origem." : undefined,
    start: start ? undefined : "Informe o mês de início.",
    end: end && start && end < start ? "O fim não pode ser antes do início." : undefined,
  };
  const edit =
    <T,>(setter: (value: T) => void) =>
    (value: T) => {
      setter(value);
      setSaved(false);
    };

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    remove.reset();
    if (Object.values(errors).some(Boolean) || !start || !fromId || !toId || !day) return;
    save.mutate(
      {
        id: recurring?.id,
        input: {
          description,
          amount: source === "fixed" ? amount : null,
          recurringIncomeId: source === "income" ? incomeId : null,
          dayOfMonth: day,
          fromAccountId: fromId,
          toAccountId: toId,
          startMonth: start,
          endMonth: end,
        },
      },
      {
        onSuccess: (result) => {
          setSaved(true);
          onSaved(result.id);
        },
      },
    );
  }

  return (
    <SidePanel
      title={recurring ? recurring.description : "Nova transferência fixa"}
      badge={recurring && !recurring.isActive ? "encerrada" : undefined}
      onClose={onClose}
    >
      <form onSubmit={submit} noValidate className={styles.form}>
        <FormGrid>
          <TextField
            label="Descrição"
            value={description}
            onChange={edit(setDescription)}
            isRequired
            autoFocus={!recurring}
            maxLength={255}
            placeholder="Pix do salário, Cofrinho…"
            errorMessage={submitted ? errors.description : undefined}
          />
          <ComboBox
            label="De"
            options={accountOptions}
            value={fromId}
            onChange={edit(setFromId)}
            isRequired
            placeholder="Conta de onde sai…"
            errorMessage={submitted ? errors.from : undefined}
          />
          <ComboBox
            label="Para"
            options={accountOptions}
            value={toId}
            onChange={edit(setToId)}
            isRequired
            placeholder="Conta para onde vai…"
            errorMessage={submitted ? errors.to : undefined}
          />
          <Select
            label="Dia do mês"
            options={DAYS}
            value={day ? String(day) : null}
            onChange={(value) => value && edit(setDay)(Number(value))}
            placeholder="Escolha o dia…"
            isRequired
            description={day && day > 28 ? "Em meses mais curtos, cai no último dia." : undefined}
            errorMessage={submitted ? errors.day : undefined}
          />
          <Select
            label="Valor"
            options={SOURCES}
            value={source}
            onChange={(value) => value && edit(setSource)(value)}
            isRequired
          />
          {source === "fixed" ? (
            <MoneyField
              label="Quanto"
              value={amount}
              onChange={edit(setAmount)}
              isRequired
              errorMessage={submitted ? errors.amount : undefined}
            />
          ) : (
            <ComboBox
              label="Receita fixa"
              options={incomeOptions}
              value={incomeId}
              onChange={edit(setIncomeId)}
              isRequired
              placeholder="Salário, aluguel recebido…"
              description="Todo mês vai o que essa receita trouxe no mês (com salário, o líquido do holerite). Enquanto ela não entra, a transferência espera."
              errorMessage={submitted ? errors.income : undefined}
            />
          )}
        </FormGrid>
        <FormGrid>
          <MonthField
            label="Começa em"
            value={start}
            onChange={edit(setStart)}
            isRequired
            errorMessage={submitted ? errors.start : undefined}
          />
          <MonthField
            label="Termina em"
            value={end}
            onChange={edit(setEnd)}
            emptyLabel="Sem fim"
            errorMessage={submitted ? errors.end : undefined}
          />
        </FormGrid>
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {recurring ? "Salvar" : "Criar transferência fixa"}
          </Button>
          {recurring && (
            <ConfirmDelete
              question="Excluir esta transferência fixa?"
              isPending={remove.isPending}
              onConfirm={() => {
                save.reset();
                remove.mutate(recurring.id, { onSuccess: onDeleted });
              }}
            />
          )}
          {saved && !save.isPending && (
            <span className={styles.saved} role="status">
              Salvo.
            </span>
          )}
        </PanelActions>
        {remove.isError && <InlineError>{errorMessage(remove.error)}</InlineError>}
        <PanelNote>
          {recurring?.lastGeneratedMonth
            ? `Já lançada até ${monthLabel(recurring.lastGeneratedMonth)}. Alterações valem a partir do próximo mês (o valor de um mês já lançado se ajusta em Lançamentos); excluir não apaga o que já foi lançado.`
            : "Se o mês de início já tem essa transferência lançada à mão, comece no mês seguinte para não lançar duas vezes."}
        </PanelNote>
      </form>
    </SidePanel>
  );
}
