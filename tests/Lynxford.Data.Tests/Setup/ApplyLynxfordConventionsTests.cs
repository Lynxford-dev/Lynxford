using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data.Tests;

public class ApplyLynxfordConventionsTests
{
    private class Document
    {
        public int Id { get; set; }
    }

    private sealed class Invoice : Document, ISoftDelete
    {
        public DateTime? DeletedAt { get; set; }
    }

    [Fact]
    public void Soft_delete_below_the_root_of_an_inheritance_tree_fails_the_model()
    {
        var modelBuilder = new ModelBuilder();
        var document = modelBuilder.Model.AddEntityType(typeof(Document));
        document.SetPrimaryKey(document.AddProperty(nameof(Document.Id)));
        modelBuilder.Model.AddEntityType(typeof(Invoice)).BaseType = document;

        var error = Assert.Throws<InvalidOperationException>(() => modelBuilder.ApplyLynxfordConventions());

        Assert.Contains(nameof(Invoice), error.Message, StringComparison.Ordinal);
    }
}
