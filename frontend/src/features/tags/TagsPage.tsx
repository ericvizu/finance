import { useState, type CSSProperties, type FormEvent } from "react";
import { GridList, GridListItem } from "react-aria-components";
import { Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { ComboBox } from "../../components/ui/ComboBox";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { monthBounds, monthName, todayIso } from "../../lib/date";
import { formatMoney } from "../../lib/money";
import { nameError } from "../../lib/validation";
import { AliasesField } from "../categories/AliasesField";
import categoryStyles from "../categories/CategoriesPage.module.css";
import { useCategoryLookup, type CategoryLookup } from "../transactions/categoryLookup";
import { useDeleteTag, useSaveTag, useTags, useTagTotals, type Tag, type TagTotal } from "./tagsApi";
import styles from "./TagsPage.module.css";

const NEW = "new";

// Cadastro de marcadores: o que foi comprado (Coca, Monster), com apelidos e a categoria padrão de cada um
export default function TagsPage() {
  const [selected, setSelected] = useState<string | null>(null);
  const [created, setCreated] = useState<{ count: number; name: string } | null>(null);
  const tags = useTags();
  const month = monthBounds(todayIso());
  const totals = useTagTotals(month.from, month.to);
  const lookup = useCategoryLookup();
  const current = tags.data?.find((t) => t.id === selected);
  const totalOf = (id: string) => totals.data?.find((t) => t.tagId === id);
  const monthLabel = monthName(Number(month.from.slice(5, 7)));

  let panel;
  if (selected === NEW) {
    panel = (
      <TagPanel
        key={`${NEW}-${created?.count ?? 0}`}
        lookup={lookup}
        createdName={created?.name}
        onClose={() => {
          setCreated(null);
          setSelected(null);
        }}
        onSaved={(tag) => setCreated((c) => ({ count: (c?.count ?? 0) + 1, name: tag.name }))}
      />
    );
  } else if (current) {
    panel = (
      <TagPanel
        key={current.id}
        tag={current}
        lookup={lookup}
        onClose={() => setSelected(null)}
        onSaved={(tag) => setSelected(tag.id)}
        onDeleted={() => setSelected(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Marcador" idle>
        <PanelNote>
          Marcadores dizem o que foi comprado (Coca, Monster), sem mexer na categoria do orçamento. Clique num
          marcador para editar, ou crie um novo.
        </PanelNote>
      </SidePanel>
    );
  }

  const count = tags.data?.length ?? 0;
  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Marcadores"
        actions={
          <Button
            variant="primary"
            onPress={() => {
              setCreated(null);
              setSelected(NEW);
            }}
          >
            <Plus size={16} aria-hidden />
            Novo marcador
          </Button>
        }
      />
      <SidePanelLayout panel={panel}>
        <Panel
          title="Marcadores"
          subtitle={tags.data && `${count} ${count === 1 ? "marcador" : "marcadores"} · gasto em ${monthLabel}`}
        >
          {tags.isPending ? (
            <LoadingState />
          ) : tags.isError ? (
            <ErrorState message={errorMessage(tags.error)} onRetry={() => tags.refetch()} />
          ) : (
            <GridList
              aria-label="Marcadores"
              items={tags.data}
              // As linhas ficam em cache: totais e categorias que chegam depois precisam avisar que mudaram
              dependencies={[totals.data, lookup.all.length]}
              selectionMode="single"
              selectionBehavior="replace"
              disallowEmptySelection
              selectedKeys={current ? [current.id] : []}
              onSelectionChange={(keys) => {
                const [id] = keys === "all" ? [] : [...keys];
                if (id !== undefined) {
                  setCreated(null);
                  setSelected(String(id));
                }
              }}
              renderEmptyState={() => (
                <div className={categoryStyles.empty}>
                  Nenhum marcador ainda. Crie um em Novo marcador, ou transforme uma subcategoria em Categorias.
                </div>
              )}
              className={styles.list}
            >
              {(tag) => <TagRow tag={tag} lookup={lookup} total={totalOf(tag.id)} />}
            </GridList>
          )}
        </Panel>
      </SidePanelLayout>
    </>
  );
}

function TagRow({ tag, lookup, total }: { tag: Tag; lookup: CategoryLookup; total: TagTotal | undefined }) {
  const amount = total?.amount ?? 0;
  const units = total?.units ?? 0;
  const category = lookup.get(tag.defaultCategoryId);
  const shown = tag.aliases.slice(0, 2);
  const hidden = tag.aliases.length - shown.length;
  return (
    <GridListItem id={tag.id} textValue={tag.name} className={styles.row}>
      <span className={styles.name}>{tag.name}</span>
      <span className={categoryStyles.aliases}>
        {shown.map((alias) => (
          <span key={alias} className={categoryStyles.aliasChip}>
            {alias}
          </span>
        ))}
        {hidden > 0 && (
          <span className={`${categoryStyles.aliasChip} ${categoryStyles.more}`} title={tag.aliases.slice(2).join(", ")}>
            +{hidden}
          </span>
        )}
      </span>
      <span className={styles.category}>
        {category && (
          <>
            <span className={styles.dot} style={{ "--c": category.color ?? undefined } as CSSProperties} aria-hidden />
            {category.groupName ? `${category.groupName} › ${category.name}` : category.name}
          </>
        )}
      </span>
      <span className={styles.total} data-zero={amount === 0 || undefined}>
        {formatMoney(amount)}
        {/* Quantas unidades e o preço médio de cada uma no mês ("23 un. · R$ 1,91 cada") */}
        {units > 0 && (
          <small className={styles.units}>
            {units} un. · {formatMoney(Math.round((amount / units) * 100) / 100)} cada
          </small>
        )}
      </span>
    </GridListItem>
  );
}

interface TagPanelProps {
  /** Sem marcador: criação */
  tag?: Tag;
  lookup: CategoryLookup;
  createdName?: string;
  onClose: () => void;
  onSaved: (tag: Tag) => void;
  onDeleted?: () => void;
}

function TagPanel({ tag, lookup, createdName, onClose, onSaved, onDeleted }: TagPanelProps) {
  const [name, setName] = useState(tag?.name ?? "");
  const [defaultCategoryId, setDefaultCategoryId] = useState<string | null>(tag?.defaultCategoryId ?? null);
  const [aliases, setAliases] = useState<string[]>(tag?.aliases ?? []);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveTag();
  const remove = useDeleteTag();

  const error = nameError(name, 2);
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
    if (error) return;
    save.mutate(
      { id: tag?.id, input: { name, defaultCategoryId, aliases } },
      {
        onSuccess: (result) => {
          setSaved(true);
          onSaved(result);
        },
      },
    );
  }

  const category = lookup.get(defaultCategoryId);
  return (
    <SidePanel title={tag ? tag.name : "Novo marcador"} onClose={onClose}>
      <form onSubmit={submit} noValidate className={categoryStyles.form}>
        {createdName && (
          <PanelNote>
            <span role="status">“{createdName}” criado. Preencha o próximo.</span>
          </PanelNote>
        )}
        <FormGrid>
          <TextField
            label="Nome"
            value={name}
            onChange={edit(setName)}
            isRequired
            autoFocus={!tag}
            maxLength={50}
            errorMessage={submitted ? error : undefined}
          />
          <ComboBox
            label="Categoria padrão"
            options={lookup.options("Expense")}
            value={defaultCategoryId}
            onChange={edit(setDefaultCategoryId)}
            placeholder="Nenhuma"
            description="Usada no lançamento rápido quando só o marcador é digitado."
          />
          <AliasesField value={aliases} onChange={edit(setAliases)} />
        </FormGrid>
        <PanelNote>
          {name.trim() && category
            ? `“5 ${aliases[0] ?? name.trim().toLowerCase()}” no lançamento rápido vira ${name.trim()} em ${category.name}.`
            : "No lançamento rápido, o nome ou um apelido acha o marcador (ex.: “5 monster”)."}
        </PanelNote>
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {tag ? "Salvar" : "Criar marcador"}
          </Button>
          {tag && (
            <ConfirmDelete
              question="Excluir este marcador?"
              isPending={remove.isPending}
              onConfirm={() => {
                save.reset();
                remove.mutate(tag.id, { onSuccess: onDeleted });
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
        {tag && <PanelNote>Ao excluir, os lançamentos continuam, com a categoria e o valor, só que sem o marcador.</PanelNote>}
      </form>
    </SidePanel>
  );
}
