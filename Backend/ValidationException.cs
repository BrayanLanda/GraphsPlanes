namespace Backend;

public class ValidationException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public ValidationException(List<string> errors) : base(string.Join(Environment.NewLine, errors))
    {
        Errors = errors;
    }

    public ValidationException(string error) : this(new List<string> { error }) { }
}
