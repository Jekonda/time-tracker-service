namespace TimeTracking.Api.Models.Exceptions;

public class ValidationException : TimeTrackingException
{
    public ValidationException(string message) : base(message)
    {
    }

    public override string ErrorCode => "validation_error";
}
