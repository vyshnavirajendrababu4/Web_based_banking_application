using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add DB context
builder.Services.AddDbContext<McbaBankingContext>(options =>
{
    //Migrations will be added into McbaBankingWebApplication
    options.UseSqlServer(builder.Configuration.GetConnectionString(nameof(McbaBankingContext)),
        b => b.MigrationsAssembly(nameof(McbaBankingWebApplication)));
});


builder.Services.AddDistributedMemoryCache();
builder.Services.AddHttpContextAccessor();

// Add session service
builder.Services.AddSession(options =>
{
    options.Cookie.IsEssential = true;
    options.Cookie.HttpOnly = true;
    options.IdleTimeout = TimeSpan.FromHours(4);
});


// Call the SeedApiClient
builder.Services.AddHttpClient<SeedApiClient>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
//Call the Dataseeder
builder.Services.AddScoped<DataSeeder>();
//Call the WithdrawService
builder.Services.AddScoped<WithdrawService>();
//Call the TransferService
builder.Services.AddScoped<TransferService>();
//Call the Bill pay background service
builder.Services.AddHostedService<BillPayBackgroundService>();

// Add controllers with views
builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<McbaBankingContext>();
    db.Database.Migrate();

    var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
    try { await seeder.InitializeAsync(scope.ServiceProvider); }
    catch (Exception ex) { app.Logger.LogError(ex, "Seeding failed; continuing."); }
}


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.UseSession();

app.MapStaticAssets();

app.MapDefaultControllerRoute().WithStaticAssets();

app.Run();
