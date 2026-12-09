import { useState, type FormEvent } from "react";
import { Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { Checkbox } from "../../components/ui/Checkbox";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { Select } from "../../components/ui/Select";
import { DateField } from "../../components/ui/DateField";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { Panel } from "../../components/ui/Panel";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { addDays, formatDate } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import { useAccounts } from "../accounts/accountsApi";
import { useCategoryLookup } from "../transactions/categoryLookup";
import { usePayslips, type Payslip } from "./payslipApi";
import { PayslipPanel } from "./PayslipPanel";
import { PayslipsPanel } from "./PayslipsPanel";
import { currentSalary, useDeleteSalary, useSalaries, useSaveSalary, type Salary } from "./salaryApi";
import styles from "./SalaryPage.module.css";

const NEW = "new";
// Seleção de holerite no painel lateral: "payslip:<id>"
const PAYSLIP = "payslip:";
const PAYSLIP_NEW = "payslip-new";

const period = (s: Salary) => `${formatDate(s.startDate)} – ${s.endDate ? formatDate(s.endDate) : "atual"}`;

// Mês do próximo holerite: o seguinte ao último do ano (a lista vem do mais recente), ou o mês atual
function nextPayslipMonth(payslips: Payslip[], salaryId: string | undefined, year: number) {
  const latest = payslips.find((p) => p.salaryId === salaryId);
  if (latest) return latest.month < 12 ? latest.month + 1 : undefined;
  const today = new Date();
  return year === today.getFullYear() ? today.getMonth() + 1 : undefined;
}

// Variação do líquido em relação ao registro anterior: "+5,2%", "-3,1%"
function variation(net: number, previousNet: number) {
  const delta = ((net - previousNet) / previousNet) * 100;
  const text = `${delta < 0 ? "-" : "+"}${Math.abs(delta).toFixed(1).replace(".", ",")}%`;
  return { text, negative: delta < 0 };
}

// Salário: o que vale hoje em destaque, o histórico de reajustes e a edição no painel
export default function SalaryPage() {
  const salaries = useSalaries();
  const list = salaries.data ?? [];
  const current = currentSalary(list);
  const [selected, setSelected] = useState<string | null>(null);
  // Aviso que precisa sobreviver à troca do painel (criação → edição do que foi criado)
  const [warning, setWarning] = useState<string>();
  const editing = list.find((s) => s.id === selected);
  const [year, setYear] = useState(() => new Date().getFullYear());
  const payslips = usePayslips(year);
  const payslipId = selected?.startsWith(PAYSLIP) ? selected.slice(PAYSLIP.length) : null;
  const payslip = payslips.data?.find((p) => p.id === payslipId);

  function select(id: string | null) {
    setSelected(id);
    setWarning(undefined);
  }

  let panel;
  if (selected === NEW) {
    panel = (
      <SalaryPanel
        key={NEW}
        current={current}
        onClose={() => select(null)}
        onSaved={(id, closeWarning) => {
          setSelected(id);
          setWarning(closeWarning);
        }}
      />
    );
  } else if (selected === PAYSLIP_NEW) {
    const defaultSalaryId = current?.id ?? list[0]?.id;
    panel = (
      <PayslipPanel
        key={PAYSLIP_NEW}
        salaries={list}
        defaultSalaryId={defaultSalaryId}
        defaultYear={year}
        defaultMonth={nextPayslipMonth(payslips.data ?? [], defaultSalaryId, year)}
        onClose={() => select(null)}
        onSaved={(saved) => {
          setYear(saved.year);
          select(PAYSLIP + saved.id);
        }}
      />
    );
  } else if (payslip) {
    panel = (
      <PayslipPanel
        key={payslip.id}
        payslip={payslip}
        salaries={list}
        defaultYear={year}
        onClose={() => select(null)}
        onSaved={() => undefined}
        onDeleted={() => select(null)}
      />
    );
  } else if (editing) {
    panel = (
      <SalaryPanel
        key={editing.id}
        salary={editing}
        isCurrent={editing.id === current?.id}
        warning={warning}
        onClose={() => select(null)}
        onSaved={() => setWarning(undefined)}
        onDeleted={() => select(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Salário" idle>
        <PanelNote>
          Clique num holerite ou num período para editar. Todo mês, use Novo holerite: ele já vem com os descontos do
          mês anterior. Teve reajuste? Use Novo salário.
        </PanelNote>
      </SidePanel>
    );
  }

  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Salário"
        actions={
          <Button variant="primary" onPress={() => select(NEW)}>
            <Plus size={16} aria-hidden />
            Novo salário (reajuste)
          </Button>
        }
      />
      <SidePanelLayout panel={panel}>
        {salaries.isPending ? (
          <Panel>
            <LoadingState />
          </Panel>
        ) : salaries.isError ? (
          <Panel>
            <ErrorState message={errorMessage(salaries.error)} onRetry={() => salaries.refetch()} />
          </Panel>
        ) : (
          <>
            <Panel title="Atual" subtitle={current && `desde ${formatDate(current.startDate)}`}>
              {current ? (
                <div className={styles.current}>
                  <div>
                    <small>Bruto</small>
                    <b className="num">{formatCents(current.gross)}</b>
                  </div>
                  <div>
                    <small>Líquido</small>
                    <b className="num pos">{formatCents(current.net)}</b>
                  </div>
                  <div>
                    <small>Descontos</small>
                    <b className="num neg">{formatCents(current.gross - current.net)}</b>
                  </div>
                </div>
              ) : (
                <p className={styles.none}>Nenhum salário valendo hoje. Cadastre em Novo salário.</p>
              )}
            </Panel>
            <PayslipsPanel
              year={year}
              onYearChange={setYear}
              selectedId={payslipId}
              onSelect={(id) => select(PAYSLIP + id)}
              actions={
                <Button size="sm" onPress={() => select(PAYSLIP_NEW)} isDisabled={list.length === 0}>
                  <Plus size={14} aria-hidden />
                  Novo holerite
                </Button>
              }
            />
            <Panel title="Histórico" subtitle="cada reajuste é um novo registro">
              <DataTable
                aria-label="Histórico de salários"
                selectionMode="single"
                disallowEmptySelection
                selectedKeys={editing ? [editing.id] : []}
                onSelectionChange={(keys) => {
                  const [id] = keys === "all" ? [] : [...keys];
                  if (id !== undefined) select(String(id));
                }}
              >
                <TableHeader>
                  <Column isRowHeader>Período</Column>
                  <Column align="end">Bruto</Column>
                  <Column align="end">Líquido</Column>
                  <Column align="end">Variação</Column>
                </TableHeader>
                <TableBody
                  items={list}
                  // A variação depende da linha vizinha: a lista nova (outra referência) redesenha as linhas
                  dependencies={[list]}
                  renderEmptyState={() => "Nenhum salário ainda. Cadastre o primeiro em Novo salário."}
                >
                  {(salary) => {
                    // A lista vem do mais recente para o mais antigo: o anterior é o próximo da lista
                    const previous = list[list.indexOf(salary) + 1];
                    const change = previous ? variation(salary.net, previous.net) : null;
                    return (
                      <Row id={salary.id}>
                        <Cell>
                          <span className={styles.period}>{period(salary)}</span>
                          <small className={styles.name}>{salary.name}</small>
                        </Cell>
                        <Cell numeric align="end">
                          {formatCents(salary.gross)}
                        </Cell>
                        <Cell numeric align="end">
                          <span className="pos">{formatCents(salary.net)}</span>
                        </Cell>
                        <Cell numeric align="end">
                          {change ? (
                            <span className={change.negative ? "neg" : "pos"}>{change.text}</span>
                          ) : (
                            <span className="muted">—</span>
                          )}
                        </Cell>
                      </Row>
                    );
                  }}
                </TableBody>
              </DataTable>
            </Panel>
          </>
        )}
      </SidePanelLayout>
    </>
  );
}

const NO_PAY_DAY = "none";
const PAY_DAYS = [
  { value: NO_PAY_DAY, label: "Não gerar" },
  ...Array.from({ length: 31 }, (_, i) => ({ value: String(i + 1), label: `dia ${i + 1}` })),
];

interface SalaryPanelProps {
  /** Sem salário: criação (reajuste) */
  salary?: Salary;
  /** Na criação: o salário que vale hoje, que pode ser encerrado junto */
  current?: Salary;
  isCurrent?: boolean;
  warning?: string;
  onClose: () => void;
  onSaved: (id: string, warning?: string) => void;
  onDeleted?: () => void;
}

function SalaryPanel({ salary, current, isCurrent, warning, onClose, onSaved, onDeleted }: SalaryPanelProps) {
  const [name, setName] = useState(salary?.name ?? current?.name ?? "");
  const [gross, setGross] = useState<number | null>(salary?.gross ?? null);
  const [net, setNet] = useState<number | null>(salary?.net ?? null);
  const [startDate, setStartDate] = useState<string | null>(salary?.startDate ?? null);
  const [endDate, setEndDate] = useState<string | null>(salary?.endDate ?? null);
  const [startPending, setStartPending] = useState(false);
  const [endPending, setEndPending] = useState(false);
  // Recebimento: num reajuste, o mesmo do salário atual
  const base = salary ?? current;
  const [payDay, setPayDay] = useState<number | null>(base?.payDay ?? null);
  const [accountId, setAccountId] = useState<string | null>(base?.accountId ?? null);
  const [categoryId, setCategoryId] = useState<string | null>(base?.categoryId ?? null);
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const accountOptions: ComboOption[] = (accounts.data ?? [])
    .filter((a) => a.type !== "Person")
    .map((a) => ({ id: a.id, name: a.name }));
  const [closePrevious, setClosePrevious] = useState(true);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveSalary();
  const remove = useDeleteSalary();

  // Reajuste: o salário atual (ainda sem fim) termina no dia antes do novo começar
  const open = !salary && current && current.endDate === null ? current : undefined;
  const canClose = open !== undefined && (startDate === null || startDate > open.startDate);
  const willClose = canClose && closePrevious && startDate !== null;

  const errors = {
    name: nameError(name, 3),
    gross: gross ? undefined : "Informe o salário bruto.",
    net: net ? undefined : "Informe o salário líquido.",
    start: startPending ? "Data inválida. Use dd/mm/aaaa." : startDate ? undefined : "Informe o início.",
    end: endPending
      ? "Data inválida. Use dd/mm/aaaa."
      : endDate && startDate && endDate < startDate
        ? "O fim não pode ser antes do início."
        : undefined,
    account: payDay !== null && !accountId ? "Escolha a conta onde o líquido cai." : undefined,
    payDay: accountId && payDay === null ? "Escolha o dia do pagamento." : undefined,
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
    if (Object.values(errors).some(Boolean) || !gross || !net || !startDate) return;
    save.mutate(
      {
        id: salary?.id,
        input: { name, gross, net, startDate, endDate, accountId, payDay, categoryId },
        close: willClose && open ? { salary: open, endDate: addDays(startDate, -1) } : undefined,
      },
      {
        onSuccess: ({ salary: result, closeError }) => {
          setSaved(true);
          onSaved(
            result.id,
            closeError
              ? `Salário criado, mas o anterior não foi encerrado: ${errorMessage(closeError)} Edite o anterior para pôr o fim.`
              : undefined,
          );
        },
      },
    );
  }

  return (
    <SidePanel
      title={salary ? period(salary) : "Novo salário"}
      badge={isCurrent ? "atual" : undefined}
      onClose={onClose}
    >
      <form onSubmit={submit} noValidate className={styles.form}>
        <FormGrid>
          <TextField
            label="Nome"
            value={name}
            onChange={edit(setName)}
            isRequired
            autoFocus={!salary}
            maxLength={100}
            description={
              !salary
                ? "Ex.: o nome da empresa. Use o mesmo nome nos reajustes para o histórico ficar fácil de ler."
                : undefined
            }
            errorMessage={submitted ? errors.name : undefined}
          />
          <MoneyField
            label="Bruto"
            value={gross}
            onChange={edit(setGross)}
            isRequired
            errorMessage={submitted ? errors.gross : undefined}
          />
          <MoneyField
            label="Líquido"
            value={net}
            onChange={edit(setNet)}
            isRequired
            description={gross && net ? `Descontos: ${formatCents(gross - net)}` : undefined}
            errorMessage={submitted ? errors.net : undefined}
          />
          <DateField
            label="Início"
            value={startDate}
            onChange={edit(setStartDate)}
            onPendingChange={setStartPending}
            isRequired
            errorMessage={submitted ? errors.start : undefined}
          />
          <DateField
            label="Fim"
            value={endDate}
            onChange={edit(setEndDate)}
            onPendingChange={setEndPending}
            placeholder="vazio se ainda vale"
            errorMessage={submitted ? errors.end : undefined}
          />
        </FormGrid>
        <FormGrid>
          <Select
            label="Dia do pagamento"
            options={PAY_DAYS}
            value={payDay === null ? NO_PAY_DAY : String(payDay)}
            onChange={(value) => value && edit(setPayDay)(value === NO_PAY_DAY ? null : Number(value))}
            description={
              payDay !== null
                ? "Todo mês gera o holerite e a receita com o líquido nesse dia (o Início já conta em Entrou)."
                : "Com dia e conta, o salário entra sozinho todo mês."
            }
            errorMessage={submitted ? errors.payDay : undefined}
          />
          <ComboBox
            label="Recebe em"
            options={accountOptions}
            value={accountId}
            onChange={edit(setAccountId)}
            placeholder="Conta onde o líquido cai…"
            errorMessage={submitted ? errors.account : undefined}
          />
          <ComboBox
            label="Categoria"
            options={categories.options("Income")}
            value={categoryId}
            onChange={edit(setCategoryId)}
            placeholder="Opcional"
          />
        </FormGrid>
        {open && (
          <Checkbox isSelected={closePrevious && canClose} onChange={setClosePrevious} isDisabled={!canClose}>
            {canClose
              ? `Encerrar o salário atual (desde ${formatDate(open.startDate)}) ${
                  startDate ? `em ${formatDate(addDays(startDate, -1))}` : "no dia antes do início"
                }`
              : `Para encerrar o salário atual junto, o início precisa ser depois de ${formatDate(open.startDate)}.`}
          </Checkbox>
        )}
        {warning && <InlineError>{warning}</InlineError>}
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {salary ? "Salvar" : "Criar salário"}
          </Button>
          {salary && (
            <ConfirmDelete
              question="Excluir este salário?"
              isPending={remove.isPending}
              onConfirm={() => {
                save.reset();
                remove.mutate(salary.id, { onSuccess: onDeleted });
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
          O salário guarda os valores do contrato. A receita de cada mês vem do holerite: o líquido dele é lançado como
          receita.
        </PanelNote>
      </form>
    </SidePanel>
  );
}
