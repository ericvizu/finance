import { useState, type FormEvent, type ReactNode } from "react";
import { ChevronLeft, ChevronRight, Info, Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button, IconButton } from "../../components/ui/Button";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import { useAccounts, useDeleteAccount, useSaveAccount, type Account } from "../accounts/accountsApi";
import { usePeopleBalance, type PersonBalance } from "../month/summaryApi";
import { useMonthParam } from "../month/useMonthParam";
import { useCategoryLookup, type CategoryLookup } from "../transactions/categoryLookup";
import { BalanceText } from "./BalanceText";
import { PersonStatement } from "./PersonStatement";
import { SettleSection } from "./SettleSection";
import styles from "./PeoplePage.module.css";

const NEW = "new";

// Pessoas (contas do tipo Pessoa): o acerto do mês de cada uma à esquerda; à direita o nome e o que entrou
// na conta dela no mês, item por item
export default function PeoplePage() {
  const { year, month, from, to, label, current, shift, goToCurrent } = useMonthParam();
  const people = usePeopleBalance(year, month);
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const [selected, setSelected] = useState<string | null>(null);
  const list = people.data ?? [];
  const person = list.find((p) => p.accountId === selected);
  const account = accounts.data?.find((a) => a.id === selected);
  // O pix sai de (ou entra em) uma conta sua: pessoa e cartão de crédito ficam de fora
  const ownAccounts = (accounts.data ?? [])
    .filter((a) => a.type === "Bank" || a.type === "Cash")
    .map((a) => ({ id: a.id, name: a.name }));

  let panel;
  if (selected === NEW) {
    panel = <PersonPanel key={NEW} onClose={() => setSelected(null)} onSaved={setSelected} />;
  } else if (person && account) {
    panel = (
      <PersonPanel
        key={account.id}
        account={account}
        onClose={() => setSelected(null)}
        onSaved={setSelected}
        onDeleted={() => setSelected(null)}
      >
        <SettleSection key={`${person.accountId}-${year}-${month}`} person={person} accountOptions={ownAccounts} />
        <MonthStatement person={person} from={from} to={to} label={label} categories={categories} />
      </PersonPanel>
    );
  } else {
    panel = (
      <SidePanel title="Pessoa" idle>
        <PanelNote>Clique numa pessoa para ver o mês dela, ou crie uma em Nova pessoa.</PanelNote>
      </SidePanel>
    );
  }

  const pending = list.filter((p) => p.pending !== 0).length;

  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Pessoas"
        actions={
          <Button variant="primary" onPress={() => setSelected(NEW)}>
            <Plus size={16} aria-hidden />
            Nova pessoa
          </Button>
        }
      />
      <SidePanelLayout panel={panel}>
        <Panel
          title={`Acertos de ${label.toLowerCase()}`}
          subtitle={
            people.data &&
            (list.length === 0 ? "ninguém ainda" : pending === 0 ? "tudo acertado" : `${pending} com pendência`)
          }
          actions={
            <div className={styles.monthNav}>
              <IconButton label="Mês anterior" size="sm" onPress={() => shift(-1)}>
                <ChevronLeft size={14} />
              </IconButton>
              <IconButton label="Próximo mês" size="sm" onPress={() => shift(1)}>
                <ChevronRight size={14} />
              </IconButton>
              {!current && (
                <Button size="sm" onPress={goToCurrent}>
                  Mês atual
                </Button>
              )}
            </div>
          }
        >
          {people.isPending ? (
            <LoadingState />
          ) : people.isError ? (
            <ErrorState message={errorMessage(people.error)} onRetry={() => people.refetch()} />
          ) : (
            <DataTable
              aria-label="Pessoas"
              selectionMode="single"
              disallowEmptySelection
              selectedKeys={person ? [person.accountId] : []}
              onSelectionChange={(keys) => {
                const [id] = keys === "all" ? [] : [...keys];
                if (id !== undefined) setSelected(String(id));
              }}
            >
              <TableHeader>
                <Column isRowHeader>Pessoa</Column>
                <Column align="end">Pagou por você</Column>
                <Column align="end">Você pagou</Column>
                <Column align="end">Pix no mês</Column>
                <Column align="end">Pendente</Column>
                <Column align="end">Itens no mês</Column>
              </TableHeader>
              <TableBody items={list} renderEmptyState={() => "Nenhuma pessoa ainda. Crie a primeira em Nova pessoa."}>
                {(p) => (
                  <Row id={p.accountId}>
                    <Cell>
                      <span className={styles.name}>{p.name}</span>
                    </Cell>
                    <Cell numeric align="end">
                      {p.paidForYou ? formatCents(p.paidForYou) : <span className="muted">—</span>}
                    </Cell>
                    <Cell numeric align="end">
                      {p.youPaid ? formatCents(p.youPaid) : <span className="muted">—</span>}
                    </Cell>
                    <Cell numeric align="end">
                      {p.settled ? formatCents(Math.abs(p.settled)) : <span className="muted">—</span>}
                    </Cell>
                    <Cell numeric align="end">
                      <span className={styles.pendingCell}>
                        <BalanceText balance={p.pending} />
                        {p.carriedOver !== 0 && (
                          <span className={styles.sub}>com {formatCents(Math.abs(p.carriedOver))} de antes</span>
                        )}
                      </span>
                    </Cell>
                    <Cell numeric align="end">
                      <span className="muted">{p.paidForYouCount + p.youPaidCount}</span>
                    </Cell>
                  </Row>
                )}
              </TableBody>
            </DataTable>
          )}
          <p className={styles.note}>
            <Info size={14} aria-hidden />
            <span>
              Cada pessoa funciona como uma conta. Uma despesa na conta da Mãe (ela pagou por você) aumenta o que você
              deve a ela; uma receita na conta dela (você pagou por ela) diminui. O pendente soma o que ficou dos meses
              anteriores e desconta os pix já registrados (botão Registrar pix, no painel da pessoa).
            </span>
          </p>
        </Panel>
      </SidePanelLayout>
    </>
  );
}

function MonthStatement(props: {
  person: PersonBalance;
  from: string;
  to: string;
  label: string;
  categories: CategoryLookup;
}) {
  return (
    <section className={styles.month} aria-label={`${props.person.name} em ${props.label.toLowerCase()}`}>
      <h3 className={styles.sectitle}>{props.label}</h3>
      <PersonStatement {...props} />
    </section>
  );
}

interface PersonPanelProps {
  account?: Account;
  onClose: () => void;
  onSaved: (id: string) => void;
  onDeleted?: () => void;
  /** O mês da pessoa, embaixo do formulário */
  children?: ReactNode;
}

// Criar (sem account) ou renomear/excluir uma pessoa
function PersonPanel({ account, onClose, onSaved, onDeleted, children }: PersonPanelProps) {
  const [name, setName] = useState(account?.name ?? "");
  const [pixKey, setPixKey] = useState(account?.pixKey ?? "");
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveAccount();
  const remove = useDeleteAccount();
  const error = nameError(name, 3);

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    remove.reset();
    if (error) return;
    save.mutate(
      // Pessoa não tem saldo inicial: o que importa é o acerto de cada mês
      { id: account?.id, input: { name, type: "Person", initialBalance: account?.initialBalance ?? 0, pixKey } },
      {
        onSuccess: (result) => {
          setSaved(true);
          onSaved(result.id);
        },
      },
    );
  }

  return (
    <SidePanel title={account ? account.name : "Nova pessoa"} badge={account ? "Pessoa" : undefined} onClose={onClose}>
      <form onSubmit={submit} noValidate className={styles.form}>
        <FormGrid>
          <TextField
            label="Nome"
            value={name}
            onChange={(value) => {
              setName(value);
              setSaved(false);
            }}
            isRequired
            autoFocus={!account}
            maxLength={100}
            errorMessage={submitted ? error : undefined}
          />
          <TextField
            label="Chave pix"
            value={pixKey}
            onChange={(value) => {
              setPixKey(value);
              setSaved(false);
            }}
            maxLength={140}
            placeholder="CPF, celular, e-mail ou chave aleatória"
          />
        </FormGrid>
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {account ? "Salvar" : "Criar pessoa"}
          </Button>
          {account && (
            <ConfirmDelete
              question="Excluir esta pessoa?"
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
        {!account && (
          <PanelNote>
            Depois de criada, a pessoa aparece na lista de contas dos lançamentos: “remédio 30 mãe” vai para a conta
            dela.
          </PanelNote>
        )}
      </form>
      {children}
      {account && <PanelNote>Uma pessoa com lançamentos não pode ser excluída, para não perder o histórico.</PanelNote>}
    </SidePanel>
  );
}
