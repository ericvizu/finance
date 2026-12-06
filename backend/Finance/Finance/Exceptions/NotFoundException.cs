namespace Finance.Exceptions;

// Thrown when a resource doesn't exist or doesn't belong to the user; becomes HTTP 404
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}
