//ILoginRepository
public interface ILoginRepository
{
    //Set Locked Login
    Task SetLockedLoginAsync(int customerId, bool locked);
}