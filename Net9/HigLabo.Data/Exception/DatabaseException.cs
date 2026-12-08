using System;
using System.Collections.Generic;
using System.Text;
using System.Data.Common;

namespace HigLabo.Data;

[Serializable]
public class DatabaseException : Exception
{
    private Dictionary<String, object> _Data = new Dictionary<string, object>();

    public MethodName MethodName { get; set; }
    public string ConnectionString { get; set; } = "";
    public DbCommand? Command { get; set; }
    public DbDataAdapter? DataAdapter { get; set; }

    public override System.Collections.IDictionary Data
    {
        get { return _Data; }
    }

    public DatabaseException(Exception ex)
        : this(ex, MethodName.Unknown, "")
    {
    }
    public DatabaseException(Exception ex, MethodName methodName, String connectionString)
        : base(ex.Message, ex)
    {
        this.MethodName = methodName;
        this.ConnectionString = connectionString;
    }
    public override string ToString()
    {
        StringBuilder sb = new StringBuilder();

        if (Command != null)
        {
            sb.Append("DbCommand.CommandType=").AppendLine(Command.CommandType.ToString());
            sb.Append("DbCommand.CommandText=").AppendLine(Command.CommandText);
            foreach (DbParameter parameter in Command.Parameters)
            {
                sb.AppendLine(parameter.ParameterName);
            }
        }
        sb.AppendLine(base.ToString());
        return sb.ToString();
    }
}
