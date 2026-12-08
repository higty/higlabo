using System.Data.Common;

namespace HigLabo.Data;

public static class ExceptionExtensions
{
    public static bool IsDatabaseException(this Exception exception)
    {
        if (exception is DatabaseException or DbException) { return true; }
        if (exception is AggregateException aggregateException)
        {
            return aggregateException.InnerExceptions.Any(x => x.IsDatabaseException());
        }
        return exception.InnerException?.IsDatabaseException() == true;
    }
}
