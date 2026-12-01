using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Movies;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Domain.Models.Users.Dtos;

namespace MoviesArchive.Api.Controllers;

[ApiController]
[Authorize]
public sealed class ProfilePreferencesController(IProfilePreferencesRepository preferences, ISocialService social) : ControllerBase
{
    private Guid? ViewerId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub"), out var id) ? id : null;

    [HttpGet("api/users/me/preferences")]
    public async Task<IActionResult> GetAsync()
    {
        if (ViewerId is not Guid viewer) return Unauthorized();
        var result = await preferences.GetAsync(viewer);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("api/users/me/preferences")]
    public async Task<IActionResult> UpdateAsync([FromBody] UserPreferencesDto request)
    {
        if (ViewerId is not Guid viewer) return Unauthorized();
        string[] themes = ["classic", "dark", "cinema", "retro", "pop", "contrast"];
        string[] scales = ["small", "normal", "large", "xlarge"];
        string?[] visibilities = [request.PhotoVisibility, request.CoverVisibility, request.BioVisibility,
            request.GenresVisibility, request.BirthdayVisibility, request.ReviewsVisibility,
            request.ListsVisibility, request.WatchlistVisibility, request.ConnectionsVisibility, request.ActivityVisibility];
        var genresValid = request.FavoriteGenres != null && request.FavoriteGenres.Length <= 6 &&
            request.FavoriteGenres.All(value => Enum.TryParse<Genre>(value, false, out var genre) && Enum.IsDefined(genre));
        if (!themes.Contains(request.ThemeKey) || !scales.Contains(request.FontScale) ||
            !Regex.IsMatch(request.ProfileAccentColor ?? "", "^#[0-9A-Fa-f]{6}$") ||
            !Regex.IsMatch(request.AvatarBackgroundColor ?? "", "^#[0-9A-Fa-f]{6}$") ||
            !visibilities.All(ProfileVisibility.IsValid) || !genresValid)
            return BadRequest(new { message = "Revise as opções de aparência, gêneros e privacidade." });

        var result = await preferences.UpdateAsync(viewer, request);
        if (result == null) return NotFound();
        if (!result.IsPrivate)
            await social.ProcessPublicProfileAsync(viewer);
        return Ok(result);
    }

    [HttpPatch("api/users/me/preferences/appearance")]
    public async Task<IActionResult> UpdateAppearanceAsync([FromBody] UserAppearanceRequestDto request)
    {
        if (ViewerId is not Guid viewer) return Unauthorized();
        string[] themes = ["classic", "dark", "cinema", "retro", "pop", "contrast"];
        string[] scales = ["small", "normal", "large", "xlarge"];
        if ((request.ThemeKey == null && request.FontScale == null) ||
            (request.ThemeKey != null && !themes.Contains(request.ThemeKey)) ||
            (request.FontScale != null && !scales.Contains(request.FontScale)))
            return BadRequest(new { message = "Escolha um tema ou tamanho de texto válido." });
        var result = await preferences.UpdateAppearanceAsync(viewer, request);
        return result == null ? NotFound() : Ok(result);
    }
}
