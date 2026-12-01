using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace MoviesArchive.Domain.Models.Users;

// A mesma regra classifica a entrada do login e valida os identificadores no cadastro.
public static class UserLoginIdentifiers
{
    public const string InvalidEmailMessage = "Informe um e-mail no formato nome@dominio.com.";
    public const string InvalidUsernameMessage = "O nome de usuário não pode ter formato de e-mail.";

    private static readonly Regex EmailPattern = new(
        @"^[^\s@]+@[^\s@]+\.[^\s@.]+$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static bool IsEmail(string? value) =>
        !string.IsNullOrWhiteSpace(value) && EmailPattern.IsMatch(value.Trim());
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class UserEmailAddressAttribute : ValidationAttribute
{
    public UserEmailAddressAttribute() : base(UserLoginIdentifiers.InvalidEmailMessage) { }

    public override bool IsValid(object? value) =>
        value is null || value is string text &&
            (string.IsNullOrWhiteSpace(text) || UserLoginIdentifiers.IsEmail(text));
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class UsernameNotEmailAttribute : ValidationAttribute
{
    public UsernameNotEmailAttribute() : base(UserLoginIdentifiers.InvalidUsernameMessage) { }

    public override bool IsValid(object? value) =>
        value is null || value is string text && !UserLoginIdentifiers.IsEmail(text);
}
