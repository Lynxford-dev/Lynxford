using Lynxford.Blazor;
using Lynxford.Blazor.Demo;
using Lynxford.Blazor.Demo.Components;
using Lynxford.Blazor.Demo.Shop;
using Lynxford.Operations;
using Mediator;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMediator((MediatorOptions o) =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.PipelineBehaviors = [typeof(AuthorizationBehavior<,>), typeof(ValidationBehavior<,>)];
});
builder.Services.AddOperationScopes();
builder.Services.AddScoped<IPermissionChecker, EverythingAllowed>();
builder.Services.AddOperationValidators(typeof(Program).Assembly);
builder.Services.AddLynxfordBlazor();
builder.Services.AddLynxLoaders("loaders/wheel.svg", "loaders/chain.svg");
builder.Services.AddSingleton<RepairShop>();

var app = builder.Build();

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

await app.RunAsync();
