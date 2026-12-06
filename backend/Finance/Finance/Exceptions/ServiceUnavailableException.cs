namespace Finance.Exceptions;

// Thrown when a feature depends on configuration that is missing (e.g. Google:ClientId); becomes HTTP 503
public class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException(string message) : base(message)
    {
    }
}
