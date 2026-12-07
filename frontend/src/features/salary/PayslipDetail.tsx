import { Link } from "react-router";
import { PanelNote, SidePanel } from "../../components/ui/SidePanel";
import { formatDate, monthName } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { useAccounts } from "../accounts/accountsApi";
import { isEarning, LINE_TYPE_LABELS, type Payslip } from "./payslipApi";
import styles from "./SalaryPage.module.css";

// Holerite linha a linha: bruto, proventos, descontos e o líquido que virou a receita
export function PayslipDetail({ payslip, onClose }: { payslip: Payslip; onClose: () => void }) {
  const accounts = useAccounts();
  const account = accounts.data?.find((a) => a.id === payslip.accountId);

  return (
    <SidePanel title={`Holerite de ${monthName(payslip.month).toLowerCase()} ${payslip.year}`} onClose={onClose}>
      <dl className={styles.lines}>
        <div>
          <dt>Salário bruto</dt>
          <dd className="num">{formatCents(payslip.gross)}</dd>
        </div>
        {payslip.lines.map((line) => (
          <div key={line.id}>
            <dt>
              {line.description}
              <small>
                {LINE_TYPE_LABELS[line.type]}
                {line.type === "Advance" &&
                  ` em ${line.installmentCount}x · falta ${formatCents(line.remaining ?? line.amount)}`}
              </small>
            </dt>
            <dd className={`num ${isEarning(line.type) ? "pos" : "neg"}`}>
              {isEarning(line.type) ? "+" : "−"} {formatCents(line.amount)}
            </dd>
          </div>
        ))}
        <div className={styles.netLine}>
          <dt>Líquido</dt>
          <dd className="num pos">{formatCents(payslip.net)}</dd>
        </div>
      </dl>
      <PanelNote>
        Virou a receita de {formatDate(payslip.payDate)}
        {account ? `, na conta ${account.name}` : ""}.{" "}
        <Link
          to={`/transactions?from=${payslip.payDate}&to=${payslip.payDate}&type=Income&account=${payslip.accountId}`}
        >
          Ver o lançamento
        </Link>
      </PanelNote>
    </SidePanel>
  );
}
