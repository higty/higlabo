using HigLabo.Core;
using HigLabo.DbSharp.MetaData;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DbSharpApplication;

internal static class CommandLine
{
    private const string Usage = """
        DbSharpApplication
          (no arguments)                       Open the GUI
          --version                            Show the application version
          --help                               Show this overview
          --help-ai                            Print the embedded Markdown guide for AI assistants
          <command> --help                     Show command details and PowerShell examples

          list <scheme.xml>                    List saved settings
          inspect <scheme.xml> --setting <name> [--name <object>] [--type <type>]
          generate <scheme.xml> --setting <name> [options]

          --name <object>          Repeat for multiple objects. Default: all saved objects.
          --type <type>            Filter saved objects by procedure or table-type.
          --output <folder>        Override the saved output folder for this run.
          --existing-only          Only regenerate C# files already in the output folder.

        Edits require --name and apply to every selected object in the following order:
          --copy-from <procedure>      Copy saved settings from the same scheme setting.
          --result-set-name 1=Name     Rename a result set by position (starts at 1).
          --enum <target>=EnumName     Set an enum or use target= to clear it.
          --allow-null <target>=<true|false>
          --save                       Save changes to the input XML after generation.

        Repeat assignments as needed. Use @Parameter, ResultName.Column or a table type
        column. ResultName.* is allowed for --allow-null. Use the final result set names.
        The CLI uses only definitions saved in the XML. Use the GUI to update them.
        generate overwrites matching C# files.
        """;

    private static string ReadGuide(string? command = null)
    {
        using var stream = typeof(CommandLine).Assembly.GetManifestResourceStream("DbSharpApplication.Docs.CLI.md")
            ?? throw new InvalidDataException("The embedded CLI guide is missing.");
        using var reader = new StreamReader(stream);
        var guide = reader.ReadToEnd().ReplaceLineEndings();
        if (command == null) { return guide; }

        // Each command has a level-two Markdown heading. Keep its examples and nested headings.
        var heading = Environment.NewLine + "## " + command + Environment.NewLine;
        var start = guide.IndexOf(heading, StringComparison.Ordinal);
        if (start < 0) { throw new InvalidDataException($"Missing help for '{command}'."); }
        var end = guide.IndexOf(Environment.NewLine + "## ", start + heading.Length, StringComparison.Ordinal);
        return guide[start..(end < 0 ? guide.Length : end)].Trim();
    }

    public static int Run(string[] args)
    {
        if (args is ["--help"] or ["-h"] or ["help"])
        {
            Console.WriteLine(Usage);
            return 0;
        }

        if (args is ["--version"])
        {
            Console.WriteLine($"DbSharpApplication {typeof(CommandLine).Assembly.GetName().Version}");
            return 0;
        }

        CommandLineOptions options;
        try
        {
            if (args is ["--help-ai"])
            {
                Console.WriteLine(ReadGuide().TrimEnd());
                return 0;
            }
            if (args is ["list" or "inspect" or "generate", "--help" or "-h"])
            {
                Console.WriteLine(ReadGuide(args[0]));
                return 0;
            }
            options = new CommandLineOptions(args);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine(Usage);
            return 2;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }

        try
        {
            var converter = new XmlConverter();
            var scheme = converter.Deserialize<SchemeData>(File.ReadAllText(options.SchemePath))
                ?? throw new InvalidDataException("Invalid scheme file.");
            if (options.Command == "list")
            {
                foreach (var item in scheme.GenerateSettingList) { Console.WriteLine(item.Name); }
                return 0;
            }

            var settings = scheme.GenerateSettingList.Where(x => x.Name == options.SettingName).ToList();
            if (settings.Count != 1)
            {
                throw new InvalidDataException($"Expected one setting named '{options.SettingName}', found {settings.Count}.");
            }
            var setting = settings[0];
            var objects = SelectObjects(setting, options);
            if (options.Command == "inspect")
            {
                foreach (var item in objects) { Inspect(item); }
                return 0;
            }

            Generate(setting, objects, options);
            if (options.Save)
            {
                SaveScheme(options.SchemePath, converter.Serialize(scheme));
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static List<DatabaseObject> SelectObjects(GenerateSetting setting, CommandLineOptions options)
    {
        var saved = setting.StoredProcedureList.Concat<DatabaseObject>(setting.UserDefinedTableType)
            .Where(x => options.ObjectType == null || x.ObjectType == options.ObjectType);
        var objects = new List<DatabaseObject>();
        if (options.Names.Count == 0)
        {
            objects.AddRange(saved);
        }
        else
        {
            var lookup = saved.ToLookup(x => x.Name);
            foreach (var name in options.Names)
            {
                var matches = lookup[name].ToList();
                if (matches.Count > 1) { throw new InvalidDataException($"Ambiguous object '{name}'. Specify --type."); }
                if (matches.Count == 0) { throw new InvalidDataException($"Object '{name}' not found in the scheme XML."); }
                objects.Add(matches[0]);
            }
        }

        if (options.ExistingOnly)
        {
            objects.RemoveAll(x => File.Exists(setting.GetSourceFilePath(x, options.Output)) == false);
            if (objects.Count == 0) { throw new InvalidDataException("No matching C# files in the output folder."); }
        }
        if (objects.Count == 0) { throw new InvalidDataException("No matching saved objects in this setting."); }
        return objects;
    }

    private static void Generate(GenerateSetting setting, List<DatabaseObject> objects, CommandLineOptions options)
    {
        if ((options.CopyFrom != null || options.ResultSetNames.Count > 0)
            && objects.Any(x => x is not StoredProcedure))
        {
            throw new InvalidDataException("Result sets and --copy-from require stored procedures.");
        }

        StoredProcedure? source = null;
        if (options.CopyFrom != null)
        {
            var matches = setting.StoredProcedureList.Where(x => x.Name == options.CopyFrom).ToList();
            if (matches.Count != 1 || objects.Contains(matches[0]))
            {
                throw new InvalidDataException($"Select a unique saved source procedure outside the targets: '{options.CopyFrom}'.");
            }
            source = matches[0];
        }

        foreach (var item in objects)
        {
            ApplySettings(item, options, source);
        }

        // Resolve all targets and overrides before writing the first file in a batch.
        foreach (var item in objects)
        {
            Console.WriteLine(setting.GenerateSourceFile(item, options.Output, options.ExistingOnly));
        }
    }

    private static void SaveScheme(string path, string xml)
    {
        // Only replace the original after the whole file has been written.
        var temporaryPath = path + "." + Path.GetRandomFileName();
        try
        {
            File.WriteAllText(temporaryPath, xml);
            File.Replace(temporaryPath, path, null);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static void ApplySettings(DatabaseObject item, CommandLineOptions options, StoredProcedure? source)
    {
        if (item is StoredProcedure sp)
        {
            if (source != null) { GenerateSetting.CopyParameterSettings(source, sp); }
            if (source != null && source.ResultSets.Count > 0)
            {
                if (source.ResultSets.Count != sp.ResultSets.Count)
                {
                    throw new InvalidDataException($"'{sp.Name}' has {sp.ResultSets.Count} result sets but '{source.Name}' has {source.ResultSets.Count}. Check the definitions before copying.");
                }
                for (int i = 0; i < sp.ResultSets.Count; i++)
                {
                    var previous = source.ResultSets[i];
                    if (sp.ResultSets[i].Columns.Any(x => previous.Columns.Exists(y => y.Name == x.Name)) == false)
                    {
                        throw new InvalidDataException($"'{sp.Name}' result set {i + 1} has no matching columns in '{source.Name}'. Check the result set order.");
                    }
                }
                GenerateSetting.CopyResultSetSettings(source, sp);
            }
            foreach (var (index, name) in options.ResultSetNames)
            {
                if (index > sp.ResultSets.Count)
                {
                    throw new InvalidDataException($"'{sp.Name}' has no result set {index}.");
                }
                if (name == sp.Name || name is "ResultSetsList" or "Name" or "DatabaseKey"
                    || sp.Parameters.Any(x => x.GetNameWithoutAtmark() == name)
                    || sp.ResultSets[index - 1].Columns.Any(x => x.Name == name))
                {
                    throw new InvalidDataException($"Result set name '{name}' conflicts with a generated member in '{sp.Name}'.");
                }
                sp.ResultSets[index - 1].Name = name;
            }
            if ((source != null || options.ResultSetNames.Count > 0)
                && sp.ResultSets.Select(x => x.Name).Distinct().Count() != sp.ResultSets.Count)
            {
                throw new InvalidDataException($"Duplicate result set names in '{sp.Name}'.");
            }
        }

        foreach (var (target, name) in options.EnumNames)
        {
            var column = FindColumns(item, target, false).Single();
            if (name.Length > 0 && column.DbType?.IsUserDefinedTableType() == true)
            {
                throw new InvalidDataException($"Set the enum on a column of the table type used by '{target}'.");
            }
            column.EnumName = name;
        }
        foreach (var (target, value) in options.AllowNull)
        {
            foreach (var column in FindColumns(item, target, true)) { column.AllowNull = value; }
        }
    }

    private static List<DataType> FindColumns(DatabaseObject item, string target, bool allowWildcard)
    {
        IEnumerable<DataType> columns;
        var all = false;
        if (item is StoredProcedure sp)
        {
            if (target.StartsWith('@'))
            {
                columns = sp.Parameters.Where(x => x.GetNameWithoutAtmark() == target[1..]);
            }
            else
            {
                var parts = target.Split('.', 2);
                if (parts.Length != 2) { throw new InvalidDataException("Use ResultSet.Column or @Parameter."); }
                var results = sp.ResultSets.Where(x => x.Name == parts[0]).ToList();
                if (results.Count != 1) { throw new InvalidDataException($"Unknown or ambiguous result set '{parts[0]}' in '{sp.Name}'."); }
                all = allowWildcard && parts[1] == "*";
                columns = results[0].Columns.Where(x => all || x.Name == parts[1]);
            }
        }
        else
        {
            columns = ((UserDefinedTableType)item).Columns.Where(x => x.Name == target);
        }
        var matches = columns.ToList();
        if (matches.Count == 0 || (matches.Count > 1 && all == false))
        {
            throw new InvalidDataException($"Unknown or ambiguous target '{target}' in '{item.Name}'.");
        }
        return matches;
    }

    private static void Inspect(DatabaseObject item)
    {
        Console.WriteLine($"[{item.ObjectType}] {item.Name}");
        if (item is StoredProcedure sp)
        {
            PrintColumns("Parameters", sp.Parameters);
            for (int i = 0; i < sp.ResultSets.Count; i++)
            {
                var result = sp.ResultSets[i];
                PrintColumns($"ResultSet {i + 1}: {result.Name}", result.Columns);
            }
        }
        else
        {
            PrintColumns("Columns", ((UserDefinedTableType)item).Columns);
        }
    }

    private static void PrintColumns(string label, IEnumerable<DataType> columns)
    {
        Console.WriteLine($"[{label}]");
        Console.WriteLine("Name\tDbType\tDirection\tAllowNull\tEnumName");
        foreach (var column in columns)
        {
            var parameter = column as SqlInputParameter;
            var type = column.DbType?.ToString();
            if (parameter != null && String.IsNullOrEmpty(parameter.UserTableTypeName) == false)
            {
                type = parameter.UserTableTypeName;
            }
            else if (column.DbType?.CanDeclareLength() == true && column.Length.HasValue)
            {
                type += column.Length == -1 ? "(max)" : $"({column.Length})";
            }
            else if (column.DbType?.CanDeclarePrecisionScale() == true && column.Precision.HasValue)
            {
                type += column.Scale.HasValue ? $"({column.Precision},{column.Scale})" : $"({column.Precision})";
            }
            var allowNull = column.AllowNull ? "true" : "false";
            Console.WriteLine($"{column.Name}\t{type}\t{parameter?.ParameterDirection}\t{allowNull}\t{column.EnumName}");
        }
    }
}
