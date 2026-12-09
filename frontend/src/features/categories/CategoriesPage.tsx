import { useState, type CSSProperties, type FormEvent } from "react";
import { useLocation, useNavigate } from "react-router";
import { Button as AriaButton, GridList, GridListItem } from "react-aria-components";
import { Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { ComboBox } from "../../components/ui/ComboBox";
import { Select } from "../../components/ui/Select";
import { PanelActions, PanelNote, SidePanel, SidePanelLayout } from "../../components/ui/SidePanel";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { nameError } from "../../lib/validation";
import { AliasesField } from "./AliasesField";
import { ColorField } from "./ColorField";
import {
  buildTree,
  useCategories,
  useDeleteCategory,
  useSaveCategory,
  type Category,
  type CategoryType,
} from "./categoriesApi";
import { finishQuickCreate, readQuickCreate } from "../transactions/quickDraftStore";
import { finishFormCreate } from "../../lib/formDraft";
import { QuickCreateBanner } from "../transactions/QuickCreateBanner";
import { useCategoryLookup } from "../transactions/categoryLookup";
import { useConvertCategoryToTag } from "../tags/tagsApi";
import styles from "./CategoriesPage.module.css";

const TYPES = [
  { value: "Expense", label: "Despesas" },
  { value: "Income", label: "Receitas" },
] as const;

const NEW_GROUP = "new-group";
const NEW_SUB = "new-sub";
const NEW_QUICK = "new-quick";

// Linha da lista: o grupo (ou categoria solta) e, logo abaixo, as subcategorias dele
interface TreeRow {
  id: string;
  category: Category;
  level: 0 | 1;
  childCount: number;
}

// Cadastro de categorias: grupos com subcategorias, cor do grupo e apelidos para a busca
export default function CategoriesPage() {
  // "Criar …" no lançamento rápido abre direto a criação, no tipo do lançamento e com o nome digitado
  const location = useLocation();
  const navigate = useNavigate();
  const quickCreate = readQuickCreate(location.state);
  const [type, setType] = useState<CategoryType>(quickCreate?.type ?? "Expense");
  const [selected, setSelected] = useState<string | null>(quickCreate ? NEW_QUICK : null);
  // Volta para quem abriu: o lançamento rápido ou o formulário do rascunho (que a tela reabre)
  const backToQuick = () =>
    quickCreate &&
    navigate(quickCreate.returnTo, {
      state: quickCreate.target ? { resumeDraft: quickCreate.target } : { focusQuick: true },
    });
  // Grupo em que a nova subcategoria começa (guardado no clique, antes de a seleção mudar)
  const [newParent, setNewParent] = useState<string | null>(null);
  // Criação em sequência: cada categoria criada recomeça o formulário (nova chave) e mostra qual acabou de ser criada
  const [created, setCreated] = useState<{ count: number; name: string } | null>(null);
  const categories = useCategories(type);

  const tree = buildTree(categories.data ?? []);
  const rows: TreeRow[] = tree.flatMap(({ category, children }) => [
    { id: category.id, category, level: 0, childCount: children.length },
    ...children.map((child) => ({ id: child.id, category: child, level: 1 as const, childCount: 0 })),
  ]);
  const groups = tree.map((g) => g.category);
  const current = rows.find((r) => r.id === selected);
  const groupName = (id: string | null) => groups.find((g) => g.id === id)?.name;

  const typeLabel = type === "Expense" ? "despesa" : "receita";

  let panel;
  if (selected === NEW_QUICK && quickCreate) {
    panel = (
      <CategoryPanel
        key={`${NEW_QUICK}-${type}`}
        type={type}
        groups={groups}
        defaultName={quickCreate.name}
        fromQuick
        origin={quickCreate.origin}
        onClose={backToQuick}
        onSaved={(id) => {
          // Categoria do outro tipo não serve para o lançamento: volta sem escolher
          if (type === quickCreate.type) {
            if (quickCreate.target) finishFormCreate(quickCreate.target, "categoryId", id);
            else finishQuickCreate("categoryId", id);
          }
          backToQuick();
        }}
      />
    );
  } else if (selected === NEW_GROUP || selected === NEW_SUB) {
    panel = (
      <CategoryPanel
        // Trocar o tipo recomeça o formulário (o grupo escolhido era do outro tipo); criar uma recomeça para a próxima
        key={`${selected}-${type}-${created?.count ?? 0}`}
        kind={selected === NEW_GROUP ? "group" : "sub"}
        type={type}
        groups={groups}
        defaultParentId={selected === NEW_SUB ? newParent : null}
        createdName={created?.name}
        onClose={() => {
          setCreated(null);
          setSelected(null);
        }}
        onSaved={(_, saved) => {
          // Fica na criação, limpa, no mesmo grupo: dá para criar outra em seguida
          if (selected === NEW_SUB) setNewParent(saved.parentId);
          setCreated((current) => ({ count: (current?.count ?? 0) + 1, name: saved.name }));
        }}
      />
    );
  } else if (current) {
    panel = (
      <CategoryPanel
        key={current.id}
        category={current.category}
        childCount={current.childCount}
        badge={
          current.level === 1 ? groupName(current.category.parentId) : current.childCount > 0 ? "grupo" : undefined
        }
        type={type}
        groups={groups}
        onClose={() => setSelected(null)}
        onSaved={setSelected}
        onDeleted={() => setSelected(null)}
      />
    );
  } else {
    panel = (
      <SidePanel title="Categoria" idle>
        <PanelNote>Clique numa categoria para editar, ou crie um grupo e as subcategorias dele.</PanelNote>
      </SidePanel>
    );
  }

  return (
    <>
      <PageHeader
        section="Cadastros"
        title="Categorias"
        actions={
          <>
            <Button
              onPress={() => {
                setCreated(null);
                setSelected(NEW_GROUP);
              }}
            >
              <Plus size={16} aria-hidden />
              Novo grupo
            </Button>
            <Button
              variant="primary"
              onPress={() => {
                // Já vem no grupo que está aberto (ou no grupo da subcategoria aberta)
                setNewParent(current ? (current.level === 0 ? current.id : current.category.parentId) : null);
                setCreated(null);
                setSelected(NEW_SUB);
              }}
            >
              <Plus size={16} aria-hidden />
              Nova subcategoria
            </Button>
          </>
        }
      />
      <SidePanelLayout panel={panel}>
        <Panel
          title="Grupos e subcategorias"
          subtitle={categories.data && `${rows.length} ${rows.length === 1 ? "categoria" : "categorias"}`}
          actions={
            <SegmentedControl
              aria-label="Tipo das categorias"
              options={TYPES}
              value={type}
              onChange={(next) => {
                setType(next);
                setNewParent(null);
                // A categoria aberta é do outro tipo; uma criação em andamento passa para o tipo novo
                if (selected !== NEW_GROUP && selected !== NEW_SUB && selected !== NEW_QUICK) setSelected(null);
              }}
            />
          }
        >
          {categories.isPending ? (
            <LoadingState />
          ) : categories.isError ? (
            <ErrorState message={errorMessage(categories.error)} onRetry={() => categories.refetch()} />
          ) : (
            <GridList
              aria-label={`Categorias de ${typeLabel}`}
              items={rows}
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
                <div className={styles.empty}>Nenhuma categoria de {typeLabel} ainda. Comece em Novo grupo.</div>
              )}
              className={styles.tree}
            >
              {(row) => (
                <CategoryRow
                  row={row}
                  onAddSub={(groupId) => {
                    setNewParent(groupId);
                    setCreated(null);
                    setSelected(NEW_SUB);
                  }}
                />
              )}
            </GridList>
          )}
        </Panel>
      </SidePanelLayout>
    </>
  );
}

function CategoryRow({ row, onAddSub }: { row: TreeRow; onAddSub: (groupId: string) => void }) {
  const { category, level, childCount } = row;
  const shown = category.aliases.slice(0, 2);
  const hidden = category.aliases.length - shown.length;
  return (
    <GridListItem id={row.id} textValue={category.name} className={level === 0 ? styles.group : styles.sub}>
      {level === 0 && (
        <span
          className={styles.dot}
          data-empty={category.color ? undefined : true}
          style={{ "--c": category.color ?? undefined } as CSSProperties}
          aria-hidden
        />
      )}
      <span className={styles.rowName}>{category.name}</span>
      <span className={styles.aliases}>
        {shown.map((alias) => (
          <span key={alias} className={styles.aliasChip}>
            {alias}
          </span>
        ))}
        {hidden > 0 && (
          <span className={`${styles.aliasChip} ${styles.more}`} title={category.aliases.slice(2).join(", ")}>
            +{hidden}
          </span>
        )}
      </span>
      {/* Coluna vazia nas subcategorias, para os apelidos ficarem alinhados com os do grupo */}
      <span className={styles.count}>
        {childCount === 0 ? "" : `${childCount} ${childCount === 1 ? "subcategoria" : "subcategorias"}`}
      </span>
      {/* Só no topo: uma subcategoria não tem filhas */}
      {level === 0 ? (
        <AriaButton
          className={styles.addSub}
          aria-label={`Nova subcategoria em ${category.name}`}
          onPress={() => onAddSub(category.id)}
        >
          <Plus size={14} aria-hidden />
        </AriaButton>
      ) : (
        <span />
      )}
    </GridListItem>
  );
}

interface CategoryPanelProps {
  /** Sem categoria: criação */
  category?: Category;
  /** Na criação: grupo (fica no topo, com cor) ou subcategoria (dentro de um grupo) */
  kind?: "group" | "sub";
  type: CategoryType;
  /** Categorias do topo do mesmo tipo: as que podem ser grupo */
  groups: Category[];
  childCount?: number;
  defaultParentId?: string | null;
  /** Nome já preenchido na criação */
  defaultName?: string;
  /** Aberto pelo lançamento rápido: categoria solta ou dentro de um grupo; salvar (ou cancelar) volta para ele */
  fromQuick?: boolean;
  /** De onde veio o "Criar" (formulário), para o aviso; sem: o lançamento rápido */
  origin?: string;
  /** Na criação em sequência: o nome da que acabou de ser criada */
  createdName?: string;
  badge?: string;
  onClose: () => void;
  onSaved: (id: string, saved: { name: string; parentId: string | null }) => void;
  onDeleted?: () => void;
}

const NO_GROUP = "none";

function CategoryPanel({
  category,
  kind,
  type,
  groups,
  childCount = 0,
  defaultParentId = null,
  defaultName = "",
  fromQuick,
  origin,
  createdName,
  badge,
  onClose,
  onSaved,
  onDeleted,
}: CategoryPanelProps) {
  const [name, setName] = useState(category?.name ?? defaultName);
  const [parentId, setParentId] = useState<string | null>(category ? category.parentId : defaultParentId);
  const [color, setColor] = useState<string | null>(category?.color ?? null);
  const [aliases, setAliases] = useState<string[]>(category?.aliases ?? []);
  const [submitted, setSubmitted] = useState(false);
  const [saved, setSaved] = useState(false);
  const save = useSaveCategory();
  const remove = useDeleteCategory();
  const navigate = useNavigate();

  const isNewSub = !category && kind === "sub";
  const isNewGroup = !category && kind === "group";
  // Uma categoria não pode ser o próprio grupo
  const groupOptions = groups.filter((g) => g.id !== category?.id).map((g) => ({ value: g.id, label: g.name }));
  const options = isNewSub ? groupOptions : [{ value: NO_GROUP, label: "Nenhum (fica no topo)" }, ...groupOptions];

  const errors = {
    name: nameError(name, 2),
    group: isNewSub && !parentId ? "Escolha o grupo." : undefined,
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
    // Um erro antigo da exclusão não vale mais
    remove.reset();
    if (errors.name || errors.group) return;
    save.mutate(
      // A cor é só dos grupos: subcategoria vai sem
      { id: category?.id, type, input: { name, parentId, color: parentId ? null : color, aliases } },
      {
        onSuccess: (result) => {
          setSaved(true);
          onSaved(result.id, { name: name.trim(), parentId });
        },
      },
    );
  }

  const title = category
    ? category.name
    : fromQuick
      ? "Nova categoria"
      : isNewGroup
        ? "Novo grupo"
        : "Nova subcategoria";
  const submitLabel = category
    ? "Salvar"
    : fromQuick
      ? origin
        ? "Salvar e voltar"
        : "Salvar e voltar ao lançamento"
      : isNewGroup
        ? "Criar grupo"
        : "Criar subcategoria";

  return (
    <SidePanel title={title} badge={badge} onClose={onClose}>
      <form onSubmit={submit} noValidate className={styles.form}>
        {fromQuick && <QuickCreateBanner name={name} origin={origin} />}
        {createdName && (
          <PanelNote>
            <span role="status">
              “{createdName}” criada. Preencha a próxima{isNewSub ? " (o grupo continua o mesmo)" : ""}.
            </span>
          </PanelNote>
        )}
        <FormGrid>
          <TextField
            label="Nome"
            value={name}
            onChange={edit(setName)}
            isRequired
            autoFocus={!category}
            maxLength={100}
            errorMessage={submitted ? errors.name : undefined}
          />
          {!isNewGroup && (
            <Select
              label="Grupo"
              options={options}
              value={parentId ?? (isNewSub ? null : NO_GROUP)}
              onChange={edit((value: string | null) => setParentId(value === NO_GROUP ? null : value))}
              placeholder="Escolha o grupo…"
              isRequired={isNewSub}
              isDisabled={childCount > 0 || (isNewSub && groupOptions.length === 0)}
              description={
                childCount > 0
                  ? "Tem subcategorias, então fica no topo."
                  : isNewSub && groupOptions.length === 0
                    ? "Ainda não há grupos: crie um em Novo grupo."
                    : undefined
              }
              errorMessage={submitted ? errors.group : undefined}
            />
          )}
          {!parentId && !isNewSub && <ColorField value={color} onChange={edit(setColor)} />}
          <AliasesField value={aliases} onChange={edit(setAliases)} />
        </FormGrid>
        <PanelNote>
          {aliases.length > 0 && name.trim()
            ? `Apelidos ajudam a achar a categoria na busca: “${aliases[0]}” já acha ${name.trim()}.`
            : "Apelidos ajudam a achar a categoria na busca (ex.: “pdq” acha Pão de queijo)."}
        </PanelNote>
        {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
        <PanelActions>
          <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
            {submitLabel}
          </Button>
          {fromQuick && (
            <Button size="sm" onPress={onClose}>
              Cancelar e voltar
            </Button>
          )}
          {category && (
            <ConfirmDelete
              question="Excluir esta categoria?"
              isPending={remove.isPending}
              onConfirm={() => {
                save.reset();
                remove.mutate(category.id, { onSuccess: onDeleted });
              }}
            />
          )}
          {saved && !save.isPending && (
            <span className={styles.saved} role="status">
              Salvo.
            </span>
          )}
        </PanelActions>
        {remove.isError && <InlineError>{errorMessage(remove.error)}</InlineError>}
        {category && type === "Expense" && childCount === 0 && (
          <ConvertToTag category={category} onConverted={() => navigate("/tags")} />
        )}
        {category && (
          <PanelNote>
            {childCount > 0
              ? "Para excluir um grupo, mova ou exclua as subcategorias dele antes."
              : "Ao excluir, os lançamentos continuam, só que sem categoria."}
          </PanelNote>
        )}
      </form>
    </SidePanel>
  );
}

// Subcategoria que na verdade é um item (Coca-Cola, Pão de queijo) vira marcador: os lançamentos vão para a
// categoria escolhida (Bebidas), com o marcador, os apelidos passam para ele e a subcategoria some
function ConvertToTag({ category, onConverted }: { category: Category; onConverted: () => void }) {
  const [open, setOpen] = useState(false);
  const [name, setName] = useState(category.name);
  const [targetId, setTargetId] = useState<string | null>(null);
  const [submitted, setSubmitted] = useState(false);
  const lookup = useCategoryLookup();
  const convert = useConvertCategoryToTag();
  const options = lookup.options("Expense").filter((o) => o.id !== category.id);
  const errors = { name: nameError(name, 2), target: targetId ? undefined : "Escolha para onde vão os lançamentos." };

  if (!open) {
    return (
      <PanelActions>
        <Button size="sm" onPress={() => setOpen(true)}>
          Virar marcador…
        </Button>
      </PanelActions>
    );
  }

  return (
    <div className={styles.form}>
      <PanelNote>
        Os lançamentos de {category.name} vão para a categoria escolhida, marcados como “{name.trim() || category.name}”.
        Os apelidos passam para o marcador e a subcategoria é excluída.
      </PanelNote>
      <FormGrid>
        <TextField
          label="Nome do marcador"
          value={name}
          onChange={setName}
          isRequired
          maxLength={50}
          errorMessage={submitted ? errors.name : undefined}
        />
        <ComboBox
          label="Categoria dos lançamentos"
          options={options}
          value={targetId}
          onChange={setTargetId}
          placeholder="Ex.: Bebidas"
          isRequired
          description="Também fica como a categoria padrão do marcador."
          errorMessage={submitted ? errors.target : undefined}
        />
      </FormGrid>
      {convert.isError && <InlineError>{errorMessage(convert.error)}</InlineError>}
      <PanelActions>
        <Button
          size="sm"
          variant="primary"
          isPending={convert.isPending}
          onPress={() => {
            setSubmitted(true);
            if (errors.name || !targetId) return;
            convert.mutate({ categoryId: category.id, targetCategoryId: targetId, name }, { onSuccess: onConverted });
          }}
        >
          Virar marcador
        </Button>
        <Button size="sm" onPress={() => setOpen(false)}>
          Cancelar
        </Button>
      </PanelActions>
    </div>
  );
}
