namespace DocVault.Core.Exceptions;

public class DuplicateTagException : ConflictException
{
    public DuplicateTagException(string name) : base($"Tag '{name}' already exists.")
    {
    }
}
