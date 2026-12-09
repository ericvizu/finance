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
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import { accountTypeLabel, useAccounts } from "../accounts/accountsApi";
import { useCategoryLookup } from "../transactions/categoryLookup";
import {
  useDeleteRecurringExpense,
  useRecurringExpenses,
  useSaveRecurringExpense,
  type RecurringExpense,
} from "./recurringExpensesApi";
import styles from "./RecurringExpensesPage.module.css";

const NEW = "new";

// "2027-03-01" → "03/2027"
const monthLabel = (iso: string) => `${iso.slice(5, 7)}/${iso.slice(0, 4)}`;
const period = (r: RecurringExpense) =>
  r.endMonth ? `${monthLabel(r.startMonth)} – ${monthLabel(r.endMonth)}` : `desde ${monthLabel(r.startMonth)}`;

function currentMonthIso() {
  const today = new Date();
  return toIsoDate(today.getFullYear(), today.getMonth() + 1, 1);
}

// Entra no total do mês: já começou e ainda não acabou
const countsThisMonth = (r: RecurringExpense, month: string) =>
  r.startMonth <= month && (r.endMonth === null || r.endMonth >= month);

// Despesas fixas e assinaturas: o que sai todo mês (Spotify, Vivo, faculdade, academia…) e o total do mês
// (a tabela "Assinatura" da planilha)
export default function RecurringExpensesPage() {
  const recurring = useRecurringExpenses();
  const list = recurring.data ?? [];
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const [selected, setSelected] = useState<string | null>(null);
  const editing = list.find((r) => r.id === selected);
  const month = currentMonthIso();
  const thisMonth = list.filter((r) => countsThisMonth(r, month));
  const total = thisMonth.reduce((sum, r) => sum + r.amount, 0);
  const accountName = (id: string) => accounts.data?.find((a) => a.id === id)?.name ?? "";
  const detail = (r: RecurringExpense) =>
    [accountName(r.accountId), categories.get(r.categoryId)?.name].filter(Boolean).join(" · ");

  let panel;
  if (selected === NEW) {
    panel = <RecurringExpensePanel key={NEW} onClose={() => setSelected(null)} onSaved={setSelected} />;
  } else if (editing) {
    panel = (
      <RecurringExpensePanel
        key={editing.id}
        recurring={editing}
        onClose={() => setSelected(null)}
        onSaved={() => undefined}
        onDeleted={() => setSelected(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Despesas fixas" idle>
        <PanelNote>
          Cadastre o que sai todo mês: assinaturas, contas, mensalidades. Ao abrir o app, os meses que faltam são
          lançados no dia escolhido, com o valor padrão; se um mês vier diferente, ajuste o lançamento em Lançamentos.
          Clique numa despesa para editar.
        </PanelNote>
      </SidePanel>
    );
  }

  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Despesas fixas"
        actions={
          <Button variant="primary" onPress={() => setSelected(NEW)}>
            <Plus size={16} aria-hidden />
            Nova despesa fixa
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
                  <small>Total do mês</small>
                  <b className="num neg">
                    <Currency cents={total} />
                  </b>
                </div>
                <div>
                  <small>Despesas</small>
                  <b className="num">{thisMonth.length}</b>
                </div>
              </div>
            </Panel>
            <Panel title="Cadastradas" subtitle="em ordem de dia do mês">
              <DataTable
                aria-label="Despesas fixas"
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
                  dependencies={[accounts.data, categories.all]}
                  renderEmptyState={() => "Nenhuma despesa fixa ainda. Cadastre em Nova despesa fixa."}
                >
                  {(r) => (
                    <Row id={r.id}>
                      <Cell>
                        <span className={r.isActive ? styles.description : styles.ended}>{r.description}</span>
                        <small className={styles.detail}>{detail(r)}</small>
                      </Cell>
                      <Cell numeric>dia {r.dayOfMonth}</Cell>
                      <Cell>
                        {period(r)}
                        {!r.isActive && <small className={styles.detail}>encerrada</small>}
                      </Cell>
                      <Cell numeric align="end">
                        <span className={r.isActive ? "neg" : "muted"}>{formatCents(r.amount)}</span>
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
const MONTHS = Array.from({ length: 12 }, (_, i) => ({ value: String(i + 1), label: monthName(i + 1) }));
const NO_END = "none";
const END_MONTHS = [{ value: NO_END, label: "Sem fim" }, ...MONTHS];

const yearOptions = (selected: number) => {
  const now = new Date().getFullYear();
  const years = new Set([now - 2, now - 1, now, now + 1, now + 2, selected]);
  return [...years].sort().map((y) => ({ value: String(y), label: String(y) }));
};

interface RecurringExpensePanelProps {
  /** Sem despesa: criação */
  recurring?: RecurringExpense;
  onClose: () => void;
  onSaved: (id: string) => void;
  onDeleted?: () => void;
}

function RecurringExpensePanel({ recurring, onClose, onSaved, onDeleted }: RecurringExpensePanelProps) {
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const [today] = useState(() => new Date());
  const [description, setDescription] = useState(recurring?.description ?? "");
  const [amount, setAmount] = useState<number | null>(recurring?.amount ?? null);
  // Na criação o dia começa vazio: é obrigatório e precisa ser escolhido (não vale um dia sugerido sem perceber)
  const [day, setDay] = useState<number | null>(recurring?.dayOfMonth ?? null);
  const [accountId, setAccountId] = useState<string | null>(recurring?.accountId ?? null);
  const [categoryId, setCategoryId] = useState<string | null>(recurring?.categoryId ?? null);
  const [startYear, setStartYear] = useState(Number(recurring?.startMonth.slice(0, 4) ?? today.getFullYear()));
  const [startMonth, setStartMonth] = useState(Number(recurring?.startMonth.slice(5, 7) ?? today.getMonth() + 1));
  const [endYear, setEndYear] = useState(Number(recurring?.endMonth?.slice(0, 4) ?? today.getFullYear()));
  const [endMonth, setEndMonth] = useState<number | null>(
    recurring?.endMonth ? Number(recurring.endMonth.slice(5, 7)) : null,
  );
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveRecurringExpense();
  const remove = useDeleteRecurringExpense();

  const start = toIsoDate(startYear, startMonth, 1);
  const end = endMonth ? toIsoDate(endYear, endMonth, 1) : null;
  // Como paga: qualquer conta, cartão incluído (a despesa entra na fatura do mês)
  const accountOptions: ComboOption[] = (accounts.data ?? []).map((a) => ({
    id: a.id,
    name: a.name,
    group: accountTypeLabel(a.type),
  }));

  const errors = {
    description: nameError(description, 1, 255),
    amount: amount ? undefined : "Informe o valor.",
    day: day ? undefined : "Escolha o dia do mês.",
    account: accountId ? undefined : "Escolha como ela é paga.",
    end: end && end < start ? "O fim não pode ser antes do início." : undefined,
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
    if (Object.values(errors).some(Boolean) || !accountId || !amount || !day) return;
    save.mutate(
      {
        id: recurring?.id,
        input: { description, amount, dayOfMonth: day, accountId, categoryId, startMonth: start, endMonth: end },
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
      title={recurring ? recurring.description : "Nova despesa fixa"}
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
            placeholder="Spotify, Vivo, Academia…"
            errorMessage={submitted ? errors.description : undefined}
          />
          <MoneyField
            label="Valor"
            value={amount}
            onChange={edit(setAmount)}
            isRequired
            errorMessage={submitted ? errors.amount : undefined}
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
          <ComboBox
            label="Conta ou cartão"
            options={accountOptions}
            value={accountId}
            onChange={edit(setAccountId)}
            isRequired
            placeholder="Conta ou cartão que paga…"
            errorMessage={submitted ? errors.account : undefined}
          />
          <ComboBox
            label="Categoria"
            options={categories.options("Expense")}
            value={categoryId}
            onChange={edit(setCategoryId)}
            placeholder="Opcional"
          />
        </FormGrid>
        <FormGrid>
          <Select
            label="Começa em"
            options={MONTHS}
            value={String(startMonth)}
            onChange={(value) => value && edit(setStartMonth)(Number(value))}
          />
          <Select
            label="Ano"
            options={yearOptions(startYear)}
            value={String(startYear)}
            onChange={(value) => value && edit(setStartYear)(Number(value))}
          />
          <Select
            label="Termina em"
            options={END_MONTHS}
            value={endMonth ? String(endMonth) : NO_END}
            onChange={(value) => edit(setEndMonth)(value && value !== NO_END ? Number(value) : null)}
            errorMessage={submitted ? errors.end : undefined}
          />
          {endMonth !== null && (
            <Select
              label="Ano"
              options={yearOptions(endYear)}
              value={String(endYear)}
              onChange={(value) => value && edit(setEndYear)(Number(value))}
            />
          )}
        </FormGrid>
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {recurring ? "Salvar" : "Criar despesa fixa"}
          </Button>
          {recurring && (
            <ConfirmDelete
              question="Excluir esta despesa fixa?"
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
            : "Todo mês, a despesa é lançada no dia escolhido com esse valor; se um mês vier diferente, ajuste o lançamento depois."}
        </PanelNote>
      </form>
    </SidePanel>
  );
}
