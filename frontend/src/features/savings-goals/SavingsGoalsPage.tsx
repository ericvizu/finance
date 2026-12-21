import { useState, type FormEvent } from "react";
import { HandCoins, Info, PiggyBank, Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { ComboBox } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { Panel } from "../../components/ui/Panel";
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatDate, monthName, todayIso } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import { useAccounts, useSaveAccount, type Account } from "../accounts/accountsApi";
import {
  useDeleteSavingsGoal,
  useMoveSavings,
  useSaveSavingsGoal,
  useSavingsGoals,
  type SavingsGoal,
} from "./savingsGoalsApi";
import styles from "./SavingsGoalsPage.module.css";

const NEW = "new";

// "2027-03-10" → "Março de 2027" (o prazo vale pelo mês)
const monthOf = (iso: string) => `${monthName(Number(iso.slice(5, 7)))} de ${iso.slice(0, 4)}`;

type TargetMode = "target" | "saving";
const TARGET_MODES = [
  { value: "target", label: "Com meta" },
  { value: "saving", label: "Só guardando" },
] as const;

// Cofrinhos (Porta, Presentes, a reserva): o quanto já tem e, com meta, quanto falta e quanto guardar por mês até o
// prazo; sem meta, só vai guardando
export default function SavingsGoalsPage() {
  const goals = useSavingsGoals();
  const accounts = useAccounts();
  const [selected, setSelected] = useState<string | null>(null);
  const list = goals.data ?? [];
  const goal = list.find((g) => g.accountId === selected);
  // Conta ou Dinheiro: de onde sai o que é guardado, e onde pode ficar um cofrinho
  const ownAccounts = (accounts.data ?? []).filter((a) => a.type === "Bank" || a.type === "Cash");
  const isGoalAccount = (id: string) => list.some((g) => g.accountId === id);

  let panel;
  if (selected === NEW) {
    panel = (
      <NewGoalPanel
        accounts={ownAccounts.filter((a) => !list.some((g) => g.accountId === a.id))}
        onClose={() => setSelected(null)}
        onSaved={setSelected}
      />
    );
  } else if (goal) {
    panel = (
      <GoalPanel
        key={goal.accountId}
        goal={goal}
        // As contas comuns primeiro (a primeira é a sugerida em "Sai de" e "Vai para"), depois os outros cofrinhos
        accounts={ownAccounts
          .filter((a) => a.id !== goal.accountId)
          .sort((a, b) => Number(isGoalAccount(a.id)) - Number(isGoalAccount(b.id)))}
        onClose={() => setSelected(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Cofrinho" idle>
        <PanelNote>
          Clique num cofrinho para guardar ou tirar dinheiro, ou mudar a meta, ou crie um em Novo cofrinho.
        </PanelNote>
      </SidePanel>
    );
  }

  const totalSaved = list.reduce((sum, g) => sum + g.balance, 0);

  return (
    <>
      <PageHeader
        section="Planejamento"
        title="Cofrinhos"
        actions={
          <Button variant="primary" onPress={() => setSelected(NEW)}>
            <Plus size={16} aria-hidden />
            Novo cofrinho
          </Button>
        }
      />
      <SidePanelLayout panel={panel}>
        <Panel
          title="Cofrinhos"
          subtitle={goals.data && (list.length === 0 ? "nenhum ainda" : `${formatCents(totalSaved)} guardados`)}
        >
          {goals.isPending ? (
            <LoadingState />
          ) : goals.isError ? (
            <ErrorState message={errorMessage(goals.error)} onRetry={() => goals.refetch()} />
          ) : (
            <DataTable
              aria-label="Cofrinhos"
              selectionMode="single"
              disallowEmptySelection
              selectedKeys={goal ? [goal.accountId] : []}
              onSelectionChange={(keys) => {
                const [id] = keys === "all" ? [] : [...keys];
                if (id !== undefined) setSelected(String(id));
              }}
            >
              <TableHeader>
                <Column isRowHeader>Cofrinho</Column>
                <Column>Progresso</Column>
                <Column align="end">Guardado</Column>
                <Column align="end">Meta</Column>
                <Column align="end">Por mês</Column>
              </TableHeader>
              <TableBody
                items={list}
                renderEmptyState={() => "Nenhum cofrinho ainda. Crie o primeiro em Novo cofrinho."}
              >
                {(g) => (
                  <Row id={g.accountId}>
                    <Cell>
                      <span className={styles.name}>{g.accountName}</span>
                      {g.targetDate && <span className={styles.sub}>até {monthOf(g.targetDate).toLowerCase()}</span>}
                    </Cell>
                    <Cell>
                      {g.progress == null ? <span className="muted">só guardando</span> : <ProgressBar goal={g} />}
                    </Cell>
                    <Cell numeric align="end">
                      {formatCents(g.balance)}
                    </Cell>
                    <Cell numeric align="end">
                      {g.targetAmount == null ? <span className="muted">—</span> : formatCents(g.targetAmount)}
                    </Cell>
                    <Cell numeric align="end">
                      {g.targetAmount == null ? (
                        <span className="muted">—</span>
                      ) : g.reached ? (
                        <span className="pos">chegou</span>
                      ) : g.monthlyNeeded != null ? (
                        formatCents(g.monthlyNeeded)
                      ) : (
                        <span className="muted">sem prazo</span>
                      )}
                    </Cell>
                  </Row>
                )}
              </TableBody>
            </DataTable>
          )}
          <p className={styles.note}>
            <Info size={14} aria-hidden />
            <span>
              Um cofrinho é uma conta separada para guardar: o que tem nele é o saldo da conta. Guardar ou tirar
              dinheiro não conta como receita nem despesa e, por padrão, vem de fora do app (nenhuma outra conta muda);
              se escolher uma conta sua, o dinheiro sai dela ou vai para ela. Ele pode ter uma meta ou só ir guardando;
              com meta e prazo, o app calcula quanto guardar por mês.
            </span>
          </p>
        </Panel>
      </SidePanelLayout>
    </>
  );
}

// Só para cofrinho com meta
function ProgressBar({ goal }: { goal: SavingsGoal }) {
  const progress = goal.progress ?? 0;
  const width = Math.max(0, Math.min(100, progress));
  return (
    <span className={styles.progress}>
      <span className={styles.bar} aria-hidden>
        <span className={styles.fill} data-reached={goal.reached || undefined} style={{ width: `${width}%` }} />
      </span>
      <span className="num">{progress.toLocaleString("pt-BR", { maximumFractionDigits: 1 })}%</span>
    </span>
  );
}

// O que vai para a API: só guardando manda meta e prazo vazios
const targetInput = (mode: TargetMode, amount: number | null, date: string | null) =>
  mode === "target" ? { targetAmount: amount!, targetDate: date } : { targetAmount: null, targetDate: null };

// "Com meta | Só guardando", ao criar e ao editar
function TargetModeControl({ value, onChange }: { value: TargetMode; onChange: (value: TargetMode) => void }) {
  return <SegmentedControl aria-label="Meta do cofrinho" options={TARGET_MODES} value={value} onChange={onChange} />;
}

// Meta e prazo, os mesmos campos ao criar e ao editar (só com meta)
function GoalFields(props: {
  amount: number | null;
  onAmount: (value: number | null) => void;
  date: string | null;
  onDate: (value: string | null) => void;
  onDatePending: (pending: boolean) => void;
  errors: { amount?: string; date?: string };
}) {
  return (
    <>
      <MoneyField
        label="Meta"
        value={props.amount}
        onChange={props.onAmount}
        isRequired
        errorMessage={props.errors.amount}
      />
      <DateField
        label="Prazo"
        description="Opcional. Só o mês importa."
        value={props.date}
        onChange={props.onDate}
        onPendingChange={props.onDatePending}
        errorMessage={props.errors.date}
      />
    </>
  );
}

type Mode = "new" | "existing";
const MODES = [
  { value: "new", label: "Conta nova" },
  { value: "existing", label: "Conta que já existe" },
] as const;

// Novo cofrinho: cria a conta (com o que já está guardado) ou usa uma conta que já existe, com meta ou só guardando
function NewGoalPanel({
  accounts,
  onClose,
  onSaved,
}: {
  accounts: Account[];
  onClose: () => void;
  onSaved: (accountId: string) => void;
}) {
  const [mode, setMode] = useState<Mode>("new");
  const [name, setName] = useState("");
  const [initial, setInitial] = useState<number | null>(null);
  const [accountId, setAccountId] = useState<string | null>(null);
  const [targetMode, setTargetMode] = useState<TargetMode>("target");
  const [amount, setAmount] = useState<number | null>(null);
  const [date, setDate] = useState<string | null>(null);
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const saveAccount = useSaveAccount();
  const saveGoal = useSaveSavingsGoal();

  const errors = {
    name: mode === "new" ? nameError(name, 3) : undefined,
    account: mode === "existing" && !accountId ? "Escolha a conta." : undefined,
    amount: targetMode === "saving" || amount ? undefined : "Informe a meta.",
    date: targetMode === "target" && datePending ? "Data inválida." : undefined,
  };

  async function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    if (Object.values(errors).some(Boolean)) return;
    try {
      const id =
        mode === "new"
          ? (await saveAccount.mutateAsync({ input: { name, type: "Bank", initialBalance: initial ?? 0 } })).id
          : accountId!;
      await saveGoal.mutateAsync({ accountId: id, input: targetInput(targetMode, amount, date) });
      onSaved(id);
    } catch {
      // o erro aparece pelo error de cada mutation
    }
  }

  const error = saveAccount.error ?? saveGoal.error;
  return (
    <SidePanel title="Novo cofrinho" badge="criando" onClose={onClose}>
      <form onSubmit={submit} noValidate className={styles.form}>
        <SegmentedControl aria-label="Conta do cofrinho" options={MODES} value={mode} onChange={setMode} />
        <FormGrid>
          {mode === "new" ? (
            <>
              <TextField
                label="Nome"
                value={name}
                onChange={setName}
                isRequired
                autoFocus
                maxLength={100}
                placeholder="Ex.: Porta, Presentes"
                errorMessage={submitted ? errors.name : undefined}
              />
              <MoneyField label="Já guardado" value={initial} onChange={setInitial} />
            </>
          ) : (
            <ComboBox
              label="Conta"
              options={accounts.map((a) => ({ id: a.id, name: a.name }))}
              value={accountId}
              onChange={setAccountId}
              placeholder="Buscar conta…"
              isRequired
              errorMessage={submitted ? errors.account : undefined}
            />
          )}
        </FormGrid>
        <TargetModeControl value={targetMode} onChange={setTargetMode} />
        {targetMode === "target" ? (
          <FormGrid>
            <GoalFields
              amount={amount}
              onAmount={setAmount}
              date={date}
              onDate={setDate}
              onDatePending={setDatePending}
              errors={submitted ? errors : {}}
            />
          </FormGrid>
        ) : (
          <PanelNote>Sem meta: o cofrinho mostra só quanto tem e quanto entrou no mês.</PanelNote>
        )}
        {error && <InlineError>{errorMessage(error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={saveAccount.isPending || saveGoal.isPending}>
            <PiggyBank size={14} aria-hidden />
            Criar cofrinho
          </Button>
        </PanelActions>
        {mode === "new" && (
          <PanelNote>O cofrinho é criado como uma conta e aparece também em Contas e nos lançamentos.</PanelNote>
        )}
      </form>
    </SidePanel>
  );
}

// Um cofrinho: guardar (transferência para ele), pôr, mudar ou tirar a meta, ou tirar a conta dos cofrinhos
function GoalPanel({ goal, accounts, onClose }: { goal: SavingsGoal; accounts: Account[]; onClose: () => void }) {
  const [targetMode, setTargetMode] = useState<TargetMode>(goal.targetAmount == null ? "saving" : "target");
  const [amount, setAmount] = useState<number | null>(goal.targetAmount);
  const [date, setDate] = useState<string | null>(goal.targetDate);
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveSavingsGoal();
  const remove = useDeleteSavingsGoal();

  const errors = {
    amount: targetMode === "saving" || amount ? undefined : "Informe a meta.",
    date: targetMode === "target" && datePending ? "Data inválida." : undefined,
  };

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    remove.reset();
    if (Object.values(errors).some(Boolean)) return;
    save.mutate(
      { accountId: goal.accountId, input: targetInput(targetMode, amount, date) },
      { onSuccess: () => setSaved(true) },
    );
  }

  return (
    <SidePanel title={goal.accountName} badge="Cofrinho" onClose={onClose}>
      <dl className={styles.summary}>
        <dt>Guardado</dt>
        <dd className="num">{formatCents(goal.balance)}</dd>
        {goal.remaining != null && (
          <>
            <dt>Falta</dt>
            <dd className="num">
              {goal.reached ? <span className="pos">chegou na meta</span> : formatCents(goal.remaining)}
            </dd>
          </>
        )}
        <dt>Guardado este mês</dt>
        <dd className="num">{formatCents(goal.savedThisMonth)}</dd>
        {goal.monthlyNeeded != null && goal.targetDate && (
          <>
            <dt>Por mês até {monthOf(goal.targetDate).toLowerCase()}</dt>
            <dd className="num">
              {formatCents(goal.monthlyNeeded)}
              <span className={styles.sub}>
                {goal.monthsLeft} {goal.monthsLeft === 1 ? "mês" : "meses"}, contando este
              </span>
            </dd>
          </>
        )}
      </dl>
      {goal.progress != null && <ProgressBar goal={goal} />}

      <StashSection goal={goal} accounts={accounts} />

      <form onSubmit={submit} noValidate className={`${styles.form} ${styles.section}`}>
        <h3 className={styles.sectitle}>Meta</h3>
        <TargetModeControl
          value={targetMode}
          onChange={(v) => {
            setTargetMode(v);
            setSaved(false);
          }}
        />
        {targetMode === "target" ? (
          <FormGrid>
            <GoalFields
              amount={amount}
              onAmount={(v) => {
                setAmount(v);
                setSaved(false);
              }}
              date={date}
              onDate={(v) => {
                setDate(v);
                setSaved(false);
              }}
              onDatePending={setDatePending}
              errors={submitted ? errors : {}}
            />
          </FormGrid>
        ) : (
          goal.targetAmount != null && (
            <PanelNote>Ao salvar, a meta e o prazo saem e o cofrinho fica só guardando. O dinheiro não muda.</PanelNote>
          )
        )}
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            Salvar
          </Button>
          <ConfirmDelete
            label="Tirar dos cofrinhos"
            question="Tirar dos cofrinhos? A conta e o dinheiro ficam."
            isPending={remove.isPending}
            onConfirm={() => {
              save.reset();
              remove.mutate(goal.accountId, { onSuccess: onClose });
            }}
          />
          {saved && !save.isPending && (
            <span className={styles.saved} role="status">
              Salvo.
            </span>
          )}
        </PanelActions>
        {remove.isError && <InlineError>{errorMessage(remove.error)}</InlineError>}
        {goal.targetDate && <div className={styles.meta}>Prazo salvo: {formatDate(goal.targetDate)}</div>}
      </form>
    </SidePanel>
  );
}

type Direction = "in" | "out";
// Opção da lista "Sai de" / "Vai para": dinheiro de fora do app (servidor usa a conta escondida "Fora do app")
const OUTSIDE_APP = "outside";

const DIRECTIONS = [
  { value: "in", label: "Guardar" },
  { value: "out", label: "Tirar" },
] as const;

// Guardar ou tirar: uma transferência entre o cofrinho e "Fora do app" ou uma conta sua (não é receita nem despesa). Guardar começa com
// o valor do mês (ou o que falta); tirar não passa do que tem no cofrinho
function StashSection({ goal, accounts }: { goal: SavingsGoal; accounts: Account[] }) {
  const suggested = goal.monthlyNeeded ?? (goal.remaining || null);
  const [direction, setDirection] = useState<Direction>("in");
  const [amount, setAmount] = useState<number | null>(suggested);
  // A outra conta: de onde sai (guardar) ou para onde vai (tirar). Começa em "Fora do app": o dinheiro entra ou sai
  // do cofrinho sem mexer em nenhuma conta que o app acompanha
  const [otherId, setOtherId] = useState<string>(OUTSIDE_APP);
  const [date, setDate] = useState<string | null>(todayIso());
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const save = useMoveSavings();

  const isOut = direction === "out";
  const errors = {
    amount: !amount
      ? "Informe o valor."
      : isOut && amount > goal.balance
        ? `O cofrinho tem ${formatCents(Math.max(0, goal.balance))}.`
        : undefined,
    date: datePending ? "Data inválida." : date ? undefined : "Informe a data.",
  };

  function changeDirection(next: Direction) {
    setDirection(next);
    setAmount(next === "in" ? suggested : null);
    setSubmitted(false);
    save.reset();
  }

  function submit() {
    setSubmitted(true);
    if (Object.values(errors).some(Boolean)) return;
    save.mutate(
      {
        accountId: goal.accountId,
        input: {
          amount: amount!,
          date: date!,
          withdraw: isOut,
          otherAccountId: otherId === OUTSIDE_APP ? null : otherId,
        },
      },
      {
        onSuccess: () => {
          setSubmitted(false);
          setAmount(null);
        },
      },
    );
  }

  return (
    <section className={`${styles.form} ${styles.section}`} aria-label="Guardar ou tirar">
      <h3 className={styles.sectitle}>Movimentar</h3>
      <SegmentedControl
        aria-label="Guardar ou tirar do cofrinho"
        options={DIRECTIONS}
        value={direction}
        onChange={changeDirection}
      />
      <FormGrid>
        <MoneyField
          label="Valor"
          value={amount}
          onChange={setAmount}
          isRequired
          errorMessage={submitted ? errors.amount : undefined}
        />
        <ComboBox
          label={isOut ? "Vai para" : "Sai de"}
          options={[{ id: OUTSIDE_APP, name: "Fora do app" }, ...accounts.map((a) => ({ id: a.id, name: a.name }))]}
          value={otherId}
          // Apagar a escolha volta para "Fora do app"
          onChange={(id) => setOtherId(id ?? OUTSIDE_APP)}
          placeholder="Buscar conta…"
          isRequired
          description={
            otherId === OUTSIDE_APP
              ? "Nenhuma outra conta muda: só o cofrinho."
              : isOut
                ? "O dinheiro entra nessa conta."
                : "O dinheiro sai dessa conta."
          }
        />
        <DateField
          label="Data"
          value={date}
          onChange={setDate}
          onPendingChange={setDatePending}
          isRequired
          errorMessage={submitted ? errors.date : undefined}
        />
      </FormGrid>
      {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
      <PanelActions>
        <Button size="sm" onPress={submit} isPending={save.isPending}>
          {isOut ? <HandCoins size={14} aria-hidden /> : <PiggyBank size={14} aria-hidden />}
          {isOut ? "Tirar" : "Guardar"}
        </Button>
        {save.isSuccess && (
          <span className={styles.saved} role="status">
            {isOut ? "Tirado." : "Guardado."}
          </span>
        )}
      </PanelActions>
    </section>
  );
}
