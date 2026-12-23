using HigLabo.Core;
using HigLabo.Data;
using HigLabo.DbSharp.MetaData;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DbSharpApplication;

public class SqlServerDatabaseDefinitionReader
{
    public String ConnectionString { get; }

    public SqlServerDatabaseDefinitionReader(String connectionString)
    {
        this.ConnectionString = connectionString;
    }

    public async Task<DatabaseDefinitionData> ReadAsync()
    {
        var definition = new DatabaseDefinitionData();
        var tables = new Dictionary<Int32, Table>();
        var columns = new Dictionary<(Int32 TableId, Int32 ColumnId), Column>();
        var indexes = new Dictionary<(Int32 TableId, Int32 IndexId), HigLabo.DbSharp.MetaData.Index>();
        var tableTypes = new Dictionary<Int32, UserDefinedTableType>();

        using var db = new SqlServerDatabase(this.ConnectionString);
        using var reader = await db.ExecuteReaderAsync(Query)
            ?? throw new InvalidOperationException("Failed to load database definitions.");

        while (await reader.ReadAsync())
        {
            var t = new Table(reader.GetString(1));
            t.CreateTime = reader.GetDateTime(2);
            t.LastAlteredTime = reader.GetDateTime(3);
            tables.Add(reader.GetInt32(0), t);
            definition.Tables.Add(t);
        }

        // Columns
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            var tableId = reader.GetInt32(0);
            if (tables.TryGetValue(tableId, out var t) == false) { continue; }

            var dbType = reader.GetString(3).ToEnum<SqlServer2022DbType>()
                ?? throw new InvalidCastException(reader.GetString(3));
            var c = new Column();
            c.Name = reader.GetString(2);
            c.Ordinal = t.Columns.Count;
            c.DbType = new DbType(dbType);
            if (reader.IsDBNull(4) == false) { c.Length = reader.GetInt32(4); }
            if (reader.IsDBNull(5) == false) { c.Precision = reader.GetInt32(5); }
            if (reader.IsDBNull(6) == false) { c.Scale = reader.GetInt32(6); }
            c.AllowNull = reader.GetBoolean(7);
            c.IsIdentity = reader.GetBoolean(8);
            c.IsRowGuidCol = reader.GetBoolean(9);
            c.UdtTypeName = reader.GetString(10);
            t.Columns.Add(c);
            columns.Add((tableId, reader.GetInt32(1)), c);
        }

        // Primary keys
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            if (columns.TryGetValue((reader.GetInt32(0), reader.GetInt32(1)), out var c) == false) { continue; }
            c.IsPrimaryKey = true;
            c.Clustered = reader.GetString(2);
        }

        // Indexes: share the Column instances used by Table.Columns.
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            var tableId = reader.GetInt32(0);
            if (tables.TryGetValue(tableId, out var t) == false) { continue; }
            var key = (tableId, reader.GetInt32(1));
            if (indexes.TryGetValue(key, out var ix) == false)
            {
                ix = new HigLabo.DbSharp.MetaData.Index();
                ix.Name = reader.GetString(3);
                ix.TableName = t.Name;
                ix.IndexType = reader.GetString(4);
                ix.IsUnique = reader.GetBoolean(5);
                ix.ObjectType = "Table";
                ix.IsPrimaryKey = reader.GetBoolean(6);
                ix.IsUniqueConstraint = reader.GetBoolean(7);
                indexes.Add(key, ix);
                t.IndexList.Add(ix);
            }
            ix.Columns.Add(columns[(tableId, reader.GetInt32(2))]);
        }

        // Foreign keys
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            if (columns.TryGetValue((reader.GetInt32(0), reader.GetInt32(1)), out var c) == false) { continue; }
            c.ForeignKey = new ForeignKeyColumn()
            {
                ForeignKeyName = reader.GetString(2),
                TableName = reader.GetString(3),
                ColumnName = c.Name,
                ParentTableName = reader.GetString(4),
                ParentColumnName = reader.GetString(5),
                OnUpdate = reader.GetString(6),
                OnDelete = reader.GetString(7),
            };
        }

        // CHECK constraints
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            if (tables.TryGetValue(reader.GetInt32(0), out var t) == false) { continue; }
            t.CheckConstraintList.Add(new CheckConstraint()
            {
                Name = reader.GetString(1),
                TableName = t.Name,
                Definition = reader.GetString(2),
            });
        }

        // DEFAULT constraints
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            var tableId = reader.GetInt32(0);
            if (columns.TryGetValue((tableId, reader.GetInt32(1)), out var c) == false) { continue; }
            c.DefaultCostraint = new DefaultCostraint()
            {
                Name = reader.GetString(2),
                TableName = tables[tableId].Name,
                ColumnName = c.Name,
                Definition = reader.GetString(3),
            };
        }
        // Views, stored procedures and functions: their SQL bodies contain their definitions.
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            var objectType = reader.GetString(0).TrimEnd() switch
            {
                "V" => DatabaseObjectType.View,
                "P" => DatabaseObjectType.StoredProcedure,
                "FN" or "IF" or "TF" => DatabaseObjectType.StoredFunction,
                _ => throw new InvalidOperationException(reader.GetString(0)),
            };
            var obj = new DatabaseObject(objectType);
            obj.Name = reader.GetString(1);
            obj.Body = reader.GetString(2);
            obj.CreateTime = reader.GetDateTime(3);
            obj.LastAlteredTime = reader.GetDateTime(4);
            switch (objectType)
            {
                case DatabaseObjectType.View: definition.Views.Add(obj); break;
                case DatabaseObjectType.StoredProcedure: definition.StoredProcedures.Add(obj); break;
                case DatabaseObjectType.StoredFunction: definition.StoredFunctions.Add(obj); break;
            }
        }

        // User-defined table types
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            var u = new UserDefinedTableType(reader.GetString(1));
            u.CreateTime = reader.GetDateTime(2);
            u.LastAlteredTime = reader.GetDateTime(3);
            tableTypes.Add(reader.GetInt32(0), u);
            definition.UserDefinedTableTypes.Add(u);
        }

        // Columns of all user-defined table types
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            var u = tableTypes[reader.GetInt32(0)];
            var dbType = reader.GetString(2).ToEnum<SqlServer2022DbType>()
                ?? throw new InvalidCastException(reader.GetString(2));
            var c = new DataType();
            c.Name = reader.GetString(1);
            c.Ordinal = u.Columns.Count;
            c.DbType = new DbType(dbType);
            c.Length = reader.GetInt32(3);
            c.Precision = reader.GetByte(4);
            c.Scale = reader.GetByte(5);
            c.AllowNull = reader.GetBoolean(6);
            c.UdtTypeName = reader.GetString(7);
            u.Columns.Add(c);
        }
        return definition;
    }

    // Return all definitions in one command, rather than querying each object separately.
    private const String Query = """
SELECT object_id, name, create_date, modify_date
FROM sys.tables
WHERE name NOT IN (N'sysdiagrams', N'sp_renamediagram', N'sp_upgraddiagrams')
ORDER BY name;

SELECT t.object_id, sc.column_id, c.COLUMN_NAME,
    CASE WHEN ty.is_table_type = 1 THEN N'structured'
         WHEN ty.is_assembly_type = 1 THEN N'udt'
         WHEN c.DATA_TYPE = N'sql_variant' THEN N'variant'
         ELSE c.DATA_TYPE END AS DbType,
    c.CHARACTER_MAXIMUM_LENGTH,
    CAST(c.NUMERIC_PRECISION AS int),
    CAST(ISNULL(c.NUMERIC_SCALE, c.DATETIME_PRECISION) AS int),
    CONVERT(bit, CASE WHEN c.IS_NULLABLE = N'YES' THEN 1 ELSE 0 END),
    sc.is_identity, sc.is_rowguidcol,
    CASE WHEN ty.is_table_type = 1 OR ty.is_assembly_type = 1 THEN ty.name ELSE N'' END
FROM INFORMATION_SCHEMA.COLUMNS AS c
JOIN sys.schemas AS s ON c.TABLE_SCHEMA = s.name
JOIN sys.tables AS t ON c.TABLE_NAME = t.name AND s.schema_id = t.schema_id
JOIN sys.columns AS sc ON t.object_id = sc.object_id AND c.COLUMN_NAME = sc.name
JOIN sys.types AS ty ON sc.user_type_id = ty.user_type_id
ORDER BY t.object_id, c.ORDINAL_POSITION;

SELECT t.object_id, ic.column_id, ix.type_desc
FROM sys.tables AS t
JOIN sys.indexes AS ix ON t.object_id = ix.object_id
JOIN sys.index_columns AS ic ON ix.object_id = ic.object_id AND ix.index_id = ic.index_id
WHERE ix.is_primary_key = 1 AND ic.key_ordinal > 0;

SELECT t.object_id, ix.index_id, ic.column_id, ix.name,
    CASE ix.type
        WHEN 1 THEN N'Clustered'
        WHEN 2 THEN N'NonClustered'
        WHEN 3 THEN N'XML'
        WHEN 4 THEN N'Spatial'
        WHEN 5 THEN N'Clustered ColumnStore'
        WHEN 6 THEN N'NonClustered ColumnStore'
        WHEN 7 THEN N'NonClustered hash'
    END AS IndexType,
    ix.is_unique, ix.is_primary_key, ix.is_unique_constraint
FROM sys.tables AS t
JOIN sys.indexes AS ix ON t.object_id = ix.object_id
JOIN sys.index_columns AS ic ON ix.object_id = ic.object_id AND ix.index_id = ic.index_id
WHERE t.is_ms_shipped <> 1 AND ix.index_id > 0 AND ic.key_ordinal > 0
ORDER BY t.object_id, ix.name, ic.key_ordinal;

SELECT fk.parent_object_id, fc.parent_column_id, fk.name, t.name, pt.name, pc.name,
    fk.update_referential_action_desc, fk.delete_referential_action_desc
FROM sys.foreign_keys AS fk
JOIN sys.foreign_key_columns AS fc ON fk.object_id = fc.constraint_object_id
JOIN sys.tables AS t ON fk.parent_object_id = t.object_id
JOIN sys.tables AS pt ON fc.referenced_object_id = pt.object_id
JOIN sys.columns AS pc ON fc.referenced_object_id = pc.object_id AND fc.referenced_column_id = pc.column_id;

SELECT cc.parent_object_id, cc.name, cc.definition
FROM sys.check_constraints AS cc
JOIN sys.tables AS t ON cc.parent_object_id = t.object_id;

SELECT dc.parent_object_id, dc.parent_column_id, dc.name, dc.definition
FROM sys.default_constraints AS dc
JOIN sys.tables AS t ON dc.parent_object_id = t.object_id;

SELECT o.type, o.name, m.definition, o.create_date, o.modify_date
FROM sys.objects AS o
JOIN sys.sql_modules AS m ON o.object_id = m.object_id
WHERE o.type IN (N'V', N'P', N'FN', N'IF', N'TF')
    AND o.is_ms_shipped = 0
    AND m.definition IS NOT NULL
    AND (o.type NOT IN (N'FN', N'IF', N'TF') OR o.name <> N'fn_diagramobjects')
ORDER BY o.name;

SELECT tt.type_table_object_id, tt.name, o.create_date, o.modify_date
FROM sys.table_types AS tt
JOIN sys.objects AS o ON tt.type_table_object_id = o.object_id
ORDER BY tt.name;

SELECT tt.type_table_object_id, c.name,
    CASE WHEN ty.is_table_type = 1 THEN N'structured'
         WHEN ty.is_assembly_type = 1 THEN N'udt'
         WHEN ty.name = N'sql_variant' THEN N'variant'
         ELSE ty.name END AS DbType,
    CAST(CASE WHEN ty.name IN (N'nchar', N'nvarchar') AND c.max_length <> -1
              THEN c.max_length / 2 ELSE c.max_length END AS int),
    c.precision, c.scale, c.is_nullable,
    CASE WHEN ty.is_table_type = 1 OR ty.is_assembly_type = 1 THEN ty.name ELSE N'' END
FROM sys.table_types AS tt
JOIN sys.columns AS c ON tt.type_table_object_id = c.object_id
JOIN sys.types AS ty ON c.system_type_id = ty.system_type_id AND c.user_type_id = ty.user_type_id
WHERE ty.name <> N'sysname'
ORDER BY tt.type_table_object_id, c.column_id;
""";
}
