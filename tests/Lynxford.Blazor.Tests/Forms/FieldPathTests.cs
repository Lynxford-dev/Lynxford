namespace Lynxford.Blazor.Tests;

public sealed class FieldPathTests
{
    [Theory]
    [InlineData("form.Title", "Input.Title", 1)]
    [InlineData("form.Owner.Name", "Owner.Name", 2)]
    [InlineData("form.Company.Name", "Owner.Name", 1)]
    [InlineData("amount", "Amount", 1)]
    [InlineData("form.Title", "Input.Subtitle", 0)]
    [InlineData("form.Title", "", 0)]
    public void The_more_names_two_paths_share_from_the_end_the_surer_the_match(string field, string error, int expected) =>
        Assert.Equal(expected, FieldPath.Match(field, error));

    [Theory]
    [InlineData("Contacts[1].Email", "Contacts[1].Email", true)]
    [InlineData("Contacts[1].Email", "Contacts[2].Email", false)]
    [InlineData("AssigneeIds", "Input.AssigneeIds", true)]
    [InlineData("Input.AssigneeIds", "AssigneeIds", false)]
    public void A_field_that_names_its_property_gets_only_that_one(string named, string error, bool expected) =>
        Assert.Equal(expected, FieldPath.IsNamed(named, error));
}
