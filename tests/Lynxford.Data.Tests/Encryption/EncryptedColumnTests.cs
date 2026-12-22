using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests.Encryption;

public class EncryptedColumnTests
{
    private sealed record Party(string Name);

    private sealed record Contract(string Number, Party Seller, Party Buyer);

    // The constructor parameter keeps ApplyConfigurationsFromAssembly from adding it to the test database.
    private sealed class ContractConfiguration(List<string?> labels) : IEntityTypeConfiguration<Contract>
    {
        public void Configure(EntityTypeBuilder<Contract> builder)
        {
            Add(builder.Property(c => c.Number).Encrypted());
            builder.OwnsOne(c => c.Seller, p => Add(p.Property(x => x.Name).Encrypted()));
            builder.OwnsOne(c => c.Buyer, p => Add(p.Property(x => x.Name).Encrypted("Contract.Client")));
        }

        private void Add(PropertyBuilder property) =>
            labels.Add((string?)property.Metadata.FindAnnotation(FieldEncryption.Annotation)?.Value);
    }

    [Fact]
    public void The_label_is_the_path_to_the_property_unless_given()
    {
        var labels = new List<string?>();

        new ModelBuilder().ApplyConfiguration(new ContractConfiguration(labels));

        Assert.Equal(["Contract.Number", "Contract.Seller.Name", "Contract.Client"], labels);
    }

    private static async Task<TestDatabase> WithPersonAsync()
    {
        var database = await TestDatabase.CreateAsync(userId: null);
        await using var db = database.CreateDbContext();
        db.People.Add(new Person
        {
            Name = "Jane Doe", Phone = "380501234567", PhoneHash = FieldEncryption.Keys.LookupHash("phone", "380501234567"),
            Pensioner = true, TelegramId = 123456789, BornOn = new DateOnly(1960, 5, 1),
        });
        await db.SaveAsync();
        return database;
    }

    [Fact]
    public async Task Every_supported_type_is_stored_encrypted_and_read_back()
    {
        await using var database = await WithPersonAsync();
        await using var db = database.CreateDbContext();

        var stored = await db.Database.SqlQueryRaw<string>("SELECT Name AS Value FROM People").SingleAsync();
        var person = await db.People.SingleAsync();

        Assert.StartsWith("e1:", stored, StringComparison.Ordinal);
        Assert.Equal(("Jane Doe", "380501234567", true, 123456789L, new DateOnly(1960, 5, 1)),
            (person.Name, person.Phone, person.Pensioner, person.TelegramId, person.BornOn));
    }

    [Fact]
    public async Task Null_stays_null_and_can_be_checked_in_a_query()
    {
        await using var database = await TestDatabase.CreateAsync(userId: null);
        await using (var db = database.CreateDbContext())
        {
            db.People.Add(new Person { Name = "John Doe" });
            await db.SaveAsync();
        }

        await using var read = database.CreateDbContext();
        var person = await read.People.SingleAsync(p => p.Phone == null);

        Assert.Null(person.Pensioner);
    }

    [Fact]
    public async Task A_projection_reads_decrypted_values()
    {
        await using var database = await WithPersonAsync();
        await using var db = database.CreateDbContext();

        var name = await db.People.Select(p => p.Name).SingleAsync();

        Assert.Equal("Jane Doe", name);
    }

    [Fact]
    public async Task Filtering_or_sorting_by_an_encrypted_column_throws_instead_of_matching_nothing()
    {
        await using var database = await WithPersonAsync();
        await using var db = database.CreateDbContext();

        await RefusedAsync("Person.Name", db.People.Where(p => p.Name == "Jane Doe"));
        await RefusedAsync("Person.Name", db.People.OrderBy(p => p.Name));
        await RefusedAsync("Person.Pensioner", db.People.Where(p => p.Pensioner == true));
        await RefusedAsync("Person.Phone", db.People.Where(p => p.Phone!.StartsWith("380")));
    }

    [Fact]
    public async Task An_encrypted_column_is_refused_wherever_it_is_compared_or_computed_with()
    {
        await using var database = await WithPersonAsync();
        await using var db = database.CreateDbContext();

        await RefusedAsync("Person.Pensioner", db.People.Where(p => p.Pensioner!.Value));
        await RefusedAsync("Person.Name", db.People.Where(p => p.Name.Length > 3));
        await RefusedAsync("Person.Name", db.People.Where(p => EF.Property<string>(p, "Name") == "Jane Doe"));
        await RefusedAsync("Person.Name", db.People.Select(p => p.Name.Length));
        await RefusedAsync("Person.Phone", db.People.Select(p => p.Phone ?? ""));
    }

    [Fact]
    public async Task An_encrypted_value_stays_refused_after_a_projection()
    {
        await using var database = await WithPersonAsync();
        await using var db = database.CreateDbContext();

        await RefusedAsync("Person.Name", db.People.Select(p => p.Name).Where(n => n == "Jane Doe"));
        await RefusedAsync("Person.Name", db.People.Select(p => p.Name).Distinct());
        await RefusedAsync("Person.Name", db.People.Select(p => new { p.Id, p.Name }).OrderBy(x => x.Name));
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.People.Select(p => p.Name).ContainsAsync("Jane Doe"));
    }

    [Fact]
    public async Task A_projection_may_read_encrypted_values_and_check_them_for_null()
    {
        await using var database = await WithPersonAsync();
        await using var db = database.CreateDbContext();

        var row = await db.People
            .Select(p => new { p.Name, HasPhone = p.Phone != null })
            .Where(x => x.HasPhone)
            .SingleAsync();

        Assert.Equal(("Jane Doe", true), (row.Name, row.HasPhone));
    }

    private static async Task RefusedAsync<T>(string label, IQueryable<T> query)
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => query.ToListAsync());
        Assert.StartsWith(label + " is encrypted", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_encrypted_value_is_found_by_its_lookup_hash()
    {
        await using var database = await WithPersonAsync();
        await using var db = database.CreateDbContext();
        var hash = FieldEncryption.Keys.LookupHash("phone", "380501234567");

        var found = await db.People.AnyAsync(p => p.PhoneHash == hash);

        Assert.True(found);
    }

    [Fact]
    public async Task A_bulk_update_stores_the_new_value_encrypted()
    {
        await using var database = await WithPersonAsync();
        await using (var db = database.CreateDbContext())
            await db.People.ExecuteUpdateAsync(s => s.SetProperty(p => p.Name, "Jane Smith"));

        await using var read = database.CreateDbContext();

        Assert.Equal("Jane Smith", (await read.People.SingleAsync()).Name);
    }
}
