import { useState, type FormEvent } from "react";
import { GridList, GridListItem } from "react-aria-components";
import { ArrowDown, ArrowUp, Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button, IconButton } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { Panel } from "../../components/ui/Panel";
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatCents } from "../../lib/money";
import { nameError } from "../../lib/validation";
import { accountTypeLabel, useAccounts } from "../accounts/accountsApi";
import categoryStyles from "../categories/CategoriesPage.module.css";
import { useTagLookup, type TagLookup } from "../tags/tagLookup";
import { useCategoryLookup, type CategoryLookup } from "../transactions/categoryLookup";
import { TYPE_OPTIONS } from "../transactions/format";
import type { EntryType } from "../transactions/transactionsApi";
import {
  MAX_SHORTCUTS,
  useDeleteShortcut,
  useReorderShortcuts,
  useSaveShortcut,
  useShortcuts,
  type Shortcut,
} from "./shortcutsApi";
import panelStyles from "../transactions/TransactionPanel.module.css";
import styles from "./ShortcutsPage.module.css";

const NEW = "new";

// Resumo do atalho numa linha: conta · categoria · marcador
export function shortcutDetail(
  shortcut: Pick<Shortcut, "accountId" | "categoryId" | "tagId" | "description">,
  accountName: (id: string) => string | undefined,
  categories: CategoryLookup,
  tags: TagLookup,
) {
  return [
    accountName(shortcut.accountId),
    categories.get(shortcut.categoryId)?.name,
    tags.get(shortcut.tagId)?.name && `#${tags.get(shortcut.tagId)?.name}`,
    shortcut.description,
  ]
    .filter(Boolean)
    .join(" · ");
}

// Cadastro de atalhos: lançamentos prontos que viram botões no lançamento rápido
export default function ShortcutsPage() {
  const [selected, setSelected] = useState<string | null>(null);
  const shortcuts = useShortcuts();
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const tags = useTagLookup();
  const reorder = useReorderShortcuts();
  const list = shortcuts.data ?? [];
  const current = list.find((s) => s.id === selected);
  const accountName = (id: string) => accounts.data?.find((a) => a.id === id)?.name;
  const accountOptions: ComboOption[] = (accounts.data ?? []).map((a) => ({
    id: a.id,
    name: a.name,
    group: accountTypeLabel(a.type),
  }));
  const full = list.length >= MAX_SHORTCUTS;

  function move(index: number, delta: number) {
    const next = [...list];
    const [item] = next.splice(index, 1);
    next.splice(index + delta, 0, item);
    reorder.mutate(next);
  }

  const shared = { accountOptions, categories, tags };
  let panel;
  if (selected === NEW) {
    panel = <ShortcutPanel key={NEW} {...shared} onClose={() => setSelected(null)} onSaved={(s) => setSelected(s.id)} />;
  } else if (current) {
    panel = (
      <ShortcutPanel
        key={current.id}
        shortcut={current}
        {...shared}
        onClose={() => setSelected(null)}
        onSaved={(s) => setSelected(s.id)}
        onDeleted={() => setSelected(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Atalho" idle>
        <PanelNote>
          Atalhos viram botões no lançamento rápido: um clique preenche tudo com a data de hoje, e o Enter salva. Dá
          para criar um aqui ou em “Salvar como atalho”, no próprio lançamento rápido.
        </PanelNote>
      </SidePanel>
    );
  }

  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Atalhos"
        actions={
          <Button variant="primary" isDisabled={full} onPress={() => setSelected(NEW)}>
            <Plus size={16} aria-hidden />
            Novo atalho
          </Button>
        }
      />
      <SidePanelLayout panel={panel}>
        <Panel
          title="Atalhos"
          subtitle={shortcuts.data && `${list.length} de ${MAX_SHORTCUTS} · na ordem dos botões`}
        >
          {shortcuts.isPending ? (
            <LoadingState />
          ) : shortcuts.isError ? (
            <ErrorState message={errorMessage(shortcuts.error)} onRetry={() => shortcuts.refetch()} />
          ) : (
            <GridList
              aria-label="Atalhos"
              items={list}
              // As linhas ficam em cache: nomes de contas, categorias e marcadores que chegam depois avisam
              dependencies={[accounts.data, categories.all.length, tags.all.length, list]}
              selectionMode="single"
              selectionBehavior="replace"
              disallowEmptySelection
              selectedKeys={current ? [current.id] : []}
              onSelectionChange={(keys) => {
                const [id] = keys === "all" ? [] : [...keys];
                if (id !== undefined) setSelected(String(id));
              }}
              renderEmptyState={() => (
                <div className={categoryStyles.empty}>
                  Nenhum atalho ainda. Crie um em Novo atalho (ex.: Coca no Picpay, 8,75).
                </div>
              )}
              className={styles.list}
            >
              {(shortcut) => {
                const index = list.indexOf(shortcut);
                return (
                  <GridListItem id={shortcut.id} textValue={shortcut.name} className={styles.row}>
                    <span className={styles.text}>
                      <span className={styles.name}>{shortcut.name}</span>
                      <span className={styles.detail}>{shortcutDetail(shortcut, accountName, categories, tags)}</span>
                    </span>
                    <span className={styles.amount} data-open={shortcut.amount === null || undefined}>
                      {shortcut.amount === null
                        ? "valor na hora"
                        : `${shortcut.type === "Expense" ? "−" : "+"}${formatCents(shortcut.amount)}`}
                    </span>
                    <span className={styles.move}>
                      <IconButton
                        label={`Subir ${shortcut.name}`}
                        size="sm"
                        isDisabled={index === 0 || reorder.isPending}
                        onPress={() => move(index, -1)}
                      >
                        <ArrowUp size={14} />
                      </IconButton>
                      <IconButton
                        label={`Descer ${shortcut.name}`}
                        size="sm"
                        isDisabled={index === list.length - 1 || reorder.isPending}
                        onPress={() => move(index, 1)}
                      >
                        <ArrowDown size={14} />
                      </IconButton>
                    </span>
                  </GridListItem>
                );
              }}
            </GridList>
          )}
          {reorder.isError && <InlineError>{errorMessage(reorder.error)}</InlineError>}
        </Panel>
      </SidePanelLayout>
    </>
  );
}

interface ShortcutPanelProps {
  /** Sem atalho: criação */
  shortcut?: Shortcut;
  accountOptions: ComboOption[];
  categories: CategoryLookup;
  tags: TagLookup;
  onClose: () => void;
  onSaved: (shortcut: Shortcut) => void;
  onDeleted?: () => void;
}

function ShortcutPanel({ shortcut, accountOptions, categories, tags, onClose, onSaved, onDeleted }: ShortcutPanelProps) {
  const [name, setName] = useState(shortcut?.name ?? "");
  const [type, setType] = useState<EntryType>(shortcut?.type ?? "Expense");
  const [amount, setAmount] = useState<number | null>(shortcut?.amount ?? null);
  const [accountId, setAccountId] = useState<string | null>(shortcut?.accountId ?? null);
  const [categoryId, setCategoryId] = useState<string | null>(shortcut?.categoryId ?? null);
  const [tagId, setTagId] = useState<string | null>(shortcut?.tagId ?? null);
  const [description, setDescription] = useState(shortcut?.description ?? "");
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveShortcut();
  const remove = useDeleteShortcut();

  const category = categories.get(categoryId);
  const errors = {
    name: nameError(name, 2),
    account: accountId ? undefined : "Escolha a conta.",
    category: category && category.type !== type ? "Essa categoria é do outro tipo." : undefined,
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
    remove.reset();
    if (errors.name || errors.account || errors.category) return;
    save.mutate(
      { id: shortcut?.id, input: { name, type, amount, accountId: accountId!, categoryId, tagId, description } },
      {
        onSuccess: (result) => {
          setSaved(true);
          onSaved(result);
        },
      },
    );
  }

  return (
    <SidePanel title={shortcut ? shortcut.name : "Novo atalho"} onClose={onClose}>
      <form onSubmit={submit} noValidate className={categoryStyles.form}>
        <FormGrid>
          <TextField
            label="Nome"
            value={name}
            onChange={edit(setName)}
            isRequired
            autoFocus={!shortcut}
            maxLength={50}
            placeholder="Ex.: Coca Picpay"
            errorMessage={submitted ? errors.name : undefined}
          />
          <span className={panelStyles.label}>Tipo</span>
          <span className={panelStyles.control}>
            <SegmentedControl
              aria-label="Tipo"
              options={TYPE_OPTIONS}
              value={type}
              onChange={edit((next: EntryType) => {
                setType(next);
                if (category && category.type !== next) setCategoryId(null);
                if (next !== "Expense") setTagId(null);
              })}
            />
          </span>
          <MoneyField
            label="Valor"
            value={amount}
            onChange={edit(setAmount)}
            description="Em branco: digitado a cada vez (ex.: Uber)."
          />
          <ComboBox
            label="Conta"
            options={accountOptions}
            value={accountId}
            onChange={edit(setAccountId)}
            placeholder="Buscar conta, cartão ou pessoa…"
            isRequired
            errorMessage={submitted ? errors.account : undefined}
          />
          <ComboBox
            label="Categoria"
            options={categories.options(type)}
            value={categoryId}
            onChange={edit(setCategoryId)}
            placeholder="Buscar categoria ou grupo…"
            errorMessage={submitted ? errors.category : undefined}
          />
          {type === "Expense" && (
            <ComboBox
              label="Marcador"
              options={tags.options}
              value={tagId}
              onChange={edit((next: string | null) => {
                setTagId(next);
                const fallback = tags.get(next)?.defaultCategoryId;
                if (!categoryId && fallback) setCategoryId(fallback);
              })}
              placeholder="Opcional (ex.: Coca)"
            />
          )}
          <TextField label="Descrição" value={description} onChange={edit(setDescription)} maxLength={255} />
        </FormGrid>
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {shortcut ? "Salvar" : "Criar atalho"}
          </Button>
          {shortcut && (
            <ConfirmDelete
              question="Excluir este atalho?"
              isPending={remove.isPending}
              onConfirm={() => {
                save.reset();
                remove.mutate(shortcut.id, { onSuccess: onDeleted });
              }}
            />
          )}
          {saved && !save.isPending && (
            <span className={categoryStyles.saved} role="status">
              Salvo.
            </span>
          )}
        </PanelActions>
        {remove.isError && <InlineError>{errorMessage(remove.error)}</InlineError>}
      </form>
    </SidePanel>
  );
}
