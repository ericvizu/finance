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
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import {
  ACCOUNT_TYPES,
  accountTypeLabel,
  useAccountBalances,
  useAccounts,
  useDeleteAccount,
  useSaveAccount,
  type Account,
  type AccountType,
} from "./accountsApi";
import { finishQuickCreate, readQuickCreate } from "../transactions/quickDraftStore";
import { QuickCreateBanner } from "../transactions/QuickCreateBanner";
import styles from "./AccountsPage.module.css";

const NEW = "new";

// Cadastro de contas e cartões: lista com saldo atual à esquerda, edição no painel à direita
export default function AccountsPage() {
  const accounts = useAccounts();
  // Pessoas também são contas, mas ficam na tela Pessoas
  const list = (accounts.data ?? []).filter((a) => a.type !== "Person");
  const balances = useAccountBalances(list.map((a) => a.id));
  const balanceKey = JSON.stringify(balances);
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
        key={current.id}
        account={current}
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
                dependencies={[balanceKey]}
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
                        <span className="muted">{accountTypeLabel(account.type)}</span>
                      </Cell>
                      <Cell numeric align="end">
                        {formatCents(account.initialBalance)}
                      </Cell>
                      <Cell numeric align="end">
                        {balance === undefined ? (
                          <span className="muted">…</span>
                        ) : (
                          <span className={balance < 0 ? "neg" : undefined}>{formatCents(balance)}</span>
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
  /** Nome já preenchido na criação */
  defaultName?: string;
  /** Aberto pelo lançamento rápido: salvar (ou cancelar) volta para ele */
  fromQuick?: boolean;
  onClose: () => void;
  onSaved: (id: string) => void;
  onDeleted?: () => void;
}

// Criar (sem account) ou editar uma conta
function AccountPanel({ account, defaultName = "", fromQuick, onClose, onSaved, onDeleted }: AccountPanelProps) {
  const [name, setName] = useState(account?.name ?? defaultName);
  const [type, setType] = useState<AccountType | null>(account?.type ?? null);
  const [initialBalance, setInitialBalance] = useState<number | null>(account?.initialBalance ?? null);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveAccount();
  const remove = useDeleteAccount();

  const errors = {
    name: nameError(name, 3),
    type: type ? undefined : "Escolha o tipo.",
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
    // Um erro antigo da exclusão não vale mais
    remove.reset();
    if (errors.name || errors.type || !type) return;
    save.mutate(
      { id: account?.id, input: { name, type, initialBalance: initialBalance ?? 0 } },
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
            description="Quanto a conta tinha ao entrar no app. Pode ser negativo."
          />
        </FormGrid>
        {type === "CreditCard" && (
          <PanelNote>Limite, fechamento e vencimento do cartão chegam na Fase 2, junto com a fatura.</PanelNote>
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
        {account && <PanelNote>Conta com lançamentos não pode ser excluída: o histórico se perderia.</PanelNote>}
      </form>
    </SidePanel>
  );
}
