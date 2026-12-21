namespace Lynxford.Data.Tests;

public class SyncWithTests
{
    private sealed record Item(int Id, string Name);

    private sealed class Child(int id, string name)
    {
        public int Id { get; } = id;
        public string Name { get; set; } = name;
    }

    [Fact]
    public void Removes_the_missing_updates_the_matching_and_adds_the_new()
    {
        var kept = new Child(1, "old name");
        var children = new List<Child> { kept, new(2, "gone") };
        Item[] items = [new(1, "new name"), new(0, "added")];

        children.SyncWith(items, c => c.Id, i => i.Id, i => new Child(i.Id, i.Name), (c, i) => c.Name = i.Name);

        Assert.Equal(["new name", "added"], children.Select(c => c.Name));
        Assert.Same(kept, children[0]);
    }

    [Fact]
    public void Several_new_items_with_an_empty_key_each_become_a_child()
    {
        var children = new List<Child>();
        Item[] items = [new(0, "a"), new(0, "b")];

        children.SyncWith(items, c => c.Id, i => i.Id, i => new Child(i.Id, i.Name), (c, i) => c.Name = i.Name);

        Assert.Equal(2, children.Count);
    }

    [Fact]
    public void Syncing_again_before_a_save_replaces_the_unsaved_children_instead_of_doubling_them()
    {
        var children = new List<Child>();
        Item[] items = [new(0, "a"), new(0, "b")];

        children.SyncWith(items, c => c.Id, i => i.Id, i => new Child(i.Id, i.Name), (c, i) => c.Name = i.Name);
        children.SyncWith(items, c => c.Id, i => i.Id, i => new Child(i.Id, i.Name), (c, i) => c.Name = i.Name);

        Assert.Equal(["a", "b"], children.Select(c => c.Name));
    }
}
