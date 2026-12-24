using System.Reflection;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Lynxford.Conventions.Tests.Samples.Shop;

namespace Lynxford.Conventions.Tests;

// The samples break every convention once and keep it once, so each test checks that only the breaker is named.
public class LynxfordConventionsTests
{
    private static readonly Assembly Samples = typeof(LynxfordConventionsTests).Assembly;

    [Fact]
    public void An_operation_with_something_to_check_needs_a_validator()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryRequestHasAValidator(Samples));

        Assert.Contains("PlaceOrder", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("RenameOrder", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("CancelOrder", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("ListOrders", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_operation_on_the_known_gaps_list_passes()
    {
        LynxfordConventions.EveryRequestHasAValidator(Samples, "PlaceOrder");
    }

    [Fact]
    public void A_service_method_returning_entities_or_a_query_is_named_whatever_the_service_is_called()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.ServicesNeverReturnEntities(Samples, typeof(ShopContext)));

        Assert.Contains("OrderManager.ListAsync", error.Message, StringComparison.Ordinal);
        Assert.Contains("OrderManager.Query", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("GetAsync", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_operation_that_answers_with_an_entity_is_named()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.OperationsNeverReturnEntities(Samples, typeof(ShopContext)));

        Assert.Contains("ListOrders", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("GetOrder", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_component_that_injects_a_db_context_is_named()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.ComponentsDoNotInjectDbContext(Samples));

        Assert.Contains("OrderPage", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("OrdersPage", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_type_taking_a_forbidden_dependency_is_named()
    {
        const string Billing = "Lynxford.Conventions.Tests.Samples.Billing";

        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.DoesNotDependOn(Samples, Billing, "System.Net.Http"));

        Assert.Contains("InvoiceSender takes HttpClient", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("InvoiceNumbering", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("ArchiveUploader", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_DbSet_of_a_type_that_is_not_an_entity_is_named()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryDbSetIsAnEntity(typeof(ShopContext)));

        Assert.Contains("Order", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Customer", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_message_that_is_not_an_operation_is_named()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryMessageIsAnOperation(Samples));

        Assert.Contains("BareCommand", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("PlaceOrder", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_public_handler_is_named()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.HandlersAreInternal(Samples));

        Assert.Contains("BareCommandHandler", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("  Handler", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_domain_event_without_a_handler_is_named()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryDomainEventHasAHandler(Samples));

        Assert.Contains("OrderLost", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("OrderPlaced", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_suppression_without_a_reason_is_named()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.SuppressionsSayWhy(Folder("Samples/Suppressions")));

        Assert.Contains("NoReason.cs:6", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("WithReason", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Generated", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_check_that_finds_nothing_to_check_fails()
    {
        var empty = typeof(string).Assembly;

        Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryRequestHasAValidator(empty));
        Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryMessageIsAnOperation(empty));
        Assert.ThrowsAny<Exception>(() => LynxfordConventions.HandlersAreInternal(empty));
        Assert.ThrowsAny<Exception>(() => LynxfordConventions.ComponentsDoNotInjectDbContext(empty));
        Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryDbSetIsAnEntity(typeof(string)));
        Assert.ThrowsAny<Exception>(() => LynxfordConventions.DoesNotDependOn(Samples, "Misspelt.Namespace", "System.Net.Http"));
    }

    [Fact]
    public void An_exception_that_is_not_needed_any_more_is_named()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryRequestHasAValidator(Samples, "PlaceOrder", "RenameOrder"));

        Assert.Contains("not needed any more", error.Message, StringComparison.Ordinal);
        Assert.Contains("RenameOrder", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_stream_is_named_because_nobody_asks_for_its_permission() =>
        Assert.Contains("AllOrders", Assert.ThrowsAny<Exception>(() => LynxfordConventions.EveryMessageIsAnOperation(Samples)).Message, StringComparison.Ordinal);

    [Fact]
    public void Lynxford_itself_says_why_it_suppresses()
    {
        LynxfordConventions.SuppressionsSayWhy(Folder("../../src"));
    }

    [Fact]
    public void A_file_with_every_text_passes_and_may_hold_the_apps_own() => LynxfordConventions.TextsAreTranslated(Texts("AllTexts"));

    [Fact]
    public void A_text_that_is_not_translated_is_named_unless_it_stays_english()
    {
        var error = Assert.ThrowsAny<Exception>(() => LynxfordConventions.TextsAreTranslated(Texts("MissingText")));

        Assert.Contains("Lynxford.Concurrency", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Lynxford.Duplicate", error.Message, StringComparison.Ordinal);
        LynxfordConventions.TextsAreTranslated(Texts("MissingText"), "Lynxford.Concurrency");
    }

    [Fact]
    public void A_misspelt_key_of_a_text_is_named() =>
        Assert.Contains("Lynxford.Concurency", Assert.ThrowsAny<Exception>(() => LynxfordConventions.TextsAreTranslated(Texts("UnknownText"))).Message,
            StringComparison.Ordinal);

    [Fact]
    public void A_text_with_another_gap_than_the_english_one_is_named() =>
        Assert.Contains("Lynxford.PermissionDenied", Assert.ThrowsAny<Exception>(() => LynxfordConventions.TextsAreTranslated(Texts("ExtraGapText"))).Message,
            StringComparison.Ordinal);

    [Fact]
    public void Every_key_written_in_a_package_is_in_its_file_of_texts()
    {
        var missing = Directory.EnumerateFiles(Folder("../../src"), "Texts.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetDirectoryName(file)!)
            .SelectMany(package => Directory.EnumerateFiles(package, "*.cs", SearchOption.AllDirectories)
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), "Texts\\.Say\\(\"(.+?)\"\\)"))
                .Select(m => m.Groups[1].Value)
                .Where(key => !File.ReadAllText(Path.Combine(package, "Texts.resx")).Contains($"\"{key}\"", StringComparison.Ordinal)));

        Assert.Empty(missing);
    }

    private static ResourceManager Texts(string name) => new($"Lynxford.Conventions.Tests.Samples.{name}", Samples);

    // The test project's source folder, found from this file's path at compile time.
    private static string Folder(string relative, [CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, relative));
}
