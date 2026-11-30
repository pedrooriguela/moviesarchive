namespace MoviesArchive.Domain.Exceptions;

public enum SocialErrorKind
{
    NotFound,
    Forbidden,
    Conflict,
}

// Regra do social não atendida. Code é fixo (o front decide o que mostrar a partir dele);
// Message é o texto para a pessoa.
public class SocialException : Exception
{
    public SocialException(SocialErrorKind kind, string code, string message) : base(message)
    {
        Kind = kind;
        Code = code;
    }

    public SocialErrorKind Kind { get; }
    public string Code { get; }
}
