namespace Finance.Enums;

// Kind of account, sent as text in JSON ("Bank", "CreditCard"...)
public enum AccountType
{
    Bank,       // checking, savings or digital account
    CreditCard,
    Cash,
    Person      // money lent to or owed by someone (base for the People screen)
}
