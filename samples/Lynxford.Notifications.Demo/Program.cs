using EntityFramework.Exceptions.Sqlite;
using Lynxford.Blazor;
using Lynxford.Data;
using Lynxford.Notifications;
using Lynxford.Notifications.Blazor;
using Lynxford.Notifications.Demo;
using Lynxford.Notifications.Demo.Components;
using Lynxford.Operations;
using Mediator;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMediator((MediatorOptions o) =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.PipelineBehaviors = [typeof(AuthorizationBehavior<,>), typeof(ValidationBehavior<,>)];
});
builder.Services.AddOperationScopes();
builder.Services.AddScoped<IPermissionChecker, EverythingAllowed>();
builder.Services.AddScoped<WhoAmI>();
builder.Services.AddScoped<ICurrentUserId<Guid>, CurrentUser>();
builder.Services.AddLynxfordBlazor();

// A file next to the demo, made anew at every start.
builder.Services.AddDbContextFactory<OfficeDbContext>((sp, o) =>
    o.UseSqlite("Data Source=demo.db").UseExceptionProcessor().UseDomainEvents(sp), ServiceLifetime.Scoped);

builder.Services.AddLynxfordNotifications<OfficeDbContext>(typeof(Program).Assembly);
builder.Services.AddLynxfordNotificationsBlazor();
builder.Services.AddSingleton<Letterbox>();
builder.Services.AddScoped<INoticeMailer, LetterboxMailer>();
builder.Services.AddSingleton<Chats>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
await using (var db = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<OfficeDbContext>>().CreateDbContextAsync())
{
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();
}

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

await app.RunAsync();
