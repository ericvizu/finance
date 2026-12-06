namespace Finance.Exceptions;

// Thrown when the request conflicts with existing data (e.g. duplicated name); becomes HTTP 409
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
