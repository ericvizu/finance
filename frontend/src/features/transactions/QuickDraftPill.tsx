import { useLocation, useNavigate } from "react-router";
import { Button as AriaButton } from "react-aria-components";
import { formatCents } from "../../lib/money";
import { useCategoryLookup } from "./categoryLookup";
import { quickHasContent, setQuick, useQuick } from "./quickDraftStore";
import styles from "./QuickDraftPill.module.css";

// Telas que já mostram o lançamento rápido (Início e Lançamentos): nelas o aviso não aparece
const QUICK_PAGES = ["/", "/transactions"];

// Rascunho do lançamento rápido em andamento, visto de outra tela: um clique volta para ele
export function QuickDraftPill() {
  const quick = useQuick();
  const location = useLocation();
  const navigate = useNavigate();
  const categories = useCategoryLookup();

  if (QUICK_PAGES.includes(location.pathname) || !quickHasContent(quick)) return null;
  const category = categories.get(quick.draft.categoryId);

  return (
    <div className={styles.pill} role="status">
      <span>
        Lançamento rápido em andamento
        {quick.draft.amount ? (
          <>
            {" · "}
            <b className="num">{formatCents(quick.draft.amount)}</b>
          </>
        ) : null}
        {category && ` · ${category.name}`}
      </span>
      <AriaButton
        className={styles.back}
        onPress={() => {
          setQuick({ open: true });
          navigate(quick.returnTo ?? "/transactions", { state: { focusQuick: true } });
        }}
      >
        Voltar a ele
      </AriaButton>
    </div>
  );
}
