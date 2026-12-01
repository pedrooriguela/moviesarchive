using System.Reflection;
using MoviesArchive.Domain.Exceptions;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Auth;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Domain.Models.Users.Dtos;
using MoviesArchive.Domain.Services;
using MoviesArchive.Infra.Services;

public static class AuthChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        var account = new User("nome@dominio", "pessoa@dominio.com") { Password = "hash" };
        var issued = 0;
        var sent = new List<string>();
        string? savedToken = null;
        DateTime? expires = null;
        var users = Proxy<IUserRepository>((method, args) => method.Name switch
        {
            nameof(IUserRepository.GetByUsernameAsync) => Task.FromResult((string)args[0]! == account.Name ? account : null),
            nameof(IUserRepository.GetByEmailAsync) => Task.FromResult((string)args[0]! == account.Email ? account : null),
            nameof(IUserRepository.UpdatePasswordResetTokenAsync) => SaveReset(args),
            _ => throw new NotSupportedException(method.Name),
        });
        var passwords = Proxy<IPasswordHasherService>((method, args) => method.Name switch
        {
            nameof(IPasswordHasherService.Compare) => (string)args[2]! == "correta",
            _ => throw new NotSupportedException(method.Name),
        });
        var tokens = Proxy<IAuthTokenService>((method, _) =>
        {
            if (method.Name != nameof(IAuthTokenService.IssueAsync)) throw new NotSupportedException(method.Name);
            issued++;
            return Task.FromResult(new AuthTokens("access", "refresh", DateTimeOffset.UtcNow.AddDays(1)));
        });
        var email = Proxy<IEmailService>((method, args) =>
        {
            if (method.Name != nameof(IEmailService.SendAsync)) throw new NotSupportedException(method.Name);
            sent.Add((string)args[2]!);
            return Task.CompletedTask;
        });
        var login = new UserLoginService(users, passwords, tokens);
        await login.LogInAsync(new LogInUserRequestDto { Name = " nome@dominio ", Password = "correta" });
        await login.LogInAsync(new LogInUserRequestDto { Name = " pessoa@dominio.com ", Password = "correta" });
        check(issued == 2, "Login aceita nome com @ sem formato de email e email completo, normalizando espaços externos.");

        string? unknownMessage = null;
        try { await login.LogInAsync(new() { Name = "ausente@dominio.com", Password = "correta" }); }
        catch (WrongUsernameOrPasswordException error) { unknownMessage = error.Message; }
        string? wrongPasswordMessage = null;
        try { await login.LogInAsync(new() { Name = account.Email, Password = "errada" }); }
        catch (WrongUsernameOrPasswordException error) { wrongPasswordMessage = error.Message; }
        check(unknownMessage != null && unknownMessage == wrongPasswordMessage && issued == 2,
            "Email inexistente e senha incorreta produzem o mesmo erro genérico, sem emitir sessão.");

        var reset = new PasswordResetService(users, email, passwords, tokens);
        await reset.AskPasswordResetAsync("ausente@dominio.com");
        check(savedToken == null && sent.Count == 0, "Recuperar email inexistente termina normalmente sem envio nem token.");
        var before = DateTime.UtcNow;
        await reset.AskPasswordResetAsync(account.Email);
        var after = DateTime.UtcNow;
        check(expires >= before.AddMinutes(30) && expires <= after.AddMinutes(30), "Link de recuperação expira em 30 minutos.");
        check(savedToken != null && sent.Count == 1 && sent[0].Contains($"token={savedToken}") && sent[0].Contains("30 minutos"),
            "Email contém exatamente o token persistido e informa o mesmo prazo do servidor.");

        Task SaveReset(object?[] args)
        {
            savedToken = (string?)args[1];
            expires = (DateTime?)args[2];
            return Task.CompletedTask;
        }
    }

    private static T Proxy<T>(Func<MethodInfo, object?[], object?> handler) where T : class
    {
        var proxy = DispatchProxy.Create<T, SocialChecks.StubProxy>();
        ((SocialChecks.StubProxy)(object)proxy).Handler = handler;
        return proxy;
    }
}
