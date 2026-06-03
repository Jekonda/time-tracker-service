namespace TimeTracking.Api.Models.Exceptions;

public abstract class TimeTrackingException : Exception
{
    protected TimeTrackingException(string message) : base(message)
    {
    }

    public abstract string ErrorCode { get; }
}
