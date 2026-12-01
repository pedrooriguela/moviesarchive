using MoviesArchive.Domain.Exceptions;
using MoviesArchive.Domain.Interfaces;
using System.ComponentModel.DataAnnotations;
using MoviesArchive.Domain.Models.Auth;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Domain.Models.Users.Dtos;

namespace MoviesArchive.Domain.Services;
public class UserLoginService : IUserLoginService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasherService;
    private readonly IAuthTokenService _authTokenService;

    public UserLoginService(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasherService,
        IAuthTokenService authTokenService)
    {
        _userRepository = userRepository;
        _passwordHasherService = passwordHasherService;
        _authTokenService = authTokenService;
    }

    public async Task CreateAccountAsync(CreateUserRequestDto createUserRequestDto)
    {
        // Também vale para chamadas ao serviço que não passaram pelo model binding da API.
        Validator.ValidateProperty(createUserRequestDto.Name,
            new ValidationContext(createUserRequestDto) { MemberName = nameof(CreateUserRequestDto.Name) });
        Validator.ValidateProperty(createUserRequestDto.Email,
            new ValidationContext(createUserRequestDto) { MemberName = nameof(CreateUserRequestDto.Email) });
        var name = createUserRequestDto.Name.Trim();
        var email = createUserRequestDto.Email.Trim();

        var birthDate = createUserRequestDto.BirthDate
            ?? throw new InvalidBirthDateException();
        if (!BirthDates.IsValid(birthDate, BirthDates.Today()))
            throw new InvalidBirthDateException();

        if (ReservedUserNames.IsReserved(name))
            throw new UsernameAlreadyInUseException();

        if (await _userRepository.GetByUsernameAsync(name) != null)
            throw new UsernameAlreadyInUseException();

        if (await _userRepository.GetByEmailAsync(email) != null)
            throw new EmailAlreadyInUseException();

        var newUser = User.Builder.Create(name, email);
        newUser.BirthDate = birthDate;

        var hashedPassword = _passwordHasherService.Hash(newUser, createUserRequestDto.Password);

        newUser.SetPassword(hashedPassword);

        await _userRepository.AddAsync(newUser);
    }

    // JWT curto + refresh token (que o controller grava num cookie httpOnly)
    public async Task<AuthTokens> LogInAsync(LogInUserRequestDto logInUserRequestDto)
    {
        var login = logInUserRequestDto.Name.Trim();
        var isEmail = UserLoginIdentifiers.IsEmail(login);
        var user = isEmail
            ? await _userRepository.GetByEmailAsync(login)
            : await _userRepository.GetByUsernameAsync(login);

        if (user == null)
            throw new WrongUsernameOrPasswordException();

        if(!_passwordHasherService.Compare(user, user.Password, logInUserRequestDto.Password))
            throw new WrongUsernameOrPasswordException();

        return await _authTokenService.IssueAsync(user);
    }

}
