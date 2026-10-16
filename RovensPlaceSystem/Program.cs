using RovensPlaceSystem.Components;
using RovensPlaceSystem.Data;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Services;

var builder = WebApplication.CreateBuilder(args);

var databaseConnection = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<RovensPlaceDbContext>(options => options.UseSqlite(databaseConnection));
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<AssistantKnowledgeService>();
builder.Services.AddHttpClient<GuestInquiryService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<RovensPlaceDbContext>();
    await database.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
