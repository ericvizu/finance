namespace Finance.Enums;

// Kind of payslip line, sent as text in JSON ("Earning", "Deduction"...)
public enum PayslipItemType
{
    Earning,          // added to the gross: overtime, 1/3 of vacation, bonus
    Deduction,        // taken from the gross: INSS, IRRF, VT + VR, health plan
    Advance,          // money received in advance (e.g. vacation advance), paid back in the following months
    AdvanceRepayment  // the part of an advance discounted in a later payslip
}
