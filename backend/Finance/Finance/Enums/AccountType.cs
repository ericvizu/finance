namespace Finance.Enums;

// Kind of account, sent as text in JSON ("Bank", "CreditCard"...)
public enum AccountType
{
    Bank,       // checking, savings or digital account
    CreditCard,
    Cash,
    Person,     // money lent to or owed by someone (base for the People screen)
    External    // "Fora do app": one hidden account per user, the other side of money put in or taken out of a
                // cofrinho from accounts the app doesn't follow. Never listed, edited or chosen as an account
}
