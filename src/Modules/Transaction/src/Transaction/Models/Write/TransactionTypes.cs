namespace Transaction.Transaction.Models.Write;

public enum TransactionType
{
    P2PTransfer,
    MerchantPayment,
    FloatRecharge,
    FloatTopUp,
    Withdrawal,
    Refund,
    Fee,
    Adjustment
}

public enum TransactionStatus
{
    Initiated,
    Reserved,
    Credited,
    Completed,
    Failed,
    Reversed,
    Expired,
    RefundPending,
    ManualReview 
}