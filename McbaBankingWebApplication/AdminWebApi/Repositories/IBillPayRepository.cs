//IBillPayRepository
public interface IBillPayRepository
{
    //Get All Bill Details
    Task<List<BillPay>> GetBillDetailsAsync(int? customerId = null);
    //Set Bill Payment Status
    Task SetPaymentStatusAsync(int id, PaymentStatus status);
}
