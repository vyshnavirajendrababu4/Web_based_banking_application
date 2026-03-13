using Microsoft.AspNetCore.Http;
using System.Security.Claims;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;

    public CurrentUser(IHttpContextAccessor http) => _http = http;

    public int? CustomerID
    {
        get
        {
            var ctx = _http.HttpContext;
            if (ctx == null) return null;

            var id = ctx.Session.GetInt32("CustomerID");
            if (id.HasValue) return id.Value;

            // Claim to use the cookies
            var claim = ctx.User?.FindFirst("CustomerID") ?? ctx.User?.FindFirst(ClaimTypes.NameIdentifier);
            if (int.TryParse(claim?.Value, out var parsed)) return parsed;

            return null;
        }
    }
}
