import { Hash } from "lucide-react";
import styles from "./TagBadge.module.css";

// Marcador ao lado da descrição ("# Coca", "# 3× Pão de queijo"); sem marcador, só a quantidade quando passa de 1 ("3 un.")
export function TagBadge({ name, quantity = 1 }: { name: string | null | undefined; quantity?: number }) {
  const many = quantity > 1;
  if (!name && !many) return null;
  if (!name)
    return (
      <span className={styles.badge} title={`${quantity} unidades`}>
        {quantity} un.
      </span>
    );
  return (
    <span className={styles.badge} title={many ? `${quantity} × marcador ${name}` : `Marcador ${name}`}>
      <Hash size={10} aria-hidden />
      {many && `${quantity}× `}
      {name}
    </span>
  );
}
