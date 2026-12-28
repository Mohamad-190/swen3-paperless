namespace DocVault.BatchService;

public class InvalidAccessLogException : Exception
{
    public InvalidAccessLogException(string message) : base(message)
    {
    }

    public InvalidAccessLogException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
