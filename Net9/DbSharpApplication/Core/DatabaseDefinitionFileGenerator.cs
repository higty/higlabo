using HigLabo.Core;
using HigLabo.DbSharp.MetaData;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Shapes;

namespace DbSharpApplication;

public class DatabaseObjectDefinitionLoadedEventArgs : EventArgs
{
    public String Name { get; set; }

    public DatabaseObjectDefinitionLoadedEventArgs(String name)
    {
        this.Name = name;
    }
}
public class DatabaseDefinitionFileGenerator
{
    public static class RegexList
    {
        public static Regex From_Object = new Regex("from[\\s]+(?<Name>[^\\s]*)\\s");
    }
    public class SchemeData
    {
        public List<Table> Tables { get; init; } = new();
    }
    public event EventHandler<DatabaseObjectDefinitionLoadedEventArgs>? Loaded;

    public String ConnectionString { get; set; } = "";

    public DatabaseDefinitionFileGenerator(String connectionString)
    {
        this.ConnectionString = connectionString;
    }

    public async Task<DatabaseDefinitionData> LoadDefinitionsAsync()
    {
        var reader = new SqlServerDatabaseDefinitionReader(this.ConnectionString);
        var definition = await reader.ReadAsync();
        foreach (var item in definition.Tables.Cast<DatabaseObject>()
            .Concat(definition.Views)
            .Concat(definition.UserDefinedTableTypes)
            .Concat(definition.StoredFunctions)
            .Concat(definition.StoredProcedures))
        {
            this.Loaded?.Invoke(this, new DatabaseObjectDefinitionLoadedEventArgs(item.Name));
        }
        return definition;
    }
    public String CreateTableFile(DatabaseDefinitionData definition)
    {
        var l = new List<DatabaseObjectDefinition>();
        var reader = new SqlServerDatabaseSchemaReader(this.ConnectionString);
        var tt = definition.Tables.Where(el => el.HasPrimaryKeyColumn()).ToList();
        foreach (var t in tt)
        {
            if (l.Exists(el => el.Name == t.Name)) { continue; }

            var o = new DatabaseObjectDefinition(t);
            o.BodyText = reader.GetDefinitionText(t);

            FindDependencyTable(l, o, tt, reader);

            l.Add(o);
        }
        return this.CreateFileText(l);
    }
    private void FindDependencyTable(List<DatabaseObjectDefinition> list, DatabaseObjectDefinition obj
        , List<Table> tableList, SqlServerDatabaseSchemaReader reader)
    {
        var t = tableList.Find(el => el.Name == obj.Name);
        if (t == null) { return; }
        foreach (var c in t.Columns.Where(el => el.ForeignKey != null))
        {
            if (c.ForeignKey == null) { continue; }
            var parentTable = tableList.Find(el => el.Name == c.ForeignKey.ParentTableName);

            if (parentTable == null) { continue; }
            if (parentTable.Name == t.Name) { continue; }
            if (list.Exists(el => el.Name == parentTable.Name)) { continue; }

            var o = new DatabaseObjectDefinition(parentTable);
            o.BodyText = reader.GetDefinitionText(parentTable);

            FindDependencyTable(list, o, tableList, reader);

            obj.DependencyList.Add(o);
            list.Add(o);
        }
    }

    public String CreateStoredProcedureFile(DatabaseDefinitionData definition)
    {
        var l = new List<DatabaseObjectDefinition>();
        var spList = definition.StoredProcedures;

        foreach (var item in definition.Views)
        {
            var o = new DatabaseObjectDefinition(item);
            l.Add(o);
        }
        foreach (var item in definition.UserDefinedTableTypes)
        {
            var o = new DatabaseObjectDefinition(item);
            o.BodyText = item.GetDefinitionText();
            l.Add(o);
        }
        foreach (var item in definition.StoredFunctions)
        {
            var o = new DatabaseObjectDefinition(item);
            l.Add(o);
        }
        foreach (var sp in spList)
        {
            var o = new DatabaseObjectDefinition(sp);

            FindDependencyStoredProcedure(o, spList);

            l.Add(o);
        }
        return this.CreateFileText(l);
    }
    private String CreateFileText(List<DatabaseObjectDefinition> objectList)
    {
        var l = objectList;
        var nameList = new List<String>();
        var sb = new StringBuilder();
        foreach (var item in l)
        {
            if (nameList.Contains(item.Name)) { continue; }
            nameList.Add(item.Name);

            foreach (var parentItem in item.DependencyList)
            {
                if (nameList.Contains(parentItem.Name)) { continue; }
                nameList.Add(parentItem.Name);

                sb.AppendLine(CreateScript(parentItem));
            }
            sb.AppendLine(CreateScript(item));
        }

        return sb.ToString();
    }
    private void FindDependencyStoredProcedure(DatabaseObjectDefinition obj, List<DatabaseObject> list)
    {
        foreach (var item in list.FindAll(el => obj.BodyText.Contains(" " + el.Name + " ")))
        {
            if (obj.Name == item.Name) { continue; }

            var o = new DatabaseObjectDefinition(item);
            obj.DependencyList.Add(o);

            FindDependencyStoredProcedure(o, list);
        }

    }
    private String CreateScript(DatabaseObjectDefinition obj)
    {
        var sb = new StringBuilder();

        if (obj.DependencyList.Count == 0)
        {
            sb.AppendLine("/**************************************************************************/");
        }
        else
        {
            sb.AppendLine("/***************************************************************************");
            sb.AppendLine($"{obj.Name} has Dependency to");
            foreach (var item in obj.DependencyList)
            {
                sb.AppendLine(item.Name);
            }
            sb.AppendLine("***************************************************************************/");
        }
        var bodyText = Regex.Replace(obj.BodyText, @"\A(?:\s*/\*{2,}/\s*)+", "");
        var sr = new StringReader(bodyText);
        var commentPassed = false;
        if (obj.ObjectType == DatabaseObjectType.Table ||
            obj.ObjectType == DatabaseObjectType.UserDefinedTableType)
        {
            commentPassed = true;
        }
        while (sr.Peek() > -1)
        {
            var line = sr.ReadLine() ?? "";
            if (commentPassed == false)
            {
                if (line.EndsWith("--------*/"))
                {
                    commentPassed = true;
                }
                continue;
            }
            sb.AppendLine(line);
        }
        if (commentPassed)
        {
            if (obj.ObjectType == DatabaseObjectType.StoredProcedure ||
                obj.ObjectType == DatabaseObjectType.StoredFunction)
            {
                sb.AppendLine("");
            }
        }
        else
        {
            sb.AppendLine(bodyText);
        }
        var body = Regex.Replace(sb.ToString().TrimEnd(), @"^\s*CREATE\s+(PROCEDURE|VIEW|FUNCTION)\s", "CREATE OR ALTER $1 "
            , RegexOptions.IgnoreCase | RegexOptions.Multiline);

        if (obj.ObjectType == DatabaseObjectType.Table)
        {
            return $"{body}{Environment.NewLine}";
        }
        else
        {
            return $"{body}{Environment.NewLine}GO{Environment.NewLine}";
        }
    }

    public String CreateTableSchemeJsonText(DatabaseDefinitionData definition)
    {
        var schemeData = new SchemeData()
        {
            Tables = definition.Tables.Where(el => el.HasPrimaryKeyColumn()).ToList(),
        };
        return JsonConvert.SerializeObject(schemeData);
    }
}
