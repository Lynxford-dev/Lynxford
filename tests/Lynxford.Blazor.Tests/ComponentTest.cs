using Bunit;
using Lynxford.Operations;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

/// <summary>An app with every operation of these tests, as Program.cs would register it.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1515", Justification = "The tests are public, and so is their base.")]
public abstract class ComponentTest : BunitContext
{
    private protected ComponentTest()
    {
        Services.AddMediator((MediatorOptions o) =>
        {
            o.ServiceLifetime = ServiceLifetime.Scoped;
            o.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });
        Services.AddOperationScopes();
        Services.AddOperationValidators(typeof(ComponentTest).Assembly);
        Services.AddLynxfordBlazor();
        Services.AddSingleton(Notes);
        Services.AddSingleton(People);
        Services.AddSingleton(Prices);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private protected NoteServer Notes { get; } = new();

    private protected PeopleServer People { get; } = new();

    private protected PriceServer Prices { get; } = new();

    private protected static ChangeEventArgs Typed(object value) => new() { Value = value };

    private protected T Get<T>() where T : notnull => Services.GetRequiredService<T>();
}
