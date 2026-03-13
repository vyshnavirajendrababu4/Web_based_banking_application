using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

//Authentication cookies
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o => o.LoginPath = "/Account/Login");
//Add controlllers with views
builder.Services.AddControllersWithViews();

// Register API authentication handler
builder.Services.AddTransient<ApiAuthenticationHandler>();
//Register API client
builder.Services.AddHttpClient<AdminApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["AdminApi:BaseUrl"]!);
})
.AddHttpMessageHandler<ApiAuthenticationHandler>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();