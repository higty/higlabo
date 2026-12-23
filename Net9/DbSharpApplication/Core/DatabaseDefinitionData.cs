using HigLabo.DbSharp.MetaData;
using System.Collections.Generic;

namespace DbSharpApplication;

public class DatabaseDefinitionData
{
    public List<Table> Tables { get; init; } = new();
    public List<DatabaseObject> Views { get; init; } = new();
    public List<UserDefinedTableType> UserDefinedTableTypes { get; init; } = new();
    public List<DatabaseObject> StoredFunctions { get; init; } = new();
    public List<DatabaseObject> StoredProcedures { get; init; } = new();
}
