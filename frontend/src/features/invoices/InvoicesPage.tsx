import { Currency } from "../../components/ui/Currency";
import { useState, type FormEvent } from "react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { Panel } from "../../components/ui/Panel";
import { Select } from "../../components/ui/Select";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { FormGrid } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { addDays, formatDate, todayIso } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { useAccounts } from "../accounts/accountsApi";
import { SignedAmount } from "../transactions/SignedAmount";
import { useTransactions } from "../transactions/transactionsApi";
import { STATUS_LABELS, useInvoices, useUpdateInvoiceDates, usePayInvoice, type Invoice } from "./invoicesApi";
import styles from "./InvoicesPage.module.css";

const ALL = "all";

// "2027-01-05" → "01/2027": a fatura é conhecida pelo mês do vencimento
const dueMonth = (iso: string) => `${iso.slice(5, 7)}/${iso.slice(0, 4)}`;
const shortDate = (iso: string) => formatDate(iso).slice(0, 5);
// O período vai até a véspera do fechamento: o dia do fechamento já é da próxima fatura
const lastDay = (invoice: Invoice) => addDays(invoice.closingDate, -1);
const periodText = (invoice: Invoice) => `${shortDate(invoice.periodStart)} a ${shortDate(lastDay(invoice))}`;

interface CardSummary {
  accountId: string;
  name: string;
  /** Fatura aberta hoje (onde entra uma compra de hoje) */
  open?: Invoice;
  /** Fechadas que ainda têm algo a pagar */
  toPay: Invoice[];
}

// Por cartão: a fatura aberta e as fechadas com saldo (a lista vem do vencimento mais novo ao mais antigo)
function summarize(invoices: Invoice[]): CardSummary[] {
  const cards = new Map<string, CardSummary>();
  for (const invoice of invoices) {
    const card = cards.get(invoice.accountId) ?? { accountId: invoice.accountId, name: invoice.accountName, toPay: [] };
    if (invoice.status === "Open") card.open = invoice;
    else if (invoice.status === "Closed") card.toPay.push(invoice);
    cards.set(invoice.accountId, card);
  }
  return [...cards.values()].sort((a, b) => a.name.localeCompare(b.name, "pt-BR"));
}

// Faturas dos cartões: o total de cada uma pelas compras do período, o que falta pagar e o pagamento
export default function InvoicesPage() {
  const invoices = useInvoices();
  const list = invoices.data ?? [];
  const [cardFilter, setCardFilter] = useState<string>(ALL);
  const [selected, setSelected] = useState<string | null>(null);
  const current = list.find((i) => i.id === selected);
  const cards = summarize(list);
  const shown = cardFilter === ALL ? list : list.filter((i) => i.accountId === cardFilter);
  const toPayTotal = cards.reduce((sum, c) => sum + c.toPay.reduce((s, i) => s + i.remaining, 0), 0);
  const openTotal = cards.reduce((sum, c) => sum + (c.open?.total ?? 0), 0);
  const cardOptions = [
    { value: ALL, label: "Todos os cartões" },
    ...cards.map((c) => ({ value: c.accountId, label: c.name })),
  ];

  const panel = current ? (
    <InvoicePanel key={current.id} invoice={current} onClose={() => setSelected(null)} />
  ) : (
    <SidePanel title="Faturas" idle>
      <PanelNote>
        As faturas são montadas com o vencimento e o fechamento de cada cartão (cadastrados em Contas). O total soma as
        compras do cartão no período e desconta os estornos. Clique numa fatura para ver as compras, corrigir as datas
        ou pagar.
      </PanelNote>
    </SidePanel>
  );

  return (
    <>
      <PageHeader section="Faturas" title="Faturas" />
      <SidePanelLayout panel={panel}>
        {invoices.isPending ? (
          <Panel>
            <LoadingState />
          </Panel>
        ) : invoices.isError ? (
          <Panel>
            <ErrorState message={errorMessage(invoices.error)} onRetry={() => invoices.refetch()} />
          </Panel>
        ) : cards.length === 0 ? (
          <Panel>
            <PanelNote>
              Nenhum cartão com vencimento e fechamento cadastrados. Em Contas, abra um cartão de crédito e preencha o
              limite, o vencimento e o fechamento.
            </PanelNote>
          </Panel>
        ) : (
          <>
            <Panel title="Cartões" subtitle={`${cards.length} ${cards.length === 1 ? "cartão" : "cartões"}`}>
              <div className={styles.totals}>
                <div>
                  <small>A pagar (fechadas)</small>
                  <b className={`num ${toPayTotal > 0 ? "neg" : ""}`}>
                    <Currency cents={toPayTotal} />
                  </b>
                </div>
                <div>
                  <small>Em aberto (faturas atuais)</small>
                  <b className="num">
                    <Currency cents={openTotal} />
                  </b>
                </div>
              </div>
              <div className={styles.cards}>
                {cards.map((card) => (
                  <button
                    key={card.accountId}
                    type="button"
                    className={styles.card}
                    data-active={cardFilter === card.accountId || undefined}
                    onClick={() => setCardFilter(cardFilter === card.accountId ? ALL : card.accountId)}
                  >
                    <span className={styles.cardName}>{card.name}</span>
                    {card.open && (
                      <>
                        <b className="num">
                          <Currency cents={card.open.total} />
                        </b>
                        <small>
                          fatura atual · fecha {shortDate(card.open.closingDate)} · vence {shortDate(card.open.dueDate)}
                        </small>
                      </>
                    )}
                    {card.toPay.map((invoice) => (
                      <small key={invoice.id} className="neg">
                        {formatCents(invoice.remaining)} a pagar · vence {formatDate(invoice.dueDate)}
                      </small>
                    ))}
                  </button>
                ))}
              </div>
            </Panel>
            <Panel
              title="Faturas"
              subtitle="do vencimento mais recente ao mais antigo"
              actions={
                <div className={styles.filter}>
                  <Select
                    aria-label="Cartão"
                    options={cardOptions}
                    value={cardFilter}
                    onChange={(value) => setCardFilter(value ?? ALL)}
                  />
                </div>
              }
            >
              <DataTable
                aria-label="Faturas"
                selectionMode="single"
                disallowEmptySelection
                selectedKeys={current ? [current.id] : []}
                onSelectionChange={(keys) => {
                  const [id] = keys === "all" ? [] : [...keys];
                  if (id !== undefined) setSelected(String(id));
                }}
              >
                <TableHeader>
                  <Column isRowHeader>Fatura</Column>
                  <Column>Período</Column>
                  <Column>Vencimento</Column>
                  <Column align="end">Total</Column>
                  <Column align="end">Falta</Column>
                </TableHeader>
                <TableBody items={shown} renderEmptyState={() => "Nenhuma fatura."}>
                  {(invoice) => (
                    <Row id={invoice.id}>
                      <Cell>
                        <span className={styles.name}>
                          {invoice.accountName} {dueMonth(invoice.dueDate)}
                        </span>
                        <small className={styles.status} data-status={invoice.status}>
                          {STATUS_LABELS[invoice.status]}
                        </small>
                      </Cell>
                      <Cell numeric>{periodText(invoice)}</Cell>
                      <Cell numeric>{formatDate(invoice.dueDate)}</Cell>
                      <Cell numeric align="end">
                        {formatCents(invoice.total)}
                        <small className={styles.detail}>
                          {invoice.purchaseCount} {invoice.purchaseCount === 1 ? "compra" : "compras"}
                        </small>
                      </Cell>
                      <Cell numeric align="end">
                        <span className={invoice.status === "Closed" ? "neg" : "muted"}>
                          {formatCents(Math.max(invoice.remaining, 0))}
                        </span>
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

// Uma fatura: totais, datas reais, compras do período e pagamento
function InvoicePanel({ invoice, onClose }: { invoice: Invoice; onClose: () => void }) {
  return (
    <SidePanel
      title={`${invoice.accountName} ${dueMonth(invoice.dueDate)}`}
      badge={STATUS_LABELS[invoice.status]}
      onClose={onClose}
    >
      <div className={styles.panel}>
        <dl className={styles.summary}>
          <dt>Compras</dt>
          <dd className="num">{formatCents(invoice.purchases)}</dd>
          {invoice.refunds !== 0 && (
            <>
              <dt>Estornos</dt>
              <dd className="num pos">-{formatCents(invoice.refunds)}</dd>
            </>
          )}
          <dt>Total</dt>
          <dd className="num">
            <b>{formatCents(invoice.total)}</b>
          </dd>
          <dt>Pago</dt>
          <dd className="num">{formatCents(invoice.paid)}</dd>
          {invoice.remaining < 0 ? (
            <>
              <dt>Pago a mais</dt>
              <dd className="num">
                <b>{formatCents(-invoice.remaining)}</b>
              </dd>
            </>
          ) : (
            <>
              <dt>Falta</dt>
              <dd className={`num ${invoice.remaining > 0 && invoice.status === "Closed" ? "neg" : ""}`}>
                <b>{formatCents(invoice.remaining)}</b>
              </dd>
            </>
          )}
        </dl>
        {invoice.remaining > 0 && <PaymentForm invoice={invoice} />}
        <DatesForm invoice={invoice} />
        <Purchases invoice={invoice} />
      </div>
    </SidePanel>
  );
}

function PaymentForm({ invoice }: { invoice: Invoice }) {
  const accounts = useAccounts();
  const pay = usePayInvoice();
  const [fromAccountId, setFromAccountId] = useState<string | null>(null);
  const [amount, setAmount] = useState<number | null>(invoice.remaining);
  const [date, setDate] = useState<string | null>(todayIso());
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [paid, setPaid] = useState(false);
  const accountOptions: ComboOption[] = (accounts.data ?? [])
    .filter((a) => a.type !== "Person" && a.id !== invoice.accountId)
    .map((a) => ({ id: a.id, name: a.name }));

  const errors = {
    from: fromAccountId ? undefined : "Escolha de onde sai o pagamento.",
    amount: amount ? undefined : "Informe o valor.",
    date: datePending ? "Data inválida." : date ? undefined : "Informe a data.",
  };

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    if (Object.values(errors).some(Boolean)) return;
    pay.mutate(
      { id: invoice.id, input: { fromAccountId: fromAccountId!, amount: amount!, date: date! } },
      {
        // Pagamento parcial: o valor passa a ser o que ainda falta
        onSuccess: (result) => {
          setAmount(result.remaining > 0 ? result.remaining : null);
          setSubmitted(false);
          setPaid(true);
        },
      },
    );
  }

  return (
    <form onSubmit={submit} noValidate className={styles.section}>
      <h3 className={styles.sectionTitle}>Pagar</h3>
      <FormGrid>
        <ComboBox
          label="De"
          options={accountOptions}
          value={fromAccountId}
          onChange={setFromAccountId}
          placeholder="Conta de onde sai…"
          isRequired
          errorMessage={submitted ? errors.from : undefined}
        />
        <MoneyField
          label="Valor"
          value={amount}
          onChange={(value) => {
            setAmount(value);
            setPaid(false);
          }}
          isRequired
          description={amount !== null && amount < invoice.remaining ? "Pagamento parcial." : undefined}
          errorMessage={submitted ? errors.amount : undefined}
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
      {pay.isError && <InlineError>{errorMessage(pay.error)}</InlineError>}
      <PanelActions>
        <Button type="submit" size="sm" variant="primary" isPending={pay.isPending}>
          Pagar fatura
        </Button>
        {paid && !pay.isPending && (
          <span className={styles.saved} role="status">
            Pagamento registrado.
          </span>
        )}
      </PanelActions>
      <PanelNote>
        O pagamento é lançado como uma transferência da conta escolhida para o cartão, ligada a esta fatura.
      </PanelNote>
    </form>
  );
}

function DatesForm({ invoice }: { invoice: Invoice }) {
  const update = useUpdateInvoiceDates();
  const [closingDate, setClosingDate] = useState<string | null>(invoice.closingDate);
  const [dueDate, setDueDate] = useState<string | null>(invoice.dueDate);
  const [pending, setPending] = useState({ closing: false, due: false });
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const changed = closingDate !== invoice.closingDate || dueDate !== invoice.dueDate;

  const errors = {
    closing: pending.closing ? "Data inválida." : closingDate ? undefined : "Informe o fechamento.",
    due: pending.due
      ? "Data inválida."
      : !dueDate
        ? "Informe o vencimento."
        : closingDate && dueDate <= closingDate
          ? "O vencimento precisa ser depois do fechamento."
          : undefined,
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
    if (Object.values(errors).some(Boolean)) return;
    update.mutate(
      { id: invoice.id, input: { closingDate: closingDate!, dueDate: dueDate! } },
      { onSuccess: () => setSaved(true) },
    );
  }

  return (
    <form onSubmit={submit} noValidate className={styles.section}>
      <h3 className={styles.sectionTitle}>Datas</h3>
      <FormGrid>
        <DateField
          label="Fechamento"
          value={closingDate}
          onChange={edit(setClosingDate)}
          onPendingChange={(closing) => setPending((p) => ({ ...p, closing }))}
          isRequired
          errorMessage={submitted ? errors.closing : undefined}
        />
        <DateField
          label="Vencimento"
          value={dueDate}
          onChange={edit(setDueDate)}
          onPendingChange={(due) => setPending((p) => ({ ...p, due }))}
          isRequired
          errorMessage={submitted ? errors.due : undefined}
        />
      </FormGrid>
      {update.isError && <InlineError>{errorMessage(update.error)}</InlineError>}
      <PanelActions>
        <Button type="submit" size="sm" isPending={update.isPending} isDisabled={!changed}>
          Salvar datas
        </Button>
        {saved && !update.isPending && (
          <span className={styles.saved} role="status">
            Salvo.
          </span>
        )}
      </PanelActions>
      <PanelNote>
        Use as datas que o banco mostra. As compras da fatura são recalculadas, e as faturas seguintes passam a contar a
        partir dessas datas.
      </PanelNote>
    </form>
  );
}

// Compras e estornos do cartão no período (as transferências, como os pagamentos, ficam de fora)
function Purchases({ invoice }: { invoice: Invoice }) {
  const transactions = useTransactions(
    { from: invoice.periodStart, to: lastDay(invoice), type: null, accountId: invoice.accountId, categoryId: null },
    1,
    100,
  );
  const lines = (transactions.data?.lines ?? []).filter((l) => l.type !== "Transfer");

  return (
    <section className={styles.section}>
      <h3 className={styles.sectionTitle}>
        Compras <small className={styles.detail}>{periodText(invoice)}</small>
      </h3>
      {transactions.isPending ? (
        <LoadingState />
      ) : transactions.isError ? (
        <ErrorState message={errorMessage(transactions.error)} onRetry={() => transactions.refetch()} />
      ) : lines.length === 0 ? (
        <PanelNote>Nenhuma compra neste período.</PanelNote>
      ) : (
        <ul className={styles.purchases}>
          {lines.map((line) => (
            <li key={line.key}>
              <span className="num muted">{shortDate(line.date)}</span>
              <span className={styles.purchaseText}>{line.description || line.categoryName || "Sem descrição"}</span>
              <SignedAmount line={line} />
            </li>
          ))}
          {(transactions.data?.totalCount ?? 0) > 100 && <li className="muted">Mostrando as 100 mais recentes.</li>}
        </ul>
      )}
    </section>
  );
}
