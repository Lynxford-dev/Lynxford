using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>The browser events the components add to Blazor's own. Razor finds this class by its name.</summary>
[EventHandler("onlynxdate", typeof(LynxDateEventArgs))]
public static class EventHandlers;
