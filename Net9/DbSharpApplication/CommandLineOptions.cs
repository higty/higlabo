using HigLabo.DbSharp.MetaData;
using Microsoft.CSharp;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DbSharpApplication;

internal sealed class CommandLineOptions
{
    public string Command { get; }
    public string SchemePath { get; }
    public string? SettingName { get; private set; }
    public List<string> Names { get; } = new();
    public DatabaseObjectType? ObjectType { get; private set; }
    public string? Output { get; private set; }
    public bool ExistingOnly { get; private set; }
    public string? CopyFrom { get; private set; }
    public Dictionary<int, string> ResultSetNames { get; } = new();
    public Dictionary<string, string> EnumNames { get; } = new();
    public Dictionary<string, bool> AllowNull { get; } = new();
    public bool Save { get; private set; }

    public CommandLineOptions(string[] args)
    {
        if (args.Length < 2 || args[0] is not ("list" or "inspect" or "generate"))
        {
            throw new ArgumentException("Specify a command and a scheme XML file.");
        }
        Command = args[0];
        SchemePath = args[1];
        var seen = new HashSet<string>();
        for (int i = 2; i < args.Length; i++)
        {
            var option = args[i];
            if (Command == "list" || (Command == "inspect" && option is not ("--setting" or "--name" or "--type")))
            {
                throw new ArgumentException($"Option '{option}' is not supported by {Command}.");
            }
            if (option is not ("--name" or "--allow-null" or "--enum" or "--result-set-name") && seen.Add(option) == false)
            {
                throw new ArgumentException($"Duplicate option '{option}'.");
            }
            string ReadValue()
            {
                if (++i == args.Length || String.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--"))
                {
                    throw new ArgumentException($"Missing value for '{option}'.");
                }
                return args[i];
            }
            switch (option)
            {
                case "--existing-only": ExistingOnly = true; break;
                case "--save": Save = true; break;
                case "--setting": SettingName = ReadValue(); break;
                case "--name":
                    var value = ReadValue();
                    if (Names.Contains(value, StringComparer.OrdinalIgnoreCase))
                    {
                        throw new ArgumentException($"Duplicate object name '{value}'.");
                    }
                    Names.Add(value);
                    break;
                case "--type":
                    ObjectType = ReadValue() switch
                    {
                        "procedure" => DatabaseObjectType.StoredProcedure,
                        "table-type" => DatabaseObjectType.UserDefinedTableType,
                        _ => throw new ArgumentException("Use --type procedure or --type table-type."),
                    };
                    break;
                case "--output": Output = ReadValue(); break;
                case "--copy-from": CopyFrom = ReadValue(); break;
                case "--allow-null":
                case "--enum":
                case "--result-set-name":
                    ParseAssignment(option, ReadValue());
                    break;
                default: throw new ArgumentException($"Unknown option '{option}'.");
            }
        }

        if (Command == "list") { return; }
        if (SettingName == null) { throw new ArgumentException("Specify --setting <name>."); }
        var edit = CopyFrom != null || ResultSetNames.Count > 0 || EnumNames.Count > 0 || AllowNull.Count > 0;
        if (edit && Names.Count == 0) { throw new ArgumentException("Specify --name <object>."); }
        if (Save && edit == false) { throw new ArgumentException("No changes to save."); }
    }

    private void ParseAssignment(string option, string value)
    {
        var pair = value.Split('=', 2);
        if (pair.Length != 2 || String.IsNullOrWhiteSpace(pair[0]))
        {
            throw new ArgumentException($"Use {option} target=value.");
        }
        var target = pair[0];
        var text = pair[1];
        switch (option)
        {
            case "--allow-null":
                if (bool.TryParse(text, out var allowNull) == false || AllowNull.TryAdd(target, allowNull) == false)
                {
                    throw new ArgumentException("Specify each --allow-null target once as target=true or target=false.");
                }
                break;
            case "--enum":
                if ((text.Length > 0 && text.Split('.').All(IsIdentifier) == false) || EnumNames.TryAdd(target, text) == false)
                {
                    throw new ArgumentException("Specify each --enum target once as target=EnumName or target= to clear.");
                }
                break;
            case "--result-set-name":
                if (int.TryParse(target, out var index) == false || index < 1 || IsIdentifier(text) == false
                    || ResultSetNames.TryAdd(index, text) == false)
                {
                    throw new ArgumentException("Specify each --result-set-name once as 1=Name, 2=Name, etc.");
                }
                break;
        }
    }

    private static bool IsIdentifier(string value)
    {
        using var provider = new CSharpCodeProvider();
        return value.StartsWith('@') == false && provider.IsValidIdentifier(value);
    }
}
