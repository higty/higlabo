using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text;

namespace HigLabo.Data;

public class DbCommandTextBuilder
{
    private readonly HashSet<string> _ExcludedParameterNames;

    public DbCommandTextBuilder(IReadOnlyCollection<string> excludedParameterNames)
    {
        ArgumentNullException.ThrowIfNull(excludedParameterNames);
        _ExcludedParameterNames = new HashSet<string>(excludedParameterNames.Select(x => x.TrimStart('@')), StringComparer.OrdinalIgnoreCase);
    }

    public string CreateText(DbCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var text = new StringBuilder();
        text.Append("DbCommand.CommandType=").AppendLine(command.CommandType.ToString());
        text.Append("DbCommand.CommandText=").AppendLine(command.CommandText);
        foreach (DbParameter parameter in command.Parameters)
        {
            var value = _ExcludedParameterNames.Contains(parameter.ParameterName.TrimStart('@'))
                ? "[MASKED]" : CreateParameterValueText(parameter.Value);
            text.Append(parameter.ParameterName).Append(" (").Append(parameter.DbType)
                .Append(", ").Append(parameter.Direction).Append(")=").AppendLine(value);
        }
        return text.ToString();
    }

    private static string CreateParameterValueText(object? value)
    {
        if (value is null) { return "null"; }
        if (value is DBNull) { return "DBNull"; }
        if (value is byte[] bytes) { return "0x" + Convert.ToHexString(bytes); }
        if (value is DateTime dateTime) { return dateTime.ToString("O", CultureInfo.InvariantCulture); }
        if (value is DateTimeOffset dateTimeOffset) { return dateTimeOffset.ToString("O", CultureInfo.InvariantCulture); }
        if (value is DateOnly date) { return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        if (value is DataTable table)
        {
            return string.Join(Environment.NewLine, table.Rows.Cast<DataRow>().Select(row =>
                string.Join(", ", table.Columns.Cast<DataColumn>().Select(column => column.ColumnName + "=" + CreateParameterValueText(row[column])))));
        }
        if (value is IEnumerable<IDataRecord> records)
        {
            return string.Join(Environment.NewLine, records.Select(record => string.Join(", ",
                Enumerable.Range(0, record.FieldCount).Select(i => record.GetName(i) + "=" + CreateParameterValueText(record.GetValue(i))))));
        }
        if (value is IFormattable formattable) { return formattable.ToString(null, CultureInfo.InvariantCulture) ?? ""; }
        return (value.ToString() ?? "").Replace("\r", "\\r").Replace("\n", "\\n");
    }
}
