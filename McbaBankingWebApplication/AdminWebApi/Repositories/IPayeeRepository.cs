//IPayeeRepository
public interface IPayeeRepository
{
    //Get All Payee Details
    Task<List<Payee>> GetAllPayeeDetailsAsync();
    //Filter Payees by postcode
    Task<List<Payee>> FilterPayeeByPostcodeAsync(string postcode);
    //Get Payee details by ID
    Task<Payee?> GetPayeeDetailsByIdAsync(int id);
    //Get Payee Details
    Task UpdatePayeeDetailsAsync(Payee p);
}
