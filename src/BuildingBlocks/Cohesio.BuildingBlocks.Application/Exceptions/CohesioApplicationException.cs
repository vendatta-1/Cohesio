namespace Cohesio.BuildingBlocks.Application.Exceptions;

public class ApplicationException:Exception
{
    public ApplicationException(string message, Exception innerException) : base(message, innerException)
    {
        
    }
    public ApplicationException(string message)
        : base(message)
    {
    }
}