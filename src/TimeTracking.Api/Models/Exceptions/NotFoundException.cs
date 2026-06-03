namespace TimeTracking.Api.Models.Exceptions;

public class NotFoundException : TimeTrackingException
{
    public NotFoundException(string message) : base(message)
    {
    }

    public override string ErrorCode => "not_found";
}
