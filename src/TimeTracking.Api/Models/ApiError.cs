namespace TimeTracking.Api.Models;

public class ApiError
{
    public ApiError(string error, string message)
    {
        Error = error;
        Message = message;
    }

    public string Error { get; set; }
    public string Message { get; set; }
}
