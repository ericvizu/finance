import { useState, type ReactNode } from "react";
import { ChevronLeft, ChevronRight, Plus, Search, X } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button, IconButton } from "../../components/ui/Button";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { Select } from "../../components/ui/Select";
import { ComboBox } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { MoneyField } from "../../components/ui/MoneyField";
import { SAMPLE_ACCOUNTS, SAMPLE_CATEGORIES } from "./sampleData";
import { TableDemo } from "./TableDemo";
import styles from "./UiKitPage.module.css";

// Vitrine dos componentes do kit (só em desenvolvimento): cada peça com seus estados, para testar no navegador
export default function UiKitPage() {
  return (
    <>
      <PageHeader section="Desenvolvimento" title="Kit de componentes" />
      <ButtonsDemo />
      <FieldsDemo />
      <ComboBoxDemo />
      <DateDemo />
      <MoneyDemo />
      <TableDemo />
    </>
  );
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className={styles.section}>
      <h2>{title}</h2>
      {children}
    </section>
  );
}

function Value({ children }: { children: ReactNode }) {
  return <span className={`${styles.value} num`}>{children}</span>;
}

function ButtonsDemo() {
  const [pending, setPending] = useState(false);
  const [clicks, setClicks] = useState(0);

  return (
    <Section title="Botões">
      <div className={styles.row}>
        <Button variant="primary" onPress={() => setClicks((c) => c + 1)}>
          <Plus size={16} aria-hidden />
          Lançar
        </Button>
        <Button onPress={() => setClicks((c) => c + 1)}>Padrão</Button>
        <Button variant="danger">Excluir</Button>
        <Button variant="ghost">Sem borda</Button>
        <Button isDisabled>Desabilitado</Button>
        <Button
          variant="primary"
          isPending={pending}
          onPress={() => {
            setPending(true);
            setTimeout(() => setPending(false), 1500);
          }}
        >
          Salvar
        </Button>
        <Value>cliques: {clicks}</Value>
      </div>
      <div className={styles.row}>
        <Button size="sm" variant="primary">
          Salvar alterações
        </Button>
        <Button size="sm">Duplicar</Button>
        <Button size="sm" variant="danger">
          Excluir
        </Button>
        <IconButton label="Mês anterior">
          <ChevronLeft size={16} />
        </IconButton>
        <IconButton label="Próximo mês">
          <ChevronRight size={16} />
        </IconButton>
        <IconButton label="Fechar" size="sm">
          <X size={14} />
        </IconButton>
      </div>
    </Section>
  );
}

const ACCOUNT_TYPES = [
  { value: "Bank", label: "Conta" },
  { value: "CreditCard", label: "Cartão de crédito" },
  { value: "Cash", label: "Dinheiro" },
  { value: "Person", label: "Pessoa" },
] as const;

type AccountType = (typeof ACCOUNT_TYPES)[number]["value"];

function FieldsDemo() {
  const [name, setName] = useState("Picpay");
  const [type, setType] = useState<AccountType | null>(null);

  return (
    <Section title="Campos de texto e seleção">
      <div className={styles.columns}>
        <div style={{ display: "grid", gap: 14 }}>
          <TextField label="Nome" value={name} onChange={setName} isRequired description="Como aparece nas listas." />
          <TextField label="Buscar" placeholder="Descrição…" icon={<Search size={14} />} />
          <TextField label="Com erro" defaultValue="Picpay" errorMessage="Já existe uma conta com esse nome." />
          <TextField label="Desabilitado" defaultValue="Não editável" isDisabled />
          <Select
            label="Tipo"
            options={ACCOUNT_TYPES}
            value={type}
            onChange={setType}
            placeholder="Escolha o tipo…"
            isRequired
          />
          <Value>
            nome: {JSON.stringify(name)} · tipo: {JSON.stringify(type)}
          </Value>
        </div>
        <FormGrid>
          <TextField label="Descrição" defaultValue="Mercado do mês" />
          <Select label="Tipo" options={ACCOUNT_TYPES} value={type} onChange={setType} />
          <TextField label="Obs." placeholder="Opcional" description="No painel lateral o rótulo fica à esquerda." />
          <TextField label="Erro" defaultValue="x" errorMessage="Nome muito curto." />
        </FormGrid>
      </div>
    </Section>
  );
}

function ComboBoxDemo() {
  const [category, setCategory] = useState<string | null>(null);
  const [account, setAccount] = useState<string | null>("picpay");
  const [created, setCreated] = useState<string | null>(null);

  return (
    <Section title="Combobox (nome, grupo e apelido)">
      <div className={styles.columns}>
        <ComboBox
          label="Categoria"
          options={SAMPLE_CATEGORIES}
          value={category}
          onChange={setCategory}
          placeholder="Buscar ou criar…"
          onCreate={(text) => setCreated(text)}
          description='Tente "pdq", "comida", "pao" ou "queijinho".'
        />
        <ComboBox label="Conta" options={SAMPLE_ACCOUNTS} value={account} onChange={setAccount} />
      </div>
      <Value>
        categoria: {JSON.stringify(category)} · conta: {JSON.stringify(account)} · criar: {JSON.stringify(created)}
      </Value>
    </Section>
  );
}

function DateDemo() {
  const [date, setDate] = useState<string | null>("2026-11-30");
  const [empty, setEmpty] = useState<string | null>(null);

  return (
    <Section title="Data (digitada ou no calendário)">
      <div className={styles.columns}>
        <DateField label="Data" value={date} onChange={setDate} isRequired />
        <DateField
          label="Sem valor"
          value={empty}
          onChange={setEmpty}
          description='Tente 15032026, 1/3/2026, "hoje", "ontem", "15/03" ou 31/02/2026.'
        />
      </div>
      <Value>
        data: {JSON.stringify(date)} · sem valor: {JSON.stringify(empty)}
      </Value>
    </Section>
  );
}

function MoneyDemo() {
  const [amount, setAmount] = useState<number | null>(null);
  const [balance, setBalance] = useState<number | null>(-133327);

  return (
    <Section title="Valor (máscara de centavos)">
      <div className={styles.columns}>
        <MoneyField
          label="Valor"
          value={amount}
          onChange={setAmount}
          isRequired
          description="Digite só números: 1537 vira 15,37"
        />
        <MoneyField
          label="Saldo inicial"
          value={balance}
          onChange={setBalance}
          allowNegative
          description='Aceita negativo: digite "-" em qualquer ponto.'
        />
      </div>
      <Value>
        valor (centavos): {JSON.stringify(amount)} · saldo (centavos): {JSON.stringify(balance)}
      </Value>
    </Section>
  );
}
