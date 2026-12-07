import styles from "./InstallmentTag.module.css";

// "4 de 6" ao lado da descrição de uma parcela
export function InstallmentTag({
  line,
}: {
  line: { installmentNumber: number | null; installmentCount: number | null };
}) {
  if (!line.installmentNumber || !line.installmentCount) return null;
  return (
    <span className={styles.tag}>
      {line.installmentNumber} de {line.installmentCount}
    </span>
  );
}
