import { Button as AriaButton } from "react-aria-components";
import { Plus, Split, X } from "lucide-react";
import { IconButton } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { MoneyField } from "../../components/ui/MoneyField";
import { QuantityField } from "../../components/ui/QuantityField";
import { formatCents } from "../../lib/money";
import { itemsSum, MAX_ITEMS, newItem, type ItemDraft } from "./itemsDraft";
import styles from "./ItemsEditor.module.css";

interface ItemsEditorProps {
  items: ItemDraft[];
  /** Total do lançamento em centavos: os itens precisam somar exatamente isso */
  total: number | null;
  categoryOptions: ComboOption[];
  /** Marcadores (Coca, Monster): escolher um num item sem categoria já põe a categoria padrão dele */
  tagOptions?: ComboOption[];
  tagDefaultCategory?: (tagId: string) => string | null;
  onChange: (items: ItemDraft[]) => void;
  /** Volta a ser um lançamento comum (com categoria própria) */
  onRemoveAll: () => void;
  errorMessage?: string;
}

// Itens de uma compra mista (Monster + pão de queijo na mesma compra): cada um com categoria e valor;
// a soma precisa bater com o total, que continua igual ao do banco
export function ItemsEditor({
  items,
  total,
  categoryOptions,
  tagOptions = [],
  tagDefaultCategory,
  onChange,
  onRemoveAll,
  errorMessage,
}: ItemsEditorProps) {
  const sum = itemsSum(items);
  const diff = (total ?? 0) - sum;
  const update = (key: string, changes: Partial<ItemDraft>) =>
    onChange(items.map((item) => (item.key === key ? { ...item, ...changes } : item)));

  return (
    <div className={styles.box} role="group" aria-label="Itens do lançamento">
      <div className={styles.title}>
        <span>Itens — o total continua igual ao do banco</span>
        <AriaButton className={styles.link} onPress={onRemoveAll}>
          <X size={12} aria-hidden />
          Remover detalhamento
        </AriaButton>
      </div>
      {items.map((item, index) => (
        <div key={item.key} className={styles.row}>
          <div className={styles.category}>
            <ComboBox
              aria-label={`Categoria do item ${index + 1}`}
              options={categoryOptions}
              value={item.categoryId}
              onChange={(categoryId) => update(item.key, { categoryId })}
              placeholder="Categoria…"
            />
            {tagOptions.length > 0 && (
              <ComboBox
                aria-label={`Marcador do item ${index + 1}`}
                options={tagOptions}
                value={item.tagId ?? null}
                onChange={(tagId) =>
                  update(item.key, {
                    tagId,
                    categoryId: item.categoryId ?? (tagId ? (tagDefaultCategory?.(tagId) ?? null) : null),
                  })
                }
                placeholder="Marcador (opcional)…"
              />
            )}
            {item.description && <small className={styles.note}>{item.description}</small>}
          </div>
          <QuantityField
            aria-label={`Quantidade do item ${index + 1}`}
            value={item.quantity ?? null}
            onChange={(quantity) => update(item.key, { quantity })}
          />
          <MoneyField
            aria-label={`Valor do item ${index + 1}`}
            value={item.amount}
            onChange={(amount) => update(item.key, { amount })}
          />
          <IconButton
            label={`Tirar o item ${index + 1}`}
            size="sm"
            onPress={() => onChange(items.filter((i) => i.key !== item.key))}
          >
            <X size={14} />
          </IconButton>
        </div>
      ))}
      {items.length < MAX_ITEMS && (
        <AriaButton
          className={styles.link}
          // O novo item já vem com o que falta para fechar o total
          onPress={() => onChange([...items, newItem(null, diff > 0 ? diff : null)])}
        >
          <Plus size={12} aria-hidden />
          Outro item
        </AriaButton>
      )}
      <div className={styles.sum} aria-live="polite">
        <span>Soma dos itens</span>
        <span className="num">
          <b className={total !== null && diff === 0 ? "pos" : "neg"}>{formatCents(sum)}</b>
          {total !== null && <> de {formatCents(total)}</>}
          {total !== null && diff === 0 && " ✓"}
          {total !== null && diff > 0 && ` · faltam ${formatCents(diff)}`}
          {total !== null && diff < 0 && ` · passou ${formatCents(-diff)}`}
        </span>
      </div>
      {errorMessage && (
        <p className={styles.error} role="alert">
          {errorMessage}
        </p>
      )}
    </div>
  );
}

// Link "Detalhar em itens" para um lançamento comum
export function SplitLink({ onPress, hint }: { onPress: () => void; hint?: string }) {
  return (
    <AriaButton className={styles.link} onPress={onPress}>
      <Split size={12} aria-hidden />
      Detalhar em itens{hint && ` (${hint})`}
    </AriaButton>
  );
}
