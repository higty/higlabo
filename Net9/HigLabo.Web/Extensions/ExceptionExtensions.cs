using HigLabo.Core;
using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Text;

namespace HigLabo.Web;

public static class ExceptionExtensions
{
    public static string AddRazorSourceLocation(this Exception exception, string description)
    {
        try
        {
            var locationList = new List<string>();
            AddRazorSourceLocation(exception, locationList);
            foreach (var ex in EnumerateInnerExceptions(exception))
            {
                AddRazorSourceLocation(ex, locationList);
            }
            if (locationList.Count == 0)
            {
                return description;
            }

            var sb = new StringBuilder(description);
            sb.AppendLine();
            sb.AppendLine();
            sb.AppendLine("Razor source location:");
            foreach (var item in locationList.Distinct())
            {
                sb.Append("  ").AppendLine(item);
            }
            return sb.ToString();
        }
        catch
        {
            return description;
        }
    }
    private static IEnumerable<Exception> EnumerateInnerExceptions(Exception exception)
    {
        if (exception is AggregateException aggregateException)
        {
            foreach (var ex in aggregateException.InnerExceptions)
            {
                yield return ex;
                foreach (var innerException in EnumerateInnerExceptions(ex))
                {
                    yield return innerException;
                }
            }
        }
        else if (exception.InnerException != null)
        {
            yield return exception.InnerException;
            foreach (var innerException in EnumerateInnerExceptions(exception.InnerException))
            {
                yield return innerException;
            }
        }
    }
    private static void AddRazorSourceLocation(Exception exception, List<string> locationList)
    {
        var stackTrace = new StackTrace(exception, true);
        foreach (var frame in stackTrace.GetFrames() ?? Array.Empty<StackFrame>())
        {
            var location = GetRazorSourceLocation(frame);
            if (location.HasValue())
            {
                locationList.Add(location);
            }
        }
    }
    private static string GetRazorSourceLocation(StackFrame frame)
    {
        var fileName = frame.GetFileName();
        var lineNumber = frame.GetFileLineNumber();
        if (string.IsNullOrEmpty(fileName) == false &&
            fileName.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase))
        {
            return lineNumber > 0 ? $"{fileName}:line {lineNumber}" : fileName;
        }

        var method = frame.GetMethod();
        if (method == null) { return ""; }
        var modulePath = method.Module.FullyQualifiedName;
        if (modulePath.HasValue() == false) { return ""; }

        var pdbPath = Path.ChangeExtension(modulePath, ".pdb");
        if (System.IO.File.Exists(pdbPath) == false) { return ""; }

        try
        {
            using var stream = System.IO.File.OpenRead(pdbPath);
            using var provider = MetadataReaderProvider.FromPortablePdbStream(stream);
            var reader = provider.GetMetadataReader();
            var methodHandle = (MethodDefinitionHandle)MetadataTokens.Handle(method.MetadataToken);
            if (methodHandle.IsNil) { return ""; }

            var debugInfo = reader.GetMethodDebugInformation(methodHandle);
            var ilOffset = frame.GetILOffset();
            SequencePoint? selectedPoint = null;
            foreach (var point in debugInfo.GetSequencePoints())
            {
                if (point.IsHidden) { continue; }
                if (point.Document.IsNil) { continue; }
                if (ilOffset < 0 || point.Offset <= ilOffset)
                {
                    selectedPoint = point;
                }
            }
            if (selectedPoint == null) { return ""; }

            var document = reader.GetDocument(selectedPoint.Value.Document);
            var documentName = reader.GetString(document.Name);
            if (documentName.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase) == false)
            {
                return "";
            }
            return $"{documentName}:line {selectedPoint.Value.StartLine}";
        }
        catch
        {
            return "";
        }
    }
}
