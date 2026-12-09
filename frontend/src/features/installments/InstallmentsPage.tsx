import { Currency } from "../../components/ui/Currency";
import { useState } from "react";
import { useLocation } from "react-router";
import { readResumeDraft } from "../../lib/formDraft";
import { Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { type ComboOption } from "../../components/ui/ComboBox";
import { ErrorState, LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { errorMessage } from "../../lib/api/errors";
import { formatDate } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { accountTypeLabel, useAccounts } from "../accounts/accountsApi";
import { useCategoryLookup } from "../transactions/categoryLookup";
import { INSTALLMENT_DRAFT, InstallmentEditPanel, NewInstallmentPanel } from "./InstallmentPanel";
import { useInstallments, type Installment } from "./installmentsApi";
import styles from "./InstallmentsPage.module.css";

const NEW = "new";

const progress = (i: Installment) => (i.currentNumber === 0 ? "ainda não começou" : `${i.currentNumber} de ${i.count}`);

// Parcelados: cada compra com o valor total, a parcela atual e quanto falta (a tabela "Parcelado" da planilha)
export default function InstallmentsPage() {
  const installments = useInstallments();
  const list = installments.data ?? [];
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const location = useLocation();
  // Voltando do cadastro de categoria: a compra nova abre de novo, com o rascunho
  const [selected, setSelected] = useState<string | null>(() =>
    readResumeDraft(location.state) === INSTALLMENT_DRAFT ? NEW : null,
  );
  const current = list.find((i) => i.id === selected);
  const running = list.filter((i) => i.remaining > 0);
  const remaining = running.reduce((sum, i) => sum + i.remaining, 0);
  // Quanto as compras que ainda correm pesam por mês (a parcela de cada uma)
  const monthly = running.reduce((sum, i) => sum + i.installmentAmount, 0);

  const accountOptions: ComboOption[] = (accounts.data ?? []).map((a) => ({
    id: a.id,
    name: a.name,
    group: accountTypeLabel(a.type),
  }));
  const shared = {
    accountOptions,
    categories,
    onClose: () => setSelected(null),
    onSaved: (saved: Installment) => setSelected(saved.id),
    onDeleted: () => setSelected(null),
  };

  let panel;
  if (selected === NEW) {
    panel = <NewInstallmentPanel key={NEW} {...shared} />;
  } else if (current) {
    panel = <InstallmentEditPanel key={current.id} id={current.id} {...shared} />;
  } else {
    panel = (
      <SidePanel title="Parcelados" idle>
        <PanelNote>
          Uma compra parcelada vira uma despesa por mês, a partir da data da compra; no cartão, cada parcela entra na
          fatura seguinte. Clique numa compra para ver as parcelas, alterar ou excluir.
        </PanelNote>
      </SidePanel>
    );
  }

  return (
    <>
      <PageHeader
        section="Parcelados"
        title="Parcelados"
        actions={
          <Button variant="primary" onPress={() => setSelected(NEW)}>
            <Plus size={16} aria-hidden />
            Nova compra parcelada
          </Button>
        }
      />
      <SidePanelLayout panel={panel}>
        {installments.isPending ? (
          <Panel>
            <LoadingState />
          </Panel>
        ) : installments.isError ? (
          <Panel>
            <ErrorState message={errorMessage(installments.error)} onRetry={() => installments.refetch()} />
          </Panel>
        ) : (
          <>
            <Panel title="Em andamento" subtitle={`${running.length} ${running.length === 1 ? "compra" : "compras"}`}>
              <div className={styles.totals}>
                <div>
                  <small>Falta pagar</small>
                  <b className="num neg">
                    <Currency cents={remaining} />
                  </b>
                </div>
                <div>
                  <small>Parcelas por mês</small>
                  <b className="num">
                    <Currency cents={monthly} />
                  </b>
                </div>
              </div>
            </Panel>
            <Panel title="Compras" subtitle="as em andamento primeiro">
              <DataTable
                aria-label="Compras parceladas"
                selectionMode="single"
                disallowEmptySelection
                selectedKeys={current ? [current.id] : []}
                onSelectionChange={(keys) => {
                  const [id] = keys === "all" ? [] : [...keys];
                  if (id !== undefined) setSelected(String(id));
                }}
              >
                <TableHeader>
                  <Column isRowHeader>Compra</Column>
                  <Column>Parcela</Column>
                  <Column align="end">Valor da parcela</Column>
                  <Column align="end">Total</Column>
                  <Column align="end">Falta</Column>
                </TableHeader>
                <TableBody
                  items={list}
                  renderEmptyState={() => "Nenhuma compra parcelada ainda. Cadastre em Nova compra parcelada."}
                >
                  {(i) => (
                    <Row id={i.id}>
                      <Cell>
                        <span className={i.remaining > 0 ? styles.name : styles.finished}>
                          {i.description || "Sem descrição"}
                        </span>
                        <small className={styles.detail}>
                          {i.accountName} · {formatDate(i.firstDate)}
                        </small>
                      </Cell>
                      <Cell numeric>
                        {i.remaining > 0 ? progress(i) : <span className="muted">terminou</span>}
                        <small className={styles.detail}>até {formatDate(i.lastDate)}</small>
                      </Cell>
                      <Cell numeric align="end">
                        {formatCents(i.installmentAmount)}
                      </Cell>
                      <Cell numeric align="end">
                        {formatCents(i.totalAmount)}
                        <small className={styles.detail}>{i.count}x</small>
                      </Cell>
                      <Cell numeric align="end">
                        <span className={i.remaining > 0 ? "neg" : "muted"}>{formatCents(i.remaining)}</span>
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
