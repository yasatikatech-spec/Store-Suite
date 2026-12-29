namespace StoreSuiteSM.Domain.Enums;

// Whether WE have paid the supplier for this purchase order - distinct from PaymentStatus (Sale),
// which tracks whether a customer paid US. Named separately so "Payment Status" never reads
// ambiguously depending on which page you're looking at.
public enum SupplierPaymentStatus
{
    Unpaid = 0,
    Partial = 1,
    Paid = 2
}
