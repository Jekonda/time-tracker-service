namespace TimeTracking.Api.Models.Exceptions;

public class ConflictException : TimeTrackingException
{
    public ConflictException(string message) : base(message)
    {
    }

    public override string ErrorCode => "conflict";
}
