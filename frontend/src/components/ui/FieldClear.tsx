import { X } from "lucide-react";
import styles from "./field.module.css";

// "×" dos campos opcionais (filtros, categoria opcional, fim "Sem fim"…): limpa só aquele campo.
// Botão nativo de propósito: um Button do React Aria dentro de Select/ComboBox vira o gatilho da lista (pelo contexto).
// Fora da ordem do Tab, para não dobrar as paradas do teclado: no teclado, apagar o texto (ou Delete no Select) faz o mesmo.
export function FieldClear({ label, onClear }: { label?: string; onClear: () => void }) {
  return (
    <button
      type="button"
      className={styles.clear}
      aria-label={label ? `Limpar ${label}` : "Limpar"}
      tabIndex={-1}
      // Não tira o foco de onde está (nem abre a lista do campo)
      onMouseDown={(e) => e.preventDefault()}
      onPointerDown={(e) => e.stopPropagation()}
      onClick={(e) => {
        e.stopPropagation();
        onClear();
      }}
    >
      <X size={14} aria-hidden />
    </button>
  );
}
