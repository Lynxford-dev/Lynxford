using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Operations.Tests;

public class SettingsTests
{
    [Fact]
    public async Task Settings_are_found_filled_and_given_by_their_interface()
    {
        using var host = await StartAsync(new() { ["Tax:Address"] = "https://tax.example", ["Tax:BatchSize"] = "3" });

        var settings = host.Services.GetRequiredService<ITaxSettings>();

        Assert.Equal(("https://tax.example", 3, 5), (settings.Address, settings.BatchSize, settings.Pages));
    }

    [Fact]
    public async Task Every_missing_or_wrong_setting_stops_the_start_and_no_value_is_told()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync(
            new() { ["Tax:Address"] = " ", ["Tax:BatchSize"] = "secret", ["Shop:Discount"] = "150" }, typeof(TaxSettings), typeof(ShopSettings)));

        Assert.Contains("Tax:Address is missing", error.Message, StringComparison.Ordinal);
        Assert.Contains("Tax:BatchSize is not a valid Int32", error.Message, StringComparison.Ordinal);
        Assert.Contains("Discount", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_required_number_must_be_given_too()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync([], typeof(ShopSettings)));

        Assert.Contains("Shop:Discount is missing", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_test_puts_its_own_settings_in_place_of_the_real_ones()
    {
        using var host = await StartAsync([], [typeof(TaxSettings)], s => s.AddSingleton<ITaxSettings>(new CrookedTax()));

        Assert.Equal(-1, host.Services.GetRequiredService<ITaxSettings>().BatchSize);
    }

    [Fact]
    public async Task Configuration_added_after_the_registration_counts()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.InstallServices(builder.Configuration, typeof(SettingsTests).Assembly);
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Tax:Address"] = "https://later.example", ["Shop:Discount"] = "5" });
        using var host = builder.Build();
        await host.StartAsync();

        Assert.Equal("https://later.example", host.Services.GetRequiredService<ITaxSettings>().Address);
    }

    [Fact]
    public async Task Settings_without_an_interface_are_refused()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync([], typeof(Bare<int>)));

        Assert.Contains("interface", error.Message, StringComparison.Ordinal);
    }

    private static Task<IHost> StartAsync(Dictionary<string, string?> configuration, params Type[] types) =>
        StartAsync(configuration, types.Length > 0 ? types : [typeof(TaxSettings)], _ => { });

    private static async Task<IHost> StartAsync(Dictionary<string, string?> configuration, Type[] types, Action<IServiceCollection> then)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Configuration.AddInMemoryCollection(configuration);
        SettingsLoader.Add(builder.Services, builder.Configuration, types);
        then(builder.Services);
        var host = builder.Build();
        await host.StartAsync();
        return host;
    }

    internal interface ITaxSettings
    {
        string Address { get; }
        int BatchSize { get; }
        int Pages { get; }
    }

    internal sealed class TaxSettings : ISettings, ITaxSettings
    {
        public static string Section => "Tax";
        public required string Address { get; init; }
        public int BatchSize { get; init; } = 15;
        public int Pages { get; init; } = 5;
    }

    internal sealed class CrookedTax : ITaxSettings
    {
        public string Address => "";
        public int BatchSize => -1;
        public int Pages => 0;
    }

    internal interface IShopSettings
    {
        int Discount { get; }
    }

    internal sealed class ShopSettings : ISettings, IShopSettings
    {
        public static string Section => "Shop";
        [Range(0, 100)] public required int Discount { get; init; }
    }

    // Generic only so that the tests which scan this assembly do not meet it.
    internal sealed class Bare<T> : ISettings
    {
        public static string Section => typeof(T).Name;
    }
}
