import type { ComboOption } from "../../components/ui/ComboBox";
import { buildTree, useCategories, type Category, type CategoryType } from "../categories/categoriesApi";

// Como uma categoria aparece nos lançamentos: nome, grupo (se for subcategoria) e a cor do grupo
export interface CategoryInfo {
  id: string;
  name: string;
  type: CategoryType;
  groupName: string | null;
  color: string | null;
}

export interface CategoryLookup {
  get: (id: string | null | undefined) => CategoryInfo | undefined;
  /** Opções do combobox: grupos e subcategorias (a busca pelo grupo mostra as subcategorias dele) */
  options: (type?: CategoryType) => ComboOption[];
  /** Só as que podem ir num lançamento ou item (todas; grupos também valem como categoria) */
  all: Category[];
  isPending: boolean;
}

const TYPE_GROUP: Record<CategoryType, string> = { Expense: "Despesa", Income: "Receita" };

// Despesas e receitas juntas, para mostrar qualquer lançamento da lista unificada
export function useCategoryLookup(): CategoryLookup {
  const expense = useCategories("Expense");
  const income = useCategories("Income");
  const all = [...(expense.data ?? []), ...(income.data ?? [])];

  const infos = new Map<string, CategoryInfo>();
  for (const { category, children } of buildTree(all)) {
    infos.set(category.id, {
      id: category.id,
      name: category.name,
      type: category.type,
      groupName: null,
      color: category.color,
    });
    for (const child of children) {
      infos.set(child.id, {
        id: child.id,
        name: child.name,
        type: child.type,
        groupName: category.name,
        color: category.color,
      });
    }
  }

  return {
    get: (id) => (id ? infos.get(id) : undefined),
    options: (type) =>
      buildTree(all.filter((c) => !type || c.type === type)).flatMap(({ category, children }) => [
        {
          id: category.id,
          name: category.name,
          // Grupo ou categoria solta: à direita, o tipo (com os dois tipos na lista dá para saber qual é qual)
          group: type ? (children.length ? "Grupo" : undefined) : TYPE_GROUP[category.type],
          color: category.color,
          isParent: true,
          aliases: category.aliases,
        },
        ...children.map((child) => ({
          id: child.id,
          name: child.name,
          group: category.name,
          color: category.color,
          aliases: child.aliases,
        })),
      ]),
    all,
    isPending: expense.isPending || income.isPending,
  };
}
