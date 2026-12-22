using Npgsql;

namespace EmailMarketing.EntityFrameworkCore;

internal sealed record SegmentSqlFilter(
    string WhereSql,
    IReadOnlyList<NpgsqlParameter> Parameters);

/// <summary>
/// Преобразует правила динамических сегментов в параметризованный предикат PostgreSQL.
/// In-memory <see cref="SegmentMatcher"/> остаётся эталонной семантикой
/// для не-PostgreSQL тестовых провайдеров и проверки правил.
/// </summary>
internal static class SegmentSqlFilterBuilder
{
    private static readonly string ConsentCases = string.Join(
        " ",
        Enum.GetValues<ConsentStatus>().Select(value => $"WHEN {(int)value} THEN '{value}'"));

    public static SegmentSqlFilter Build(IReadOnlyList<SegmentRule>? rules)
    {
        if (rules is null || rules.Count == 0)
        {
            return new SegmentSqlFilter("TRUE", []);
        }

        var conditions = new List<string>(rules.Count);
        var parameters = new List<NpgsqlParameter>();

        foreach (var rule in rules)
        {
            if (rule is null)
            {
                conditions.Add("FALSE");
                continue;
            }

            conditions.Add(BuildCondition(rule, parameters));
        }

        return new SegmentSqlFilter(string.Join(" AND ", conditions), parameters);
    }

    private static string BuildCondition(SegmentRule rule, List<NpgsqlParameter> parameters)
    {
        if (!SegmentField.TryParse(rule.Field, out var field))
        {
            return "FALSE";
        }

        var expression = BuildExpression(field, parameters);

        return rule.Operator switch
        {
            SegmentRuleOperator.Exists => field.IsNullable
                ? $"{expression} IS NOT NULL"
                : "TRUE",
            SegmentRuleOperator.NotExists => field.IsNullable
                ? $"{expression} IS NULL"
                : "FALSE",
            _ => BuildValueCondition(rule, expression, parameters)
        };
    }

    private static string BuildValueCondition(
        SegmentRule rule,
        string expression,
        List<NpgsqlParameter> parameters)
    {
        var value = rule.Value ?? string.Empty;

        if ((rule.Operator is SegmentRuleOperator.Contains
                or SegmentRuleOperator.StartsWith
                or SegmentRuleOperator.EndsWith)
            && value.Length == 0)
        {
            return "TRUE";
        }

        var parameter = AddParameter(parameters, value);
        var lowered = $"lower(COALESCE({expression}, ''))";
        var loweredParameter = $"lower({parameter.ParameterName})";

        return rule.Operator switch
        {
            SegmentRuleOperator.Equals => $"{lowered} = {loweredParameter}",
            SegmentRuleOperator.NotEquals => $"{lowered} <> {loweredParameter}",
            SegmentRuleOperator.Contains => $"strpos({lowered}, {loweredParameter}) > 0",
            SegmentRuleOperator.StartsWith =>
                $"left({lowered}, length({parameter.ParameterName})) = {loweredParameter}",
            SegmentRuleOperator.EndsWith =>
                $"right({lowered}, length({parameter.ParameterName})) = {loweredParameter}",
            _ => "FALSE"
        };
    }

    private static string BuildExpression(
        SegmentField field,
        List<NpgsqlParameter> parameters)
    {
        return field.Kind switch
        {
            SegmentFieldKind.Name => "c.\"Name\"",
            SegmentFieldKind.Email => "c.\"Email\"",
            SegmentFieldKind.Id => "c.\"Id\"::text",
            SegmentFieldKind.ConsentStatus =>
                $"(CASE c.\"ConsentStatus\" {ConsentCases} ELSE c.\"ConsentStatus\"::text END)",
            SegmentFieldKind.Unsubscribed => "c.\"IsUnsubscribed\"::text",
            SegmentFieldKind.Blacklisted => "c.\"IsBlacklisted\"::text",
            SegmentFieldKind.Attribute => BuildAttributeExpression(field.AttributeKey!, parameters),
            _ => "NULL"
        };
    }

    private static string BuildAttributeExpression(
        string attributeKey,
        List<NpgsqlParameter> parameters)
    {
        var key = AddParameter(parameters, attributeKey);

        return $"""
            (SELECT a.value
             FROM jsonb_each_text(NULLIF(c."AttributesJson", '')::jsonb) AS a(key, value)
             WHERE lower(a.key) = lower({key.ParameterName})
             LIMIT 1)
            """;
    }

    private static NpgsqlParameter AddParameter(
        List<NpgsqlParameter> parameters,
        string value)
    {
        var parameter = new NpgsqlParameter($"@segment_{parameters.Count}", value);
        parameters.Add(parameter);
        return parameter;
    }
}
