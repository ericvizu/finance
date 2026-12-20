import { useContext, useEffect, useRef, useState, type CSSProperties, type KeyboardEvent } from "react";
import {
  Button as AriaButton,
  ComboBox as AriaComboBox,
  ComboBoxStateContext,
  Group,
  Input,
  ListBox,
  ListBoxItem,
  Popover,
  type Key,
} from "react-aria-components";
import { ChevronDown, Plus } from "lucide-react";
import { FieldClear } from "./FieldClear";
import { FieldHelp, FieldLabel, type FieldBaseProps } from "./TextField";
import { findExact, isGroupName, searchOptions, type ComboOption } from "./comboSearch";
import styles from "./field.module.css";
import comboStyles from "./ComboBox.module.css";

export type { ComboOption } from "./comboSearch";

const CREATE = "__create__";

type Item =
  | { id: string; kind: "option"; option: ComboOption; alias?: string }
  | { id: typeof CREATE; kind: "create"; text: string };

export interface ComboBoxProps extends FieldBaseProps {
  options: readonly ComboOption[];
  value: string | null;
  onChange: (id: string | null) => void;
  placeholder?: string;
  /** Mostra "Criar “texto”" quando o digitado não é nome, apelido nem grupo de nenhuma opção */
  onCreate?: (text: string) => void;
  /** Texto pequeno ao lado do "Criar" */
  createHint?: string;
  isRequired?: boolean;
  isDisabled?: boolean;
  autoFocus?: boolean;
  /** Mostra o "×" que limpa o campo (padrão: quando não é obrigatório) */
  isClearable?: boolean;
  "aria-label"?: string;
}

// Lista com busca: acha pelo nome, pelo grupo (digitar "Comida" mostra tudo dele) ou pelo começo de um apelido.
// Ao confirmar (Enter ou sair do campo), um nome ou apelido digitado por inteiro vira a opção (ex.: "pdq" → Pão de queijo);
// Esc desiste do que foi digitado. Só vale o que está na lista: um texto que não leva a nenhuma opção não é salvo
// (o campo volta para a opção escolhida e avisa), e o Enter com ele não chega ao formulário.
export function ComboBox({
  label,
  description,
  errorMessage,
  options,
  value,
  onChange,
  placeholder,
  onCreate,
  createHint = "abre o cadastro",
  isClearable: clearableProp,
  ...props
}: ComboBoxProps) {
  const isClearable = clearableProp ?? !props.isRequired;
  const inputRef = useRef<HTMLInputElement>(null);
  const selected = options.find((o) => o.id === value) ?? null;
  const [input, setInput] = useState(selected?.name ?? "");
  // null = mostrar tudo (acabou de abrir ou escolher); texto = filtrar pelo que foi digitado
  const [query, setQuery] = useState<string | null>(null);
  const [closeSignal, setCloseSignal] = useState(0);
  // Texto que foi digitado e não estava na lista: fica o aviso no campo até mexer de novo
  const [rejected, setRejected] = useState<string | null>(null);

  // Valor trocado por fora (ou opções que chegaram depois): o texto acompanha a opção escolhida
  const syncKey = `${value}|${selected?.name ?? ""}`;
  const [lastSync, setLastSync] = useState(syncKey);
  if (syncKey !== lastSync) {
    setLastSync(syncKey);
    setInput(selected?.name ?? "");
    setQuery(null);
    setRejected(null);
  }

  const matches = searchOptions(options, query ?? "");
  const typed = query?.trim() ?? "";
  const items: Item[] = matches.map(({ option, alias }) => ({ id: option.id, kind: "option", option, alias }));
  if (onCreate && typed && !findExact(options, typed) && !isGroupName(options, typed)) {
    items.push({ id: CREATE, kind: "create", text: typed });
  }

  function pick(option: ComboOption | null) {
    setInput(option?.name ?? "");
    setQuery(null);
    if ((option?.id ?? null) !== value) onChange(option?.id ?? null);
  }

  // O que o texto digitado vira ao confirmar: vazio limpa; nome ou apelido exato, ou um único resultado, escolhe;
  // texto que não leva a nada volta para a opção escolhida
  function resolveTyped(): ComboOption | null {
    const text = input.trim();
    if (!text) return null;
    const exact = findExact(options, text);
    if (exact) return exact;
    if (query !== null && matches.length === 1) return matches[0].option;
    return selected;
  }

  // O texto digitado não leva a nenhuma opção (vai voltar para a escolhida): o que avisar
  function unresolvedText(target: ComboOption | null): string | null {
    const text = input.trim();
    return text && target === selected && text !== (selected?.name ?? "") ? text : null;
  }

  function handleSelectionChange(key: Key | null) {
    if (key === CREATE) {
      onCreate?.(typed);
      inputRef.current?.blur();
      return;
    }
    const chosen = key === null ? null : (options.find((o) => o.id === key) ?? null);
    if (chosen && chosen.id !== value) return pick(chosen);
    // Mesmo valor: o campo perdeu o foco ou clicou na opção já escolhida
    const target = resolveTyped();
    setRejected(unresolvedText(target));
    pick(target);
  }

  // Enter e Esc com texto editado são resolvidos aqui, antes do React Aria: pelo caminho dele a lista fecha
  // antes de o texto mudar e reabre logo depois (a opção escolhida pode não estar na lista filtrada)
  function handleKeyDownCapture(e: KeyboardEvent) {
    const highlighted = inputRef.current?.getAttribute("aria-activedescendant");
    if (e.key === "Enter" && !highlighted) {
      const target = resolveTyped();
      const unresolved = unresolvedText(target);
      if (unresolved) {
        // Não salva o formulário com um texto que não é opção: avisa e fica no campo
        e.preventDefault();
        e.stopPropagation();
        setRejected(unresolved);
        pick(target);
        setCloseSignal((n) => n + 1);
        return;
      }
      if ((target?.id ?? null) !== value) {
        e.preventDefault();
        e.stopPropagation();
        pick(target);
      }
    }
    if (e.key === "Escape" && input !== (selected?.name ?? "")) {
      e.preventDefault();
      e.stopPropagation();
      pick(selected);
      setCloseSignal((n) => n + 1);
    }
  }

  return (
    <AriaComboBox
      {...props}
      items={items}
      selectedKey={value}
      onSelectionChange={handleSelectionChange}
      inputValue={input}
      onInputChange={(text) => {
        setInput(text);
        setRejected(null);
        setQuery(text === selected?.name ? null : text);
      }}
      onOpenChange={(isOpen, trigger) => {
        if (isOpen && trigger !== "input") setQuery(null);
      }}
      menuTrigger="focus"
      allowsEmptyCollection
      isInvalid={errorMessage || rejected ? true : undefined}
      className={styles.field}
    >
      <CloseMenu signal={closeSignal} />
      <FieldLabel label={label} isRequired={props.isRequired} />
      <Group className={styles.control} onKeyDownCapture={handleKeyDownCapture}>
        {selected?.color && input === selected.name && (
          <i
            className={comboStyles.dot}
            data-parent={selected.isParent || undefined}
            style={{ "--c": selected.color } as CSSProperties}
            aria-hidden
          />
        )}
        <Input ref={inputRef} className={styles.input} placeholder={placeholder} />
        {isClearable && !props.isDisabled && (value !== null || input) && (
          <FieldClear
            label={label}
            onClear={() => {
              setRejected(null);
              pick(null);
            }}
          />
        )}
        <AriaButton className={styles.trigger} aria-label="Mostrar opções">
          <ChevronDown size={16} />
        </AriaButton>
      </Group>
      <FieldHelp
        description={description}
        errorMessage={
          errorMessage ??
          (rejected
            ? `“${rejected}” não está na lista: escolha uma opção${onCreate ? " ou crie pelo “Criar”" : ""}.`
            : undefined)
        }
      />
      <Popover className={styles.popover} offset={6} placement="bottom start">
        <ListBox<Item>
          className={styles.listbox}
          renderEmptyState={() => <div className={styles.empty}>Nenhum resultado</div>}
        >
          {(item) =>
            item.kind === "create" ? (
              <ListBoxItem
                id={CREATE}
                textValue={`Criar ${item.text}`}
                className={`${styles.option} ${comboStyles.create}`}
              >
                <Plus size={14} aria-hidden />
                Criar “{item.text}”<small className={comboStyles.hint}>{createHint}</small>
              </ListBoxItem>
            ) : (
              <ListBoxItem id={item.id} textValue={item.option.name} className={styles.option}>
                <span className={comboStyles.name}>{item.option.name}</span>
                {item.alias && <span className={comboStyles.alias}>{item.alias}</span>}
                {item.option.group && (
                  <small className={comboStyles.group}>
                    {item.option.color && (
                      <i
                        className={comboStyles.dot}
                        data-parent={item.option.isParent || undefined}
                        style={{ "--c": item.option.color } as CSSProperties}
                      />
                    )}
                    {item.option.group}
                  </small>
                )}
              </ListBoxItem>
            )
          }
        </ListBox>
      </Popover>
    </AriaComboBox>
  );
}

// Fecha a lista no mesmo ciclo em que o texto voltou: o efeito do filho roda antes do efeito do React Aria
// que reabriria a lista por causa da mudança de texto
function CloseMenu({ signal }: { signal: number }) {
  const state = useContext(ComboBoxStateContext);
  const lastSignal = useRef(signal);
  useEffect(() => {
    if (signal === lastSignal.current) return;
    lastSignal.current = signal;
    if (state?.isOpen) state.toggle();
  });
  return null;
}
