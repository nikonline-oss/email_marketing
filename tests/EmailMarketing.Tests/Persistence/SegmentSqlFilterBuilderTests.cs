using EmailMarketing.EntityFrameworkCore;

namespace EmailMarketing.Tests;

public sealed class SegmentSqlFilterBuilderTests
{
    [Fact]
    public void Build_maps_string_field_rule_to_a_parameterized_predicate()
    {
        var filter = SegmentSqlFilterBuilder.Build(
        [
            new SegmentRule
            {
                Field = "name",
                Operator = SegmentRuleOperator.Equals,
                Value = "Alice"
            }
        ]);

        Assert.Contains("lower(COALESCE(c.\"Name\", ''))", filter.WhereSql);
        Assert.Single(filter.Parameters);
        Assert.Equal("Alice", filter.Parameters[0].Value);
    }

    [Fact]
    public void Build_parameterizes_attribute_key_and_value()
    {
        var filter = SegmentSqlFilterBuilder.Build(
        [
            new SegmentRule
            {
                Field = "attr:city",
                Operator = SegmentRuleOperator.Equals,
                Value = "Москва"
            }
        ]);

        Assert.Contains("jsonb_each_text", filter.WhereSql);
        Assert.DoesNotContain("city", filter.WhereSql);
        Assert.DoesNotContain("Москва", filter.WhereSql);
        Assert.Collection(
            filter.Parameters,
            key => Assert.Equal("city", key.Value),
            value => Assert.Equal("Москва", value.Value));
    }

    [Fact]
    public void Build_handles_empty_contains_and_nullable_fields()
    {
        var emptyContains = SegmentSqlFilterBuilder.Build(
        [
            new SegmentRule
            {
                Field = "name",
                Operator = SegmentRuleOperator.Contains,
                Value = ""
            }
        ]);
        Assert.Equal("TRUE", emptyContains.WhereSql);
        Assert.Empty(emptyContains.Parameters);

        var nullableField = SegmentSqlFilterBuilder.Build(
        [
            new SegmentRule
            {
                Field = "name",
                Operator = SegmentRuleOperator.NotExists
            }
        ]);
        Assert.Equal("c.\"Name\" IS NULL", nullableField.WhereSql);

        var nonNullableField = SegmentSqlFilterBuilder.Build(
        [
            new SegmentRule
            {
                Field = "email",
                Operator = SegmentRuleOperator.Exists
            }
        ]);
        Assert.Equal("TRUE", nonNullableField.WhereSql);
    }

    [Fact]
    public void Build_returns_false_for_an_unknown_field()
    {
        var filter = SegmentSqlFilterBuilder.Build(
        [
            new SegmentRule
            {
                Field = "missing-field",
                Operator = SegmentRuleOperator.Equals,
                Value = "x"
            }
        ]);

        Assert.Equal("FALSE", filter.WhereSql);
        Assert.Empty(filter.Parameters);
    }
}
