using System.Security.Claims;
using MoviesArchive.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using MoviesArchive.Domain.Exceptions;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Users.Dtos;
using Microsoft.AspNetCore.Mvc;
using MoviesArchive.Domain.Dtos;
using MoviesArchive.Domain.Models.Users;

namespace MoviesArchive.Api.Controllers;

[ApiController]
public class UserController : Controller
{
    private const long MaxPhotoSize = 5 * 1024 * 1024;
    private const long MaxCoverSize = 512 * 1024;
    private readonly IUserRepository _userRepository;
    private readonly IJwtService _jwtService;
    private readonly IUserLoginService _userLoginService;
    private readonly IPasswordResetService _passwordResetService;
    private readonly IAccountDeletionService _accountDeletionService;
    private readonly ISocialRepository _socialRepository;

    public UserController(
        IUserRepository userRepository,
        IUserLoginService userLoginService,
        IJwtService jwtService,
        IPasswordResetService passwordResetService,
        IAccountDeletionService accountDeletionService,
        ISocialRepository socialRepository)
    {
        _userRepository = userRepository;
        _userLoginService = userLoginService;
        _jwtService = jwtService;
        _passwordResetService = passwordResetService;
        _accountDeletionService = accountDeletionService;
        _socialRepository = socialRepository;
    }

    [HttpPost("api/users/signup")]
    public async Task<IActionResult> SignUpAsync([FromBody] CreateUserRequestDto request)
    {
        try
        {
        await _userLoginService.CreateAccountAsync(request);
        return Ok();
        }
        catch (UsernameAlreadyInUseException ex)
        {
            return Conflict(new { field = "username", message = ex.Message });
        }
        catch (EmailAlreadyInUseException ex)
        {
            return Conflict(new { field = "email", message = ex.Message });
        }
        catch (InvalidBirthDateException ex)
        {
            // Mesmo formato dos erros de validação, para o front mostrar no campo
            return BadRequest(new { errors = new Dictionary<string, string[]> { ["birthDate"] = [ex.Message] } });
        }
    }

    [HttpGet("api/users/signin")]
    public async Task<IActionResult> SignInAsync([FromQuery] LogInUserRequestDto request)
    {
        try
        {
            var tokens = await _userLoginService.LogInAsync(request);
            // O refresh token vai no cookie httpOnly; o corpo leva só o JWT curto
            RefreshTokenCookie.Write(Response, tokens.RefreshToken, tokens.RefreshTokenExpiresAt);
            return Ok(new { token = tokens.AccessToken });
        }
        catch ( WrongUsernameOrPasswordException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("api/users/me")]
    public async Task<IActionResult> GetMyProfileAsync()
    {
        var userId = GetAuthenticatedUserId();
        if (userId == null)
            return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId.Value);
        if (user == null)
            return NotFound();

        return Ok(new UserProfileResponseDto
        {
            Name = user.Name,
            DisplayName = user.DisplayName,
            Email = user.Email,
            PhotoUrl = GetPhotoUrl(user.Id, user.PhotoData != null),
            CoverUrl = GetCoverUrl(user.Id, user.CoverData != null),
            AvatarBackgroundColor = user.AvatarBackgroundColor,
            BirthDate = user.BirthDate,
            IsAdmin = user.IsAdmin,
            IsPrivate = user.IsPrivate
        });
    }

    [Authorize]
    [HttpGet("api/users/{userId:guid}/photo")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetProfilePhotoAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user?.PhotoData == null || user.PhotoContentType == null ||
            !await CanViewMediaAsync(user, user.PhotoVisibility))
            return NotFound();

        return File(user.PhotoData, user.PhotoContentType);
    }

    [Authorize]
    [HttpGet("api/users/{userId:guid}/cover")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetProfileCoverAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user?.CoverData == null || user.CoverContentType == null ||
            !await CanViewMediaAsync(user, user.CoverVisibility))
            return NotFound();
        return File(user.CoverData, user.CoverContentType);
    }

    [Authorize]
    [HttpPut("api/users/me")]
    public async Task<IActionResult> UpdateMyProfileAsync([FromBody] UpdateUserProfileRequestDto request)
    {
        var userId = GetAuthenticatedUserId();
        if (userId == null)
            return Unauthorized();

        var name = request.Name.Trim();
        if (name.Length == 0)
            return BadRequest(new { message = "Nome de usuário é obrigatório." });

        if (ReservedUserNames.IsReserved(name))
            return Conflict(new { field = "name", message = "Esse nome de usuário já está em uso." });

        var existingUser = await _userRepository.GetByUsernameAsync(name);
        if (existingUser != null && existingUser.Id != userId.Value)
            return Conflict(new { field = "name", message = "Esse nome de usuário já está em uso." });

        // Data de nascimento: contas antigas informam uma vez e depois ela não muda mais,
        // para ninguém trocar a idade e escapar da restrição de menores
        if (request.BirthDate is DateOnly birthDate)
        {
            var current = await _userRepository.GetByIdAsync(userId.Value);
            if (current == null)
                return NotFound();

            if (current.BirthDate is DateOnly saved && saved != birthDate)
                return Conflict(new { field = "birthDate", message = "A data de nascimento não pode ser alterada depois de informada." });

            if (current.BirthDate == null)
            {
                if (!BirthDates.IsValid(birthDate, BirthDates.Today()))
                    return BadRequest(new { errors = new Dictionary<string, string[]> { ["birthDate"] = ["Informe uma data de nascimento válida."] } });

                await _userRepository.SetBirthDateAsync(userId.Value, birthDate);
            }
        }

        var updated = await _userRepository.UpdateProfileAsync(userId.Value, name);
        if (!updated)
            return NotFound();

        var user = await _userRepository.GetByIdAsync(userId.Value);
        return Ok(new UserProfileResponseDto
        {
            Name = user!.Name,
            DisplayName = user.DisplayName,
            Email = user.Email,
            PhotoUrl = GetPhotoUrl(user.Id, user.PhotoData != null),
            CoverUrl = GetCoverUrl(user.Id, user.CoverData != null),
            AvatarBackgroundColor = user.AvatarBackgroundColor,
            BirthDate = user.BirthDate,
            IsAdmin = user.IsAdmin,
            IsPrivate = user.IsPrivate
        });
    }

    [Authorize]
    [HttpPut("api/users/me/photo")]
    [RequestSizeLimit(MaxPhotoSize + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxPhotoSize + 64 * 1024)]
    public async Task<IActionResult> UpdateMyProfilePhotoAsync([FromForm] IFormFile? photo)
    {
        var userId = GetAuthenticatedUserId();
        if (userId == null)
            return Unauthorized();

        if (photo == null || photo.Length == 0)
            return BadRequest(new { message = "Selecione uma foto para enviar." });

        if (photo.Length > MaxPhotoSize)
            return BadRequest(new { message = "A foto deve ter no máximo 5 MB." });

        await using var buffer = new MemoryStream();
        await photo.CopyToAsync(buffer);
        var photoData = buffer.ToArray();
        var contentType = DetectPhotoContentType(photoData);
        if (contentType == null)
            return BadRequest(new { message = "Envie uma imagem JPEG, PNG ou WebP válida." });

        var updated = await _userRepository.UpdateProfilePhotoAsync(userId.Value, photoData, contentType);
        if (!updated)
            return NotFound();

        return Ok(new { photoUrl = GetPhotoUrl(userId.Value, hasPhoto: true) });
    }

    [Authorize]
    [HttpDelete("api/users/me/photo")]
    public async Task<IActionResult> RemoveMyProfilePhotoAsync()
    {
        var userId = GetAuthenticatedUserId();
        if (userId == null)
            return Unauthorized();

        var removed = await _userRepository.RemoveProfilePhotoAsync(userId.Value);
        if (!removed)
            return NotFound();

        return NoContent();
    }

    [Authorize]
    [HttpPut("api/users/me/cover")]
    [RequestSizeLimit(MaxCoverSize + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxCoverSize + 64 * 1024)]
    public async Task<IActionResult> UpdateMyProfileCoverAsync([FromForm] IFormFile? cover)
    {
        var userId = GetAuthenticatedUserId();
        if (userId == null) return Unauthorized();
        if (cover == null || cover.Length == 0) return BadRequest(new { message = "Selecione uma capa para enviar." });
        if (cover.Length > MaxCoverSize) return BadRequest(new { message = "A capa deve ter no máximo 512 KB." });

        await using var buffer = new MemoryStream();
        await cover.CopyToAsync(buffer);
        var data = buffer.ToArray();
        var contentType = DetectPhotoContentType(data);
        if (contentType == null) return BadRequest(new { message = "Envie uma imagem JPEG, PNG ou WebP válida." });
        if (!await _userRepository.UpdateProfileCoverAsync(userId.Value, data, contentType)) return NotFound();
        return Ok(new { coverUrl = GetCoverUrl(userId.Value, hasCover: true) });
    }

    [Authorize]
    [HttpDelete("api/users/me/cover")]
    public async Task<IActionResult> RemoveMyProfileCoverAsync()
    {
        var userId = GetAuthenticatedUserId();
        if (userId == null) return Unauthorized();
        return await _userRepository.RemoveProfileCoverAsync(userId.Value) ? NoContent() : NotFound();
    }

    [Authorize]
    [HttpDelete("api/users/me")]
    public async Task<IActionResult> DeleteMyAccountAsync([FromBody] DeleteAccountRequestDto request)
    {
        var userId = GetAuthenticatedUserId();
        if (userId == null)
            return Unauthorized();

        try
        {
            await _accountDeletionService.DeleteAccountAsync(
                userId.Value, request.Password, request.Destination!.Value);
            return NoContent();
        }
        catch (WrongPasswordException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UserNotFoundException)
        {
            return NotFound();
        }
    }

    private static string? GetPhotoUrl(Guid userId, bool hasPhoto) =>
        hasPhoto ? $"/api/users/{userId}/photo" : null;

    private static string? GetCoverUrl(Guid userId, bool hasCover) =>
        hasCover ? $"/api/users/{userId}/cover" : null;

    private async Task<bool> CanViewMediaAsync(User owner, string visibility)
    {
        if (GetAuthenticatedUserId() is not Guid viewer || owner.IsRemoved) return false;
        if (owner.Id == viewer) return true;
        if (await _socialRepository.GetActiveUserAsync(viewer) == null ||
            await _socialRepository.IsBlockedEitherWayAsync(viewer, owner.Id)) return false;
        var follow = await _socialRepository.GetFollowAsync(viewer, owner.Id);
        return ProfileVisibility.CanView(visibility, false, follow?.IsAccepted == true);
    }

    private static string? DetectPhotoContentType(byte[] data)
    {
        if (data.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
            return "image/jpeg";

        if (data.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return "image/png";

        if (data.Length >= 12 &&
            data.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
            data.AsSpan(8, 4).SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return null;
    }

    private Guid? GetAuthenticatedUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : null;
    }


[HttpPost("api/users/forgot-password")]
    public async Task<IActionResult> SendResetPasswordLinkAsync([FromBody] string email)
    {
        try
        {
            await _passwordResetService.AskPasswordResetAsync(email);
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { message = "Não foi possível enviar o e-mail de recuperação agora. Tente novamente mais tarde." });
        }
    }

    [HttpPost("api/users/reset-password")]
    public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordDto request)
    {
        try
        {
            var reset = await _passwordResetService.ResetPasswordAsync(request.NewPassword, request.Token);
            if (!reset)
                return BadRequest(new { message = "Este link de redefinição expirou ou já foi usado. Peça um novo para continuar." });
            return Ok();
        }
        catch(Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
