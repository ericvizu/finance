import { Currency } from "../../components/ui/Currency";
import { useState, type FormEvent } from "react";
import { useLocation } from "react-router";
import { clearFormDraft, loadFormDraft, readResumeDraft, useFormDraft } from "../../lib/formDraft";
import { useCreateCategory } from "../transactions/formCreate";
import { Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { useCategorySuggestion } from "../transactions/categorySuggestion";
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
import { useCategoryLookup } from "../transactions/categoryLookup";
import {
  useDeleteRecurringExpense,
  useRecurringExpenses,
  useSaveRecurringExpense,
  type RecurringExpense,
} from "./recurringExpensesApi";
import styles from "./RecurringExpensesPage.module.css";

const NEW = "new";
// Rascunho da criação (sessionStorage): sobrevive a ir criar uma categoria e voltar
const DRAFT = "recurring-expense";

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
  const location = useLocation();
  // Voltando do cadastro de categoria: o formulário de criação abre de novo, com o rascunho
  const [selected, setSelected] = useState<string | null>(() =>
    readResumeDraft(location.state) === DRAFT ? NEW : null,
  );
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

interface Draft {
  description: string;
  amount: number | null;
  day: number | null;
  accountId: string | null;
  categoryId: string | null;
  start: string | null;
  end: string | null;
}

interface RecurringExpensePanelProps {
  /** Sem despesa: criação */
  recurring?: RecurringExpense;
  onClose: () => void;
  onSaved: (id: string) => void;
  onDeleted?: () => void;
}

function RecurringExpensePanel({ recurring, onClose, onSaved, onDeleted }: RecurringExpensePanelProps) {
  // Só a criação tem rascunho; editar mostra o que está salvo
  const draftKey = recurring ? null : DRAFT;
  const [draft] = useState(() => (draftKey ? loadFormDraft<Draft>(draftKey) : null));
  const createCategory = useCreateCategory(draftKey, "despesa fixa", "Expense");
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const [description, setDescription] = useState(recurring?.description ?? draft?.description ?? "");
  const [amount, setAmount] = useState<number | null>(recurring?.amount ?? draft?.amount ?? null);
  // Na criação o dia começa vazio: é obrigatório e precisa ser escolhido (não vale um dia sugerido sem perceber)
  const [day, setDay] = useState<number | null>(recurring?.dayOfMonth ?? draft?.day ?? null);
  const [accountId, setAccountId] = useState<string | null>(recurring?.accountId ?? draft?.accountId ?? null);
  const [categoryId, setCategoryId] = useState<string | null>(recurring?.categoryId ?? draft?.categoryId ?? null);
  const suggestion = useCategorySuggestion(categories.options("Expense"), categoryId, setCategoryId);
  // Mês e ano juntos ("aaaa-mm-01"): o início já vem no mês atual; o fim vazio é "Sem fim"
  const [start, setStart] = useState<string | null>(recurring?.startMonth ?? draft?.start ?? currentMonthIso());
  const [end, setEnd] = useState<string | null>(recurring?.endMonth ?? draft?.end ?? null);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  useFormDraft<Draft>(draftKey, { description, amount, day, accountId, categoryId, start, end });
  const close = () => {
    if (draftKey) clearFormDraft(draftKey);
    onClose();
  };
  const save = useSaveRecurringExpense();
  const remove = useDeleteRecurringExpense();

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
    if (Object.values(errors).some(Boolean) || !start || !accountId || !amount || !day) return;
    save.mutate(
      {
        id: recurring?.id,
        input: { description, amount, dayOfMonth: day, accountId, categoryId, startMonth: start, endMonth: end },
      },
      {
        onSuccess: (result) => {
          if (draftKey) clearFormDraft(draftKey);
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
      onClose={close}
    >
      <form onSubmit={submit} noValidate className={styles.form}>
        <FormGrid>
          <TextField
            label="Descrição"
            value={description}
            onChange={edit((text: string) => {
              setDescription(text);
              suggestion.describe(text);
            })}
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
            description={suggestion.note}
            onCreate={createCategory}
          />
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
