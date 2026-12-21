import { useState, type FormEvent } from "react";
import { useLocation, useNavigate } from "react-router";
import { Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { Panel } from "../../components/ui/Panel";
import { Select } from "../../components/ui/Select";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatDate } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import {
  ACCOUNT_TYPES,
  accountTypeLabel,
  useAccountBalances,
  useAccounts,
  useCreditCards,
  useDeleteAccount,
  useSaveAccount,
  type Account,
  type AccountType,
  type CreditCard,
} from "./accountsApi";
import { finishQuickCreate, readQuickCreate } from "../transactions/quickDraftStore";
import { QuickCreateBanner } from "../transactions/QuickCreateBanner";
import styles from "./AccountsPage.module.css";

const NEW = "new";

const DUE_DAYS = Array.from({ length: 31 }, (_, i) => ({ value: String(i + 1), label: `dia ${i + 1}` }));
const CLOSING_DAYS = Array.from({ length: 28 }, (_, i) => ({
  value: String(i + 1),
  label: `${i + 1} ${i === 0 ? "dia" : "dias"} antes do vencimento`,
}));
// Como contar esses dias: corridos (todo dia conta) ou úteis (sem sábados, domingos e feriados bancários)
const CLOSING_COUNT = [
  { value: "calendar", label: "Dias corridos" },
  { value: "business", label: "Dias úteis" },
];

// Cadastro de contas e cartões: lista com saldo atual à esquerda, edição no painel à direita
export default function AccountsPage() {
  const accounts = useAccounts();
  // Pessoas também são contas, mas ficam na tela Pessoas
  const list = (accounts.data ?? []).filter((a) => a.type !== "Person");
  const balances = useAccountBalances(list.map((a) => a.id));
  const balanceKey = JSON.stringify(balances);
  const creditCards = useCreditCards();
  const cards = creditCards.data ?? {};
  // "Criar …" no lançamento rápido abre direto a criação, com o nome digitado
  const location = useLocation();
  const navigate = useNavigate();
  const quickCreate = readQuickCreate(location.state);
  const [selected, setSelected] = useState<string | null>(quickCreate ? NEW : null);
  const backToQuick = () => quickCreate && navigate(quickCreate.returnTo, { state: { focusQuick: true } });
  const current = list.find((a) => a.id === selected);

  let panel;
  if (selected === NEW) {
    panel = quickCreate ? (
      <AccountPanel
        key={NEW}
        defaultName={quickCreate.name}
        fromQuick
        onClose={backToQuick}
        onSaved={(id) => {
          finishQuickCreate("accountId", id);
          backToQuick();
        }}
      />
    ) : (
      <AccountPanel key={NEW} onClose={() => setSelected(null)} onSaved={setSelected} />
    );
  } else if (current) {
    panel = (
      <AccountPanel
        // Os dados do cartão chegam depois da lista: o formulário recomeça uma vez quando eles chegam
        key={`${current.id}:${creditCards.isPending}`}
        account={current}
        card={cards[current.id]}
        cardPending={creditCards.isPending}
        onClose={() => setSelected(null)}
        onSaved={setSelected}
        onDeleted={() => setSelected(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Conta" idle>
        <PanelNote>Clique numa conta para editar, ou crie uma em Nova conta.</PanelNote>
      </SidePanel>
    );
  }

  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Contas"
        actions={
          <Button variant="primary" onPress={() => setSelected(NEW)}>
            <Plus size={16} aria-hidden />
            Nova conta
          </Button>
        }
      />
      <SidePanelLayout panel={panel}>
        <Panel
          title="Cartões e contas"
          subtitle={accounts.data && `${list.length} ${list.length === 1 ? "conta" : "contas"}`}
        >
          {accounts.isPending ? (
            <LoadingState />
          ) : accounts.isError ? (
            <ErrorState message={errorMessage(accounts.error)} onRetry={() => accounts.refetch()} />
          ) : (
            <DataTable
              aria-label="Contas"
              selectionMode="single"
              disallowEmptySelection
              selectedKeys={current ? [current.id] : []}
              onSelectionChange={(keys) => {
                const [id] = keys === "all" ? [] : [...keys];
                if (id !== undefined) setSelected(String(id));
              }}
            >
              <TableHeader>
                <Column isRowHeader>Conta</Column>
                <Column>Tipo</Column>
                <Column align="end">Saldo inicial</Column>
                <Column align="end">Saldo atual</Column>
              </TableHeader>
              <TableBody
                items={list}
                // As linhas ficam em cache pelo item: o saldo, que chega depois, precisa avisar que mudou
                dependencies={[balanceKey, creditCards.data]}
                renderEmptyState={() => "Nenhuma conta ainda. Crie a primeira em Nova conta."}
              >
                {(account) => {
                  const balance = balances[account.id];
                  return (
                    <Row id={account.id}>
                      <Cell>
                        <span className={styles.name}>{account.name}</span>
                      </Cell>
                      <Cell>
                        <span className="muted">
                          {accountTypeLabel(account.type)}
                          {cards[account.id] && ` · vence dia ${cards[account.id].dueDay}`}
                        </span>
                      </Cell>
                      <Cell numeric align="end">
                        {formatCents(account.initialBalance)}
                      </Cell>
                      <Cell numeric align="end">
                        {balance === undefined ? (
                          <span className="muted">…</span>
                        ) : (
                          <>
                            <span className={balance.balance < 0 ? "neg" : undefined}>
                              {formatCents(balance.balance)}
                            </span>
                            {balance.upcoming !== 0 && (
                              <span className={styles.upcoming}>
                                {balance.upcoming > 0 ? "+" : "−"} {formatCents(Math.abs(balance.upcoming))}{" "}
                                {account.type === "CreditCard" ? "em parcelas futuras" : "depois de hoje"}
                              </span>
                            )}
                          </>
                        )}
                      </Cell>
                    </Row>
                  );
                }}
              </TableBody>
            </DataTable>
          )}
        </Panel>
      </SidePanelLayout>
    </>
  );
}

interface AccountPanelProps {
  account?: Account;
  /** Limite e datas salvos do cartão (só cartão de crédito) */
  card?: CreditCard;
  /** Os cartões ainda estão carregando: não dá para saber se esta conta tem dados de cartão */
  cardPending?: boolean;
  /** Nome já preenchido na criação */
  defaultName?: string;
  /** Aberto pelo lançamento rápido: salvar (ou cancelar) volta para ele */
  fromQuick?: boolean;
  onClose: () => void;
  onSaved: (id: string) => void;
  onDeleted?: () => void;
}

// Criar (sem account) ou editar uma conta
function AccountPanel({
  account,
  card,
  cardPending,
  defaultName = "",
  fromQuick,
  onClose,
  onSaved,
  onDeleted,
}: AccountPanelProps) {
  const [name, setName] = useState(account?.name ?? defaultName);
  const [type, setType] = useState<AccountType | null>(account?.type ?? null);
  const [initialBalance, setInitialBalance] = useState<number | null>(account?.initialBalance ?? null);
  // Cartão: os três juntos, ou nenhum (cartão sem limite e datas ainda)
  const [creditLimit, setCreditLimit] = useState<number | null>(card?.creditLimit ?? null);
  const [dueDay, setDueDay] = useState<number | null>(card?.dueDay ?? null);
  const [closingDays, setClosingDays] = useState<number | null>(card?.closingDaysBeforeDue ?? null);
  const [businessDays, setBusinessDays] = useState(card?.closingInBusinessDays ?? false);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveAccount();
  const remove = useDeleteAccount();

  const isCard = type === "CreditCard";
  const cardFields = [creditLimit, dueDay, closingDays];
  const partialCard = isCard && cardFields.some((v) => v !== null) && cardFields.some((v) => v === null);
  const missing = (value: number | null) =>
    partialCard && value === null ? "Preencha os três dados do cartão, ou deixe os três vazios." : undefined;
  const errors = {
    name: nameError(name, 3),
    type: type ? undefined : "Escolha o tipo.",
    creditLimit:
      missing(creditLimit) ??
      (creditLimit !== null && creditLimit <= 0 ? "O limite precisa ser maior que zero." : undefined),
    dueDay: missing(dueDay),
    closingDays: missing(closingDays),
  };
  const hasErrors = Object.values(errors).some(Boolean);
  const edit =
    <T,>(setter: (value: T) => void) =>
    (value: T) => {
      setter(value);
      setSaved(false);
    };

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    // Um erro antigo da exclusão não vale mais
    remove.reset();
    if (hasErrors || !type) return;
    const cardInput =
      creditLimit !== null && dueDay !== null && closingDays !== null
        ? { creditLimit, dueDay, closingDaysBeforeDue: closingDays, closingInBusinessDays: businessDays }
        : null;
    save.mutate(
      {
        id: account?.id,
        input: { name, type, initialBalance: initialBalance ?? 0 },
        card: isCard ? cardInput : null,
        hadCard: card !== undefined,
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
      title={account ? account.name : "Nova conta"}
      badge={account ? accountTypeLabel(account.type) : undefined}
      onClose={onClose}
    >
      <form onSubmit={submit} noValidate className={styles.form}>
        {fromQuick && <QuickCreateBanner name={name} />}
        <FormGrid>
          <TextField
            label="Nome"
            value={name}
            onChange={edit(setName)}
            isRequired
            autoFocus={!account}
            maxLength={100}
            errorMessage={submitted ? errors.name : undefined}
          />
          <Select
            label="Tipo"
            options={ACCOUNT_TYPES}
            value={type === "Person" ? null : type}
            onChange={edit(setType)}
            placeholder="Escolha o tipo…"
            isRequired
            errorMessage={submitted ? errors.type : undefined}
          />
          <MoneyField
            label="Saldo inicial"
            value={initialBalance}
            onChange={edit(setInitialBalance)}
            allowNegative
            description="O saldo da conta no dia em que você começou a usar o app (pode ser negativo)."
          />
        </FormGrid>
        {isCard && (
          <>
            <FormGrid>
              <MoneyField
                label="Limite"
                value={creditLimit}
                onChange={edit(setCreditLimit)}
                isDisabled={cardPending}
                errorMessage={submitted ? errors.creditLimit : undefined}
              />
              <Select
                label="Vencimento"
                options={DUE_DAYS}
                value={dueDay === null ? null : String(dueDay)}
                onChange={(value) => edit(setDueDay)(value ? Number(value) : null)}
                placeholder="Dia da fatura…"
                isDisabled={cardPending}
                description={dueDay !== null && dueDay > 28 ? "Em meses mais curtos, vence no último dia." : undefined}
                errorMessage={submitted ? errors.dueDay : undefined}
              />
              <Select
                label="Fechamento"
                options={CLOSING_DAYS}
                value={closingDays === null ? null : String(closingDays)}
                onChange={(value) => edit(setClosingDays)(value ? Number(value) : null)}
                placeholder="Quantos dias antes…"
                isDisabled={cardPending}
                description="Quantos dias antes do vencimento a fatura fecha. Ex.: vence dia 5 e fecha 7 dias antes. A data real se ajusta em Faturas."
                errorMessage={submitted ? errors.closingDays : undefined}
              />
              <Select
                label="Contados em"
                options={CLOSING_COUNT}
                value={businessDays ? "business" : "calendar"}
                onChange={(value) => value && edit(setBusinessDays)(value === "business")}
                isDisabled={cardPending}
                description={
                  businessDays
                    ? "Pula sábados, domingos e feriados bancários. Ex.: vence terça 05/01 e fecha 4 dias úteis antes = 29/12."
                    : undefined
                }
              />
            </FormGrid>
            {card && (
              <PanelNote>
                Fatura aberta agora (estimativa): fecha em{" "}
                <b className="num">{formatDate(card.estimatedClosingDate)}</b> e vence em{" "}
                <b className="num">{formatDate(card.estimatedDueDate)}</b>. Compras feitas no dia do fechamento já
                entram na fatura seguinte.
              </PanelNote>
            )}
          </>
        )}
        {account?.type === "CreditCard" && card && !isCard && (
          <PanelNote>Ao salvar com outro tipo, o limite e as datas do cartão são apagados.</PanelNote>
        )}
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {account ? "Salvar" : fromQuick ? "Salvar e voltar ao lançamento" : "Criar conta"}
          </Button>
          {fromQuick && (
            <Button size="sm" onPress={onClose}>
              Cancelar e voltar
            </Button>
          )}
          {account && (
            <ConfirmDelete
              question="Excluir esta conta?"
              isPending={remove.isPending}
              onConfirm={() => {
                save.reset();
                remove.mutate(account.id, { onSuccess: onDeleted });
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
        {account && (
          <PanelNote>Uma conta com lançamentos não pode ser excluída, para não perder o histórico.</PanelNote>
        )}
      </form>
    </SidePanel>
  );
}
