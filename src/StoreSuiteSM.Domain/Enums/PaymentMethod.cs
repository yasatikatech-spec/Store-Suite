using System.ComponentModel.DataAnnotations;

namespace StoreSuiteSM.Domain.Enums;

public enum PaymentMethod
{
    Cash,
    [Display(Name = "Bank Transfer")]
    BankTransfer,
    [Display(Name = "UPI")]
    Upi,
    Cheque,
    Other
}
