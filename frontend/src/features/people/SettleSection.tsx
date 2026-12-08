import { useState } from "react";
import { Check, Copy, Send } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { InlineError } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { PanelActions } from "../../components/ui/SidePanel";
import { FormGrid } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { todayIso } from "../../lib/date";
import { useSaveTransfer } from "../transactions/transfersApi";
import type { PersonBalance } from "../month/summaryApi";
import { BalanceText } from "./BalanceText";
import styles from "./PeoplePage.module.css";

type Direction = "sent" | "received";

const DIRECTIONS = [
  { value: "sent", label: "Você enviou" },
  { value: "received", label: "Ela enviou" },
] as const;

// O acerto com a pessoa: o que falta (de antes e do mês, menos os pix já registrados; o extrato abaixo detalha) e
// "Registrar pix", que lança a transferência entre a sua conta e a dela (não é receita nem despesa: só zera o pendente)
export function SettleSection({ person, accountOptions }: { person: PersonBalance; accountOptions: ComboOption[] }) {
  const [open, setOpen] = useState(false);
  const [direction, setDirection] = useState<Direction>(person.pending < 0 ? "received" : "sent");
  const [amount, setAmount] = useState<number | null>(Math.abs(person.pending) || null);
  const [accountId, setAccountId] = useState<string | null>(accountOptions[0]?.id ?? null);
  const [date, setDate] = useState<string | null>(todayIso());
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [copied, setCopied] = useState(false);
  const save = useSaveTransfer();

  const errors = {
    amount: amount ? undefined : "Informe o valor.",
    account: accountId ? undefined : "Escolha a conta.",
    date: datePending ? "Data inválida." : date ? undefined : "Informe a data.",
  };

  function start() {
    setDirection(person.pending < 0 ? "received" : "sent");
    setAmount(Math.abs(person.pending) || null);
    setDate(todayIso());
    setSubmitted(false);
    save.reset();
    setOpen(true);
  }

  function register() {
    setSubmitted(true);
    if (Object.values(errors).some(Boolean)) return;
    const sent = direction === "sent";
    save.mutate(
      {
        input: {
          fromAccountId: sent ? accountId! : person.accountId,
          toAccountId: sent ? person.accountId : accountId!,
          amount: amount!,
          date: date!,
          description: sent ? `Pix para ${person.name}` : `Pix de ${person.name}`,
        },
      },
      { onSuccess: () => setOpen(false) },
    );
  }

  function copyPixKey() {
    if (!person.pixKey) return;
    navigator.clipboard.writeText(person.pixKey).then(() => {
      setCopied(true);
      setTimeout(() => setCopied(false), 1500);
    });
  }

  return (
    <section className={styles.month} aria-label="Acerto">
      <h3 className={styles.sectitle}>Acerto</h3>
      <p className={styles.pending}>
        Pendente: <BalanceText balance={person.pending} />
      </p>
      {person.pixKey && (
        <div className={styles.pixKey}>
          <span className="muted">Chave pix:</span> <span className="num">{person.pixKey}</span>
          <Button size="sm" variant="ghost" onPress={copyPixKey}>
            {copied ? <Check size={14} aria-hidden /> : <Copy size={14} aria-hidden />}
            {copied ? "Copiada" : "Copiar"}
          </Button>
        </div>
      )}
      {save.isSuccess && !open && (
        <span className={styles.saved} role="status">
          Pix registrado.
        </span>
      )}
      {!open ? (
        <div>
          <Button size="sm" variant={person.pending !== 0 ? "primary" : "default"} onPress={start}>
            <Send size={14} aria-hidden />
            Registrar pix
          </Button>
        </div>
      ) : (
        <>
          <SegmentedControl aria-label="Quem enviou" options={DIRECTIONS} value={direction} onChange={setDirection} />
          <FormGrid>
            <MoneyField
              label="Valor"
              value={amount}
              onChange={setAmount}
              isRequired
              errorMessage={submitted ? errors.amount : undefined}
            />
            <ComboBox
              label={direction === "sent" ? "Saiu de" : "Entrou em"}
              options={accountOptions}
              value={accountId}
              onChange={setAccountId}
              placeholder="Buscar conta…"
              isRequired
              errorMessage={submitted ? errors.account : undefined}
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
            <Button size="sm" variant="primary" onPress={register} isPending={save.isPending}>
              Registrar
            </Button>
            <Button size="sm" variant="ghost" onPress={() => setOpen(false)} isDisabled={save.isPending}>
              Cancelar
            </Button>
          </PanelActions>
        </>
      )}
    </section>
  );
}
