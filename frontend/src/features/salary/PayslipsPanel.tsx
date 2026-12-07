import type { ReactNode } from "react";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { IconButton } from "../../components/ui/Button";
import { ErrorState, LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { errorMessage } from "../../lib/api/errors";
import { formatDate, monthName } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { usePayslips } from "./payslipApi";
import styles from "./SalaryPage.module.css";

interface PayslipsPanelProps {
  year: number;
  onYearChange: (year: number) => void;
  selectedId: string | null;
  onSelect: (id: string) => void;
  /** Botões à direita do título (ex.: Novo holerite) */
  actions?: ReactNode;
}

// Holerites do ano, um por salário e mês: bruto, descontos e o líquido que virou a receita do mês
export function PayslipsPanel({ year, onYearChange, selectedId, onSelect, actions }: PayslipsPanelProps) {
  const payslips = usePayslips(year);
  const list = payslips.data ?? [];
  const totalNet = list.reduce((sum, p) => sum + p.net, 0);

  return (
    <Panel
      title="Holerites"
      subtitle={list.length ? `${formatCents(totalNet)} líquidos em ${year}` : "o líquido vira a receita do mês"}
      actions={
        <div className={styles.yearNav}>
          <IconButton label="Ano anterior" size="sm" onPress={() => onYearChange(year - 1)}>
            <ChevronLeft size={14} />
          </IconButton>
          <span className="num">{year}</span>
          <IconButton label="Próximo ano" size="sm" onPress={() => onYearChange(year + 1)}>
            <ChevronRight size={14} />
          </IconButton>
          {actions}
        </div>
      }
    >
      {payslips.isPending ? (
        <LoadingState />
      ) : payslips.isError ? (
        <ErrorState message={errorMessage(payslips.error)} onRetry={() => payslips.refetch()} />
      ) : (
        <DataTable
          aria-label={`Holerites de ${year}`}
          selectionMode="single"
          disallowEmptySelection
          selectedKeys={selectedId ? [selectedId] : []}
          onSelectionChange={(keys) => {
            const [id] = keys === "all" ? [] : [...keys];
            if (id !== undefined) onSelect(String(id));
          }}
        >
          <TableHeader>
            <Column isRowHeader>Mês</Column>
            <Column align="end">Proventos</Column>
            <Column align="end">Descontos</Column>
            <Column align="end">Líquido</Column>
            <Column align="end">Recebido em</Column>
          </TableHeader>
          <TableBody items={list} renderEmptyState={() => `Nenhum holerite em ${year}.`}>
            {(payslip) => (
              <Row id={payslip.id}>
                <Cell>
                  <span className={styles.period}>{monthName(payslip.month)}</span>
                  <small className={styles.name}>{payslip.salaryName}</small>
                </Cell>
                <Cell numeric align="end">
                  {formatCents(payslip.gross + payslip.totalEarnings)}
                </Cell>
                <Cell numeric align="end">
                  <span className="neg">{formatCents(payslip.totalDeductions)}</span>
                </Cell>
                <Cell numeric align="end">
                  <span className="pos">{formatCents(payslip.net)}</span>
                </Cell>
                <Cell numeric align="end">
                  {formatDate(payslip.payDate)}
                </Cell>
              </Row>
            )}
          </TableBody>
        </DataTable>
      )}
    </Panel>
  );
}
