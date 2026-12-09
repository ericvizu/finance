import { Hash } from "lucide-react";
import styles from "./TagBadge.module.css";

// Marcador ao lado da descrição ("# Coca")
export function TagBadge({ name }: { name: string | null | undefined }) {
  if (!name) return null;
  return (
    <span className={styles.badge} title={`Marcador ${name}`}>
      <Hash size={10} aria-hidden />
      {name}
    </span>
  );
}
