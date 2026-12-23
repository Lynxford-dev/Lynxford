using EntityFramework.Exceptions.Sqlite;
using Hangfire;
using Lynxford.Blazor;
using Lynxford.Data;
using Lynxford.Email;
using Lynxford.Email.Blazor;
using Lynxford.Email.Demo;
using Lynxford.Email.Demo.Components;
using Lynxford.Email.Demo.Data;
using Lynxford.Email.Demo.Mail;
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
builder.Services.AddLynxfordBlazor();

// A file next to the demo, made anew at every start.
builder.Services.AddDbContextFactory<WorkshopDbContext>((sp, o) =>
    o.UseSqlite("Data Source=demo.db").UseExceptionProcessor().UseDomainEvents(sp), ServiceLifetime.Scoped);
builder.Services.AddHangfire(o => o.UseInMemoryStorage());
builder.Services.AddHangfireServer(o => o.SchedulePollingInterval = TimeSpan.FromSeconds(1));

builder.Services.AddLynxfordEmail<WorkshopDbContext>(o =>
{
    o.From = new("hello@velo.example", "Velo Workshop");
    o.RedirectAllTo = builder.Configuration["Mail:RedirectAllTo"];
    // Without a mail server nothing leaves this process. With one, the demo asks for the address above.
    o.AllowRealAddresses = string.IsNullOrEmpty(builder.Configuration["Mail:Host"]);
    o.Theme = new() { Accent = "#c8421b", Text = "#221c17", Muted = "#73685d", Paper = "#f4efe6", Line = "#e2d9ca", Radius = 6, Font = "Georgia,'Times New Roman',serif" };
    // Seconds, so that the retries can be watched. An app leaves the defaults: minutes and hours.
    o.RetryDelays = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30)];
}, typeof(Program).Assembly);
builder.Services.AddLynxfordEmailBlazor();

// With a mail server in the settings the letters really go there; without one they stay in this process.
builder.Services.AddSingleton<MailServiceSwitch>();
if (builder.Configuration["Mail:Host"] is { Length: > 0 })
    builder.Services.AddTransient<IEmailTransport, SmtpTransport>();
else
    builder.Services.AddTransient<IEmailTransport, NowhereTransport>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
await using (var db = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<WorkshopDbContext>>().CreateDbContextAsync())
{
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();
}

app.UseAntiforgery();
app.MapStaticAssets();
app.MapHangfireDashboard("/hangfire");
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

await app.RunAsync();
