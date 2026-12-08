import { useState, type FormEvent } from "react";
import { Link } from "react-router";
import { Plus, X } from "lucide-react";
import { Button, IconButton } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { ConfirmDelete, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { Select } from "../../components/ui/Select";
import { PanelActions, PanelNote, SidePanel } from "../../components/ui/SidePanel";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatDate, monthName } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { useAccounts } from "../accounts/accountsApi";
import { useCategoryLookup } from "../transactions/categoryLookup";
import {
  computeNet,
  isEarning,
  LINE_TYPE_LABELS,
  useDeletePayslip,
  usePayslipDraft,
  useSavePayslip,
  type Payslip,
  type PayslipLine,
  type PayslipLineType,
} from "./payslipApi";
import type { Salary } from "./salaryApi";
import styles from "./PayslipPanel.module.css";

// Linha em edição: chave estável para o React e valor vazio enquanto não for digitado
interface LineDraft extends Omit<PayslipLine, "amount"> {
  key: string;
  amount: number | null;
}

let nextKey = 0;
const toDraft = (line: PayslipLine): LineDraft => ({ ...line, key: `line-${nextKey++}` });
const newLine = (type: PayslipLineType): LineDraft => ({
  key: `line-${nextKey++}`,
  type,
  description: type === "Deduction" ? "" : type === "Advance" ? "Adiantamento de férias" : "",
  amount: null,
  installmentCount: type === "Advance" ? 1 : null,
  advanceId: null,
});

const MONTHS = Array.from({ length: 12 }, (_, i) => ({ value: String(i + 1), label: monthName(i + 1) }));
const INSTALLMENTS = Array.from({ length: 24 }, (_, i) => ({ value: String(i + 1), label: `em ${i + 1}x` }));
// Desconto de adiantamento só vem da sugestão do mês (ela sabe qual adiantamento está em aberto)
const ADDABLE: PayslipLineType[] = ["Deduction", "Earning", "Advance"];
const TYPE_OPTIONS = ADDABLE.map((type) => ({ value: type, label: LINE_TYPE_LABELS[type] }));

interface PayslipPanelProps {
  /** Sem holerite: criação, com a sugestão do mês */
  payslip?: Payslip;
  salaries: Salary[];
  /** Na criação: salário e ano em que o formulário começa */
  defaultSalaryId?: string;
  defaultYear: number;
  defaultMonth?: number;
  onClose: () => void;
  onSaved: (payslip: Payslip) => void;
  onDeleted?: () => void;
}

// Holerite: bruto, proventos, descontos e adiantamentos; o líquido calculado vira a receita do mês
export function PayslipPanel({
  payslip,
  salaries,
  defaultSalaryId,
  defaultYear,
  defaultMonth,
  onClose,
  onSaved,
  onDeleted,
}: PayslipPanelProps) {
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const [salaryId, setSalaryId] = useState<string | null>(payslip?.salaryId ?? defaultSalaryId ?? null);
  const [year, setYear] = useState(payslip?.year ?? defaultYear);
  const [month, setMonth] = useState<number | null>(payslip?.month ?? defaultMonth ?? null);
  const [payDate, setPayDate] = useState<string | null>(payslip?.payDate ?? null);
  const [payDatePending, setPayDatePending] = useState(false);
  const [accountId, setAccountId] = useState<string | null>(payslip?.accountId ?? null);
  const [categoryId, setCategoryId] = useState<string | null>(payslip?.categoryId ?? null);
  const [gross, setGross] = useState<number | null>(payslip?.gross ?? null);
  const [lines, setLines] = useState<LineDraft[]>(() => (payslip?.lines ?? []).map(toDraft));
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSavePayslip();
  const remove = useDeletePayslip();

  // Criação: a sugestão do mês preenche o formulário cada vez que o salário ou o mês mudam
  const draft = usePayslipDraft(payslip ? null : salaryId, year, payslip ? null : month);
  const draftKey = `${salaryId}|${year}|${month}`;
  const [appliedKey, setAppliedKey] = useState<string | null>(null);
  if (!payslip && draft.data && !draft.isFetching && appliedKey !== draftKey) {
    setAppliedKey(draftKey);
    setPayDate(draft.data.payDate);
    if (draft.data.accountId) setAccountId(draft.data.accountId);
    if (draft.data.categoryId) setCategoryId(draft.data.categoryId);
    setGross(draft.data.gross);
    setLines(draft.data.lines.map(toDraft));
  }

  const accountOptions: ComboOption[] = (accounts.data ?? [])
    .filter((a) => a.type !== "Person")
    .map((a) => ({ id: a.id, name: a.name }));
  const salaryOptions = salaries.map((s) => ({
    value: s.id,
    label: `${s.name} (desde ${formatDate(s.startDate)})`,
  }));
  const yearOptions = [year - 1, year, year + 1].map((y) => ({ value: String(y), label: String(y) }));

  const earnings = lines.filter((l) => isEarning(l.type)).reduce((sum, l) => sum + (l.amount ?? 0), 0);
  const deductions = lines.filter((l) => !isEarning(l.type)).reduce((sum, l) => sum + (l.amount ?? 0), 0);
  const net = computeNet(
    gross ?? 0,
    lines.map((l) => ({ type: l.type, amount: l.amount ?? 0 })),
  );

  const errors = {
    salary: salaryId ? undefined : "Escolha o salário.",
    month: month ? undefined : "Escolha o mês.",
    payDate: payDatePending ? "Data inválida. Use dd/mm/aaaa." : payDate ? undefined : "Informe quando caiu.",
    account: accountId ? undefined : "Escolha a conta onde o líquido caiu.",
    gross: gross ? undefined : "Informe o salário bruto.",
    lines: lines.some((l) => !l.description.trim() || !l.amount)
      ? "Cada linha precisa de descrição e valor."
      : undefined,
    net: net > 0 ? undefined : "Os descontos não podem passar do bruto com os proventos.",
  };

  const edit =
    <T,>(setter: (value: T) => void) =>
    (value: T) => {
      setter(value);
      setSaved(false);
    };
  const updateLine = (key: string, changes: Partial<LineDraft>) => {
    setLines((current) => current.map((l) => (l.key === key ? { ...l, ...changes } : l)));
    setSaved(false);
  };

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    remove.reset();
    if (Object.values(errors).some(Boolean) || !salaryId || !month || !payDate || !accountId || !gross) return;
    save.mutate(
      {
        id: payslip?.id,
        input: {
          salaryId,
          year,
          month,
          payDate,
          accountId,
          categoryId,
          gross,
          lines: lines.map(({ key: _key, amount, ...line }) => ({ ...line, amount: amount ?? 0 })),
        },
      },
      {
        onSuccess: (result) => {
          setSaved(true);
          onSaved(result);
        },
      },
    );
  }

  const title = payslip ? `Holerite de ${monthName(payslip.month).toLowerCase()} ${payslip.year}` : "Novo holerite";
  const account = accounts.data?.find((a) => a.id === accountId);

  return (
    <SidePanel title={title} onClose={onClose}>
      <form onSubmit={submit} noValidate className={styles.form}>
        <FormGrid>
          {payslip ? (
            <TextField label="Salário" value={payslip.salaryName} isReadOnly />
          ) : (
            <Select
              label="Salário"
              options={salaryOptions}
              value={salaryId}
              onChange={edit(setSalaryId)}
              isRequired
              errorMessage={submitted ? errors.salary : undefined}
            />
          )}
          <Select
            label="Mês"
            options={MONTHS}
            value={month ? String(month) : null}
            onChange={(value) => edit(setMonth)(value ? Number(value) : null)}
            isRequired
            description={!payslip ? "o mês a que o holerite se refere" : undefined}
            errorMessage={submitted ? errors.month : undefined}
          />
          <Select
            label="Ano"
            options={yearOptions}
            value={String(year)}
            onChange={(value) => value && edit(setYear)(Number(value))}
          />
        </FormGrid>

        {!payslip && salaryId && month && draft.isFetching && <LoadingState>Buscando a sugestão do mês…</LoadingState>}
        {!payslip && draft.isError && <InlineError>{errorMessage(draft.error)}</InlineError>}

        <FormGrid>
          <MoneyField
            label="Bruto"
            value={gross}
            onChange={edit(setGross)}
            isRequired
            errorMessage={submitted ? errors.gross : undefined}
          />
          <DateField
            label="Recebido em"
            value={payDate}
            onChange={edit(setPayDate)}
            onPendingChange={setPayDatePending}
            isRequired
            errorMessage={submitted ? errors.payDate : undefined}
          />
          <ComboBox
            label="Conta"
            options={accountOptions}
            value={accountId}
            onChange={edit(setAccountId)}
            isRequired
            placeholder="Onde o líquido caiu…"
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

        <div className={styles.lines} role="group" aria-label="Linhas do holerite">
          <div className={styles.linesTitle}>Proventos, descontos e adiantamentos</div>
          {lines.length === 0 && <p className={styles.empty}>Nenhuma linha: o líquido é o próprio bruto.</p>}
          {lines.map((line, index) => (
            <div key={line.key} className={styles.line} data-type={line.type}>
              <div className={styles.description}>
                <TextField
                  aria-label={`Descrição da linha ${index + 1}`}
                  value={line.description}
                  onChange={(description) => updateLine(line.key, { description })}
                  placeholder={line.type === "Deduction" ? "INSS, VT + VR…" : "Descrição"}
                  maxLength={100}
                />
              </div>
              {line.type === "AdvanceRepayment" ? (
                <span className={styles.fixedType} title="Parcela de adiantamento: vem da sugestão do mês">
                  {LINE_TYPE_LABELS[line.type]}
                </span>
              ) : (
                <Select
                  aria-label={`Tipo da linha ${index + 1}`}
                  options={TYPE_OPTIONS}
                  value={line.type}
                  onChange={(type) =>
                    type &&
                    updateLine(line.key, {
                      type,
                      installmentCount: type === "Advance" ? (line.installmentCount ?? 1) : null,
                    })
                  }
                />
              )}
              <MoneyField
                aria-label={`Valor da linha ${index + 1}`}
                value={line.amount}
                onChange={(amount) => updateLine(line.key, { amount })}
              />
              <IconButton
                label={`Tirar a linha ${index + 1}`}
                size="sm"
                onPress={() => {
                  setLines((current) => current.filter((l) => l.key !== line.key));
                  setSaved(false);
                }}
              >
                <X size={14} />
              </IconButton>
              {line.type === "Advance" && (
                <div className={styles.lineExtra}>
                  <Select
                    aria-label={`Meses para descontar a linha ${index + 1}`}
                    options={INSTALLMENTS}
                    value={String(line.installmentCount ?? 1)}
                    onChange={(value) => value && updateLine(line.key, { installmentCount: Number(value) })}
                  />
                  <small>
                    descontado nos meses seguintes
                    {line.remaining !== null && line.remaining !== undefined
                      ? ` · falta ${formatCents(line.remaining)}`
                      : ""}
                  </small>
                </div>
              )}
            </div>
          ))}
          <div className={styles.addLine}>
            {ADDABLE.map((type) => (
              <Button key={type} size="sm" variant="ghost" onPress={() => setLines((c) => [...c, newLine(type)])}>
                <Plus size={14} aria-hidden />
                {LINE_TYPE_LABELS[type]}
              </Button>
            ))}
          </div>
          {submitted && errors.lines && <InlineError>{errors.lines}</InlineError>}
        </div>

        <dl className={styles.totals}>
          <div>
            <dt>Bruto</dt>
            <dd className="num">{formatCents(gross ?? 0)}</dd>
          </div>
          <div>
            <dt>Proventos e adiantamentos</dt>
            <dd className="num pos">+ {formatCents(earnings)}</dd>
          </div>
          <div>
            <dt>Descontos</dt>
            <dd className="num neg">− {formatCents(deductions)}</dd>
          </div>
          <div className={styles.net}>
            <dt>Líquido</dt>
            <dd className={`num ${net > 0 ? "pos" : "neg"}`}>{formatCents(net)}</dd>
          </div>
        </dl>
        {submitted && errors.net && <InlineError>{errors.net}</InlineError>}

        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {payslip ? "Salvar" : "Criar holerite"}
          </Button>
          {payslip && (
            <ConfirmDelete
              question="Excluir o holerite e a receita dele?"
              isPending={remove.isPending}
              onConfirm={() => {
                save.reset();
                remove.mutate(payslip.id, { onSuccess: onDeleted });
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
          O líquido vira a receita {payDate ? `de ${formatDate(payDate)}` : "do dia do pagamento"}
          {account ? `, na conta ${account.name}` : ""}; ela muda junto com o holerite.
          {payslip && (
            <>
              {" "}
              <Link
                to={`/transactions?from=${payslip.payDate}&to=${payslip.payDate}&type=Income&account=${payslip.accountId}`}
              >
                Ver o lançamento
              </Link>
            </>
          )}
        </PanelNote>
      </form>
    </SidePanel>
  );
}
