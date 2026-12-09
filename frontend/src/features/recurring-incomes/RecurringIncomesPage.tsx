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
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { Select } from "../../components/ui/Select";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { monthName, toIsoDate } from "../../lib/date";
import { MonthField } from "../../components/ui/MonthField";
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import { useAccounts } from "../accounts/accountsApi";
import { useSalaries } from "../salary/salaryApi";
import { useCategoryLookup } from "../transactions/categoryLookup";
import {
  useDeleteRecurringIncome,
  useRecurringIncomes,
  useSaveRecurringIncome,
  type RecurringIncome,
} from "./recurringIncomesApi";
import styles from "./RecurringIncomesPage.module.css";

const NEW = "new";
// Rascunho da criação (sessionStorage): sobrevive a ir criar uma categoria e voltar
const DRAFT = "recurring-income";

// "2027-03-01" → "03/2027"
const monthLabel = (iso: string) => `${iso.slice(5, 7)}/${iso.slice(0, 4)}`;
const period = (r: RecurringIncome) =>
  r.endMonth ? `${monthLabel(r.startMonth)} – ${monthLabel(r.endMonth)}` : `desde ${monthLabel(r.startMonth)}`;

function currentMonthIso() {
  const today = new Date();
  return toIsoDate(today.getFullYear(), today.getMonth() + 1, 1);
}

// Entra no total do mês: já começou e ainda não acabou
const countsThisMonth = (r: RecurringIncome, month: string) =>
  r.startMonth <= month && (r.endMonth === null || r.endMonth >= month);

// Receitas fixas: o que entra todo mês (aluguel recebido, salário pelo holerite) e o total esperado por mês
export default function RecurringIncomesPage() {
  const recurring = useRecurringIncomes();
  const list = recurring.data ?? [];
  const accounts = useAccounts();
  const location = useLocation();
  // Voltando do cadastro de categoria: o formulário de criação abre de novo, com o rascunho
  const [selected, setSelected] = useState<string | null>(() =>
    readResumeDraft(location.state) === DRAFT ? NEW : null,
  );
  const editing = list.find((r) => r.id === selected);
  const month = currentMonthIso();
  const thisMonth = list.filter((r) => countsThisMonth(r, month));
  const total = thisMonth.reduce((sum, r) => sum + r.estimated, 0);
  const accountName = (id: string) => accounts.data?.find((a) => a.id === id)?.name ?? "";

  let panel;
  if (selected === NEW) {
    panel = <RecurringIncomePanel key={NEW} onClose={() => setSelected(null)} onSaved={setSelected} />;
  } else if (editing) {
    panel = (
      <RecurringIncomePanel
        key={editing.id}
        recurring={editing}
        onClose={() => setSelected(null)}
        onSaved={() => undefined}
        onDeleted={() => setSelected(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Receitas fixas" idle>
        <PanelNote>
          Cadastre o que entra todo mês. Ao abrir o app, os meses que faltam são lançados no dia escolhido; uma receita
          de salário vira o holerite do mês, com os descontos do anterior. Clique numa receita para editar.
        </PanelNote>
      </SidePanel>
    );
  }

  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Receitas fixas"
        actions={
          <Button variant="primary" onPress={() => setSelected(NEW)}>
            <Plus size={16} aria-hidden />
            Nova receita fixa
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
                  <small>Total esperado</small>
                  <b className="num pos">
                    <Currency cents={total} />
                  </b>
                </div>
                <div>
                  <small>Receitas</small>
                  <b className="num">{thisMonth.length}</b>
                </div>
              </div>
            </Panel>
            <Panel title="Cadastradas" subtitle="em ordem de dia do mês">
              <DataTable
                aria-label="Receitas fixas"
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
                  renderEmptyState={() => "Nenhuma receita fixa ainda. Cadastre em Nova receita fixa."}
                >
                  {(r) => (
                    <Row id={r.id}>
                      <Cell>
                        <span className={r.isActive ? styles.description : styles.ended}>{r.description}</span>
                        <small className={styles.detail}>
                          {r.salaryId ? `holerite de ${r.salaryName}` : accountName(r.accountId)}
                        </small>
                      </Cell>
                      <Cell numeric>dia {r.dayOfMonth}</Cell>
                      <Cell>
                        {period(r)}
                        {!r.isActive && <small className={styles.detail}>encerrada</small>}
                      </Cell>
                      <Cell numeric align="end">
                        <span className={r.isActive ? "pos" : "muted"}>{formatCents(r.estimated)}</span>
                        {r.salaryId && <small className={styles.detail}>líquido do salário</small>}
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

type Kind = "amount" | "salary";
const KINDS = [
  { value: "amount" as const, label: "Valor fixo" },
  { value: "salary" as const, label: "Salário" },
];
const DAYS = Array.from({ length: 31 }, (_, i) => ({ value: String(i + 1), label: `dia ${i + 1}` }));

interface Draft {
  kind: Kind;
  description: string;
  amount: number | null;
  salaryId: string | null;
  day: number;
  accountId: string | null;
  categoryId: string | null;
  start: string | null;
  end: string | null;
}

interface RecurringIncomePanelProps {
  /** Sem receita: criação */
  recurring?: RecurringIncome;
  onClose: () => void;
  onSaved: (id: string) => void;
  onDeleted?: () => void;
}

function RecurringIncomePanel({ recurring, onClose, onSaved, onDeleted }: RecurringIncomePanelProps) {
  // Só a criação tem rascunho; editar mostra o que está salvo
  const draftKey = recurring ? null : DRAFT;
  const [draft] = useState(() => (draftKey ? loadFormDraft<Draft>(draftKey) : null));
  const createCategory = useCreateCategory(draftKey, "receita fixa", "Income");
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const salaries = useSalaries();
  const [kind, setKind] = useState<Kind>(recurring?.salaryId ? "salary" : (draft?.kind ?? "amount"));
  const [description, setDescription] = useState(recurring?.description ?? draft?.description ?? "");
  const [amount, setAmount] = useState<number | null>(recurring?.amount ?? draft?.amount ?? null);
  const [salaryId, setSalaryId] = useState<string | null>(recurring?.salaryId ?? draft?.salaryId ?? null);
  const [day, setDay] = useState<number>(recurring?.dayOfMonth ?? draft?.day ?? 5);
  const [accountId, setAccountId] = useState<string | null>(recurring?.accountId ?? draft?.accountId ?? null);
  const [categoryId, setCategoryId] = useState<string | null>(recurring?.categoryId ?? draft?.categoryId ?? null);
  const suggestion = useCategorySuggestion(categories.options("Income"), categoryId, setCategoryId);
  // Mês e ano juntos ("aaaa-mm-01"): o início já vem no mês atual; o fim vazio é "Sem fim"
  const [start, setStart] = useState<string | null>(recurring?.startMonth ?? draft?.start ?? currentMonthIso());
  const [end, setEnd] = useState<string | null>(recurring?.endMonth ?? draft?.end ?? null);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  useFormDraft<Draft>(draftKey, { kind, description, amount, salaryId, day, accountId, categoryId, start, end });
  const close = () => {
    if (draftKey) clearFormDraft(draftKey);
    onClose();
  };
  const save = useSaveRecurringIncome();
  const remove = useDeleteRecurringIncome();

  const accountOptions: ComboOption[] = (accounts.data ?? [])
    .filter((a) => a.type !== "Person")
    .map((a) => ({ id: a.id, name: a.name }));
  const salaryOptions = (salaries.data ?? []).map((s) => ({ value: s.id, label: s.name }));
  const salary = salaries.data?.find((s) => s.id === salaryId);

  const errors = {
    description: nameError(description, 1, 255),
    amount: kind === "salary" || amount ? undefined : "Informe o valor.",
    salary: kind === "amount" || salaryId ? undefined : "Escolha o salário.",
    account: accountId ? undefined : "Escolha a conta onde a receita cai.",
    start: start ? undefined : "Informe o mês de início.",
    end: end && start && end < start ? "O fim não pode ser antes do início." : undefined,
  };
  const edit =
    <T,>(setter: (value: T) => void) =>
    (value: T) => {
      setter(value);
      setSaved(false);
    };

  function changeKind(value: Kind) {
    edit(setKind)(value);
    if (value === "salary" && !description.trim()) setDescription("Salário");
  }

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    remove.reset();
    if (Object.values(errors).some(Boolean) || !start || !accountId) return;
    save.mutate(
      {
        id: recurring?.id,
        input: {
          description,
          amount: kind === "amount" ? amount : null,
          salaryId: kind === "salary" ? salaryId : null,
          dayOfMonth: day,
          accountId,
          categoryId,
          startMonth: start,
          endMonth: end,
        },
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
      title={recurring ? recurring.description : "Nova receita fixa"}
      badge={recurring && !recurring.isActive ? "encerrada" : undefined}
      onClose={close}
    >
      <form onSubmit={submit} noValidate className={styles.form}>
        <SegmentedControl aria-label="Tipo da receita fixa" options={KINDS} value={kind} onChange={changeKind} />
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
            errorMessage={submitted ? errors.description : undefined}
          />
          {kind === "amount" ? (
            <MoneyField
              label="Valor"
              value={amount}
              onChange={edit(setAmount)}
              isRequired
              errorMessage={submitted ? errors.amount : undefined}
            />
          ) : (
            <Select
              label="Salário"
              options={salaryOptions}
              value={salaryId}
              onChange={edit(setSalaryId)}
              isRequired
              placeholder={salaryOptions.length ? "Escolha…" : "Cadastre em Salário"}
              description={salary ? `Líquido de hoje: ${formatCents(salary.net)}` : undefined}
              errorMessage={submitted ? errors.salary : undefined}
            />
          )}
          <Select
            label="Dia do mês"
            options={DAYS}
            value={String(day)}
            onChange={(value) => value && edit(setDay)(Number(value))}
            description={day > 28 ? "Em meses mais curtos, cai no último dia." : undefined}
          />
          <ComboBox
            label="Conta"
            options={accountOptions}
            value={accountId}
            onChange={edit(setAccountId)}
            isRequired
            placeholder="Onde a receita cai…"
            errorMessage={submitted ? errors.account : undefined}
          />
          <ComboBox
            label="Categoria"
            options={categories.options("Income")}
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
            {recurring ? "Salvar" : "Criar receita fixa"}
          </Button>
          {recurring && (
            <ConfirmDelete
              question="Excluir esta receita fixa?"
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
            ? `Já lançada até ${monthLabel(recurring.lastGeneratedMonth)}. Alterações valem a partir do próximo mês; excluir não apaga o que já foi lançado.`
            : kind === "salary"
              ? "Todo mês vira o holerite do mês, com os descontos do anterior; o líquido dele é a receita."
              : "Todo mês, a receita é lançada no dia escolhido."}
        </PanelNote>
      </form>
    </SidePanel>
  );
}
