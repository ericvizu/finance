namespace Finance.Features.Imports;

// What is wrong with a row of the file, besides an account or category the app doesn't know (the screen translates)
public enum ImportRowError
{
    MissingDate,          // Data is empty
    InvalidDate,          // Data isn't a date (dd/mm/yyyy or yyyy-mm-dd)
    MissingAmount,        // Valor is empty
    InvalidAmount,        // Valor isn't a number greater than zero
    InvalidType,          // Tipo isn't Despesa or Receita
    MissingAccount,       // Conta is empty
    CategoryOfOtherType,  // the category exists, but for the other type (e.g. an income category in an expense)
    DescriptionTooLong    // Descrição has more than 255 characters
}
