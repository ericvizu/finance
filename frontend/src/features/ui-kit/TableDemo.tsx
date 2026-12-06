import { useState } from "react";
import type { Selection } from "react-aria-components";
import { Copy } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { ComboBox } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { MoneyField } from "../../components/ui/MoneyField";
import { Panel } from "../../components/ui/Panel";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { formatDate } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { SAMPLE_ACCOUNTS, SAMPLE_CATEGORIES, SAMPLE_TRANSACTIONS, type SampleTransaction } from "./sampleData";

const accountName = (id: string) => SAMPLE_ACCOUNTS.find((a) => a.id === id)?.name ?? id;

// Tabela com seleção + painel lateral: nada escolhido, um (edição) ou vários (lote)
export function TableDemo() {
  const [rows, setRows] = useState(SAMPLE_TRANSACTIONS);
  const [selection, setSelection] = useState<Selection>(new Set());
  const [showEmpty, setShowEmpty] = useState(false);

  const visible = showEmpty ? [] : rows;
  const selectedIds = selection === "all" ? visible.map((r) => r.id) : [...selection].map(String);
  const selectedRows = visible.filter((r) => selectedIds.includes(r.id));
  const clear = () => setSelection(new Set());

  let panel;
  if (selectedRows.length === 1) {
    const row = selectedRows[0];
    panel = (
      <SidePanel title="Editar lançamento" badge="editando" onClose={clear}>
        <EditForm
          key={row.id}
          row={row}
          onSave={(next) => setRows((all) => all.map((r) => (r.id === next.id ? next : r)))}
        />
      </SidePanel>
    );
  } else if (selectedRows.length > 1) {
    const total = selectedRows.reduce((sum, r) => sum + r.cents, 0);
    panel = (
      <SidePanel title="Edição em lote" badge={`${selectedRows.length} selecionados`} onClose={clear}>
        <PanelNote>
          Total selecionado: <b className="num">{formatCents(total)}</b>
        </PanelNote>
        <PanelActions>
          <Button size="sm" variant="danger" onPress={clear}>
            Excluir {selectedRows.length}
          </Button>
        </PanelActions>
      </SidePanel>
    );
  } else {
    panel = (
      <SidePanel title="Editar lançamento" idle>
        <PanelNote>
          Clique num lançamento para editar. Para selecionar vários, marque as caixas (passe o mouse na linha) ou use
          Ctrl + clique.
        </PanelNote>
      </SidePanel>
    );
  }

  return (
    <SidePanelLayout panel={panel}>
      <Panel
        title="Novembro de 2026"
        subtitle={`${visible.length} lançamentos`}
        actions={
          <Button
            size="sm"
            variant="ghost"
            onPress={() => {
              setShowEmpty((v) => !v);
              clear();
            }}
          >
            {showEmpty ? "Mostrar dados" : "Ver vazio"}
          </Button>
        }
      >
        <DataTable
          aria-label="Lançamentos"
          selectionMode="multiple"
          selectedKeys={selection}
          onSelectionChange={setSelection}
        >
          <TableHeader>
            <Column isRowHeader>Descrição</Column>
            <Column>Categoria</Column>
            <Column>Conta</Column>
            <Column>Data</Column>
            <Column align="end">Valor</Column>
          </TableHeader>
          <TableBody items={visible} renderEmptyState={() => "Nenhum lançamento neste mês."}>
            {(row) => (
              <Row id={row.id}>
                <Cell truncate>{row.description}</Cell>
                <Cell>{row.categoryId}</Cell>
                <Cell>{accountName(row.accountId)}</Cell>
                <Cell numeric>{formatDate(row.date)}</Cell>
                <Cell numeric align="end">
                  <span className={row.cents < 0 ? "neg" : "pos"}>{formatCents(row.cents)}</span>
                </Cell>
              </Row>
            )}
          </TableBody>
        </DataTable>
      </Panel>
    </SidePanelLayout>
  );
}

function EditForm({ row, onSave }: { row: SampleTransaction; onSave: (row: SampleTransaction) => void }) {
  const [draft, setDraft] = useState(row);
  const set = <K extends keyof SampleTransaction>(key: K, value: SampleTransaction[K]) =>
    setDraft((d) => ({ ...d, [key]: value }));
  const sign = row.cents < 0 ? -1 : 1;

  return (
    <>
      <FormGrid>
        <TextField label="Descrição" value={draft.description} onChange={(v) => set("description", v)} />
        <MoneyField
          label="Valor"
          value={Math.abs(draft.cents)}
          onChange={(cents) => set("cents", sign * (cents ?? 0))}
        />
        <ComboBox
          label="Categoria"
          options={SAMPLE_CATEGORIES}
          value={draft.categoryId}
          onChange={(id) => id && set("categoryId", id)}
        />
        <ComboBox
          label="Conta"
          options={SAMPLE_ACCOUNTS}
          value={draft.accountId}
          onChange={(id) => id && set("accountId", id)}
        />
        <DateField label="Data" value={draft.date} onChange={(date) => date && set("date", date)} />
      </FormGrid>
      <PanelActions>
        <Button size="sm" variant="primary" onPress={() => onSave(draft)}>
          Salvar alterações
        </Button>
        <Button size="sm">
          <Copy size={14} aria-hidden />
          Duplicar
        </Button>
        <Button size="sm" variant="danger">
          Excluir
        </Button>
      </PanelActions>
    </>
  );
}
