import { ChevronLeft, ChevronRight } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button, IconButton } from "../../components/ui/Button";
import { ErrorState, LoadingState } from "../../components/ui/Feedback";
import { errorMessage } from "../../lib/api/errors";
import { YearChart } from "./YearChart";
import { YearStats } from "./YearStats";
import { YearTable } from "./YearTable";
import { useYearlySummary } from "./yearApi";
import { useYearParam } from "./useYearParam";
import styles from "./YearPage.module.css";

// O ano mês a mês (a aba de cada ano da planilha): indicadores, gráfico e a tabela
export default function YearPage() {
  const { year, elapsed, currentMonth, isCurrent, shift, goToCurrent } = useYearParam();
  const summary = useYearlySummary(year);

  return (
    <>
      <PageHeader
        section="Ano"
        title={String(year)}
        actions={
          <div className={styles.headerActions}>
            <IconButton label="Ano anterior" onPress={() => shift(-1)}>
              <ChevronLeft size={16} />
            </IconButton>
            <IconButton label="Próximo ano" onPress={() => shift(1)}>
              <ChevronRight size={16} />
            </IconButton>
            {!isCurrent && <Button onPress={goToCurrent}>Ano atual</Button>}
          </div>
        }
      />
      {summary.isError ? (
        <ErrorState message={errorMessage(summary.error)} onRetry={() => summary.refetch()} />
      ) : (
        <>
          <YearStats summary={summary.data} elapsed={elapsed} />
          <div className={styles.sections}>
            {summary.data ? (
              <>
                <YearChart year={year} months={summary.data.months} currentMonth={currentMonth} elapsed={elapsed} />
                <YearTable year={year} summary={summary.data} currentMonth={currentMonth} elapsed={elapsed} />
              </>
            ) : (
              <LoadingState />
            )}
          </div>
        </>
      )}
    </>
  );
}
