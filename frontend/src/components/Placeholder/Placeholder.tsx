import styles from "./Placeholder.module.css";

// Página ainda não implementada: diz em qual passo do roadmap ela chega
export function Placeholder({ step }: { step: string }) {
  return (
    <section className={styles.box}>
      <p>Em construção.</p>
      <p className={styles.step}>Chega no passo {step} do roadmap.</p>
    </section>
  );
}
