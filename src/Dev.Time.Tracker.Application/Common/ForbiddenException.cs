namespace Dev.Time.Tracker.Application.Common;

public sealed class ForbiddenException(string message) : Exception(message)
{
}