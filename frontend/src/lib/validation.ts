// Validações repetidas nos formulários (as mesmas regras da API, para avisar antes de enviar)

export function nameError(name: string, min: number, max = 100): string | undefined {
  const length = name.trim().length;
  if (length === 0) return "Informe o nome.";
  if (length < min || length > max) return `O nome precisa ter de ${min} a ${max} caracteres.`;
  return undefined;
}
