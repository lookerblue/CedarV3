namespace CedarWeb.Client.Services;

public sealed class ApiException : Exception
{
    public ApiException(string message) : base(message)
    {
    }

    public ApiException(string message, IDictionary<string, string[]> errors) : base(message)
    {
        Errors = errors;
    }

    public IDictionary<string, string[]>? Errors { get; }
}
