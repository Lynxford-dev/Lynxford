using EntityFramework.Exceptions.Sqlite;
using Lynxford.Blazor;
using Lynxford.Blazor.Demo;
using Lynxford.Blazor.Demo.Components;
using Lynxford.Blazor.Demo.Shop;
using Lynxford.Blazor.Demo.Timings;
using Lynxford.Data;
using Lynxford.Operations;
using Lynxford.Timings;
using Lynxford.Timings.Blazor;
using Mediator;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMediator((MediatorOptions o) =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.PipelineBehaviors = [typeof(TelemetryBehavior<,>), typeof(AuthorizationBehavior<,>), typeof(ValidationBehavior<,>)];
});
builder.Services.AddOperationScopes();
builder.Services.AddScoped<IPermissionChecker, EverythingAllowed>();
builder.Services.AddOperationValidators(typeof(Program).Assembly);
builder.Services.AddLynxfordBlazor();
builder.Services.AddLynxLoaders("loaders/wheel.svg", "loaders/chain.svg");
builder.Services.AddSingleton<RepairShop>();

// The page of timings needs a database: a file next to the demo, made anew at every start.
builder.Services.AddScoped<ICurrentUserId<Guid>, Nobody>();
builder.Services.AddDbContextFactory<DemoDbContext>(o => o.UseSqlite("Data Source=demo.db").UseExceptionProcessor(), ServiceLifetime.Scoped);
builder.Services.AddOperationTimings<DemoDbContext, Guid>();
builder.Services.AddLynxfordTimingsBlazor();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
await using (var db = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<DemoDbContext>>().CreateDbContextAsync())
{
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();
    await InventedTimings.WriteAsync(db, TimeProvider.System.GetUtcNow().UtcDateTime);
}

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

await app.RunAsync();
