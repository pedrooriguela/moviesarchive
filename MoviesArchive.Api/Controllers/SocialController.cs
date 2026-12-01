using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoviesArchive.Domain.Exceptions;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Social.Dtos;

namespace MoviesArchive.Api.Controllers;

// Comunidade: busca de pessoas, perfis, seguir, pedidos para seguir, bloqueio e privacidade.
// Erros de regra: 404, 403 ou 409 com { code, message }.
[ApiController]
[Authorize]
public class SocialController : Controller
{
    private readonly ISocialService _socialService;

    public SocialController(
        ISocialService socialService)
    {
        _socialService = socialService;
    }

    // ---- busca e perfis

    [HttpGet("api/users/search")]
    public Task<IActionResult> SearchAsync([FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        RunAsync(viewerId => _socialService.SearchAsync(viewerId, q, page, pageSize));

    [HttpGet("api/community/reviews")]
    public Task<IActionResult> GetCommunityReviewsAsync([FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        RunAsync(viewerId => _socialService.GetCommunityReviewsAsync(viewerId, page, pageSize));

    [HttpGet("api/community/lists")]
    public Task<IActionResult> GetCommunityListsAsync([FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        RunAsync(viewerId => _socialService.GetCommunityListsAsync(viewerId, page, pageSize));

    [HttpGet("api/users/{userId:guid}/profile")]
    public Task<IActionResult> GetProfileAsync([FromRoute] Guid userId) =>
        RunAsync(viewerId => _socialService.GetProfileAsync(viewerId, userId));

    [HttpGet("api/users/{userId:guid}/reviews")]
    public Task<IActionResult> GetReviewsAsync([FromRoute] Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        RunAsync(viewerId => _socialService.GetReviewsAsync(viewerId, userId, page, pageSize));

    [HttpGet("api/users/{userId:guid}/activity")]
    public Task<IActionResult> GetActivityAsync([FromRoute] Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        RunAsync(viewerId => _socialService.GetActivityAsync(viewerId, userId, page, pageSize));

    [HttpGet("api/users/{userId:guid}/followers")]
    public Task<IActionResult> GetFollowersAsync([FromRoute] Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        RunAsync(viewerId => _socialService.GetFollowersAsync(viewerId, userId, page, pageSize));

    [HttpGet("api/users/{userId:guid}/following")]
    public Task<IActionResult> GetFollowingAsync([FromRoute] Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        RunAsync(viewerId => _socialService.GetFollowingAsync(viewerId, userId, page, pageSize));

    // ---- seguir

    // Perfil público: passa a seguir. Perfil privado: envia o pedido.
    [HttpPut("api/users/{userId:guid}/follow")]
    public Task<IActionResult> FollowAsync([FromRoute] Guid userId) =>
        RunAsync(viewerId => _socialService.FollowAsync(viewerId, userId));

    // Deixa de seguir ou cancela o pedido
    [HttpDelete("api/users/{userId:guid}/follow")]
    public Task<IActionResult> UnfollowAsync([FromRoute] Guid userId) =>
        RunAsync(viewerId => _socialService.UnfollowAsync(viewerId, userId));

    [HttpDelete("api/users/me/followers/{followerId:guid}")]
    public Task<IActionResult> RemoveFollowerAsync([FromRoute] Guid followerId) =>
        RunAsync(viewerId => _socialService.RemoveFollowerAsync(viewerId, followerId));

    [HttpGet("api/users/me/follow-requests")]
    public Task<IActionResult> GetFollowRequestsAsync([FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        RunAsync(viewerId => _socialService.GetFollowRequestsAsync(viewerId, page, pageSize));

    [HttpPost("api/users/me/follow-requests/{followerId:guid}/accept")]
    public Task<IActionResult> AcceptFollowRequestAsync([FromRoute] Guid followerId) =>
        RunAsync(viewerId => _socialService.AcceptFollowRequestAsync(viewerId, followerId));

    [HttpPost("api/users/me/follow-requests/{followerId:guid}/decline")]
    public Task<IActionResult> DeclineFollowRequestAsync([FromRoute] Guid followerId) =>
        RunAsync(viewerId => _socialService.DeclineFollowRequestAsync(viewerId, followerId));

    // ---- bloqueio

    [HttpPut("api/users/{userId:guid}/block")]
    public Task<IActionResult> BlockAsync([FromRoute] Guid userId) =>
        RunAsync(viewerId => _socialService.BlockAsync(viewerId, userId));

    [HttpDelete("api/users/{userId:guid}/block")]
    public Task<IActionResult> UnblockAsync([FromRoute] Guid userId) =>
        RunAsync(viewerId => _socialService.UnblockAsync(viewerId, userId));

    [HttpGet("api/users/me/blocked")]
    public Task<IActionResult> GetBlockedAsync([FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        RunAsync(viewerId => _socialService.GetBlockedAsync(viewerId, page, pageSize));

    // ---- privacidade

    [HttpPut("api/users/me/privacy")]
    public async Task<IActionResult> SetPrivacyAsync([FromBody] PrivacyRequestDto request)
    {
        var result = await RunAsync(async viewerId =>
        {
            await _socialService.SetPrivacyAsync(viewerId, request.IsPrivate!.Value);
            var profile = await _socialService.GetProfileAsync(viewerId, viewerId);
            return new { isPrivate = profile.IsPrivate };
        });
        return result;
    }

    private async Task<IActionResult> RunAsync<T>(Func<Guid, Task<T>> action)
    {
        var viewerId = GetAuthenticatedUserId();
        if (viewerId == null)
            return Unauthorized();

        try
        {
            return Ok(await action(viewerId.Value));
        }
        catch (SocialException ex)
        {
            var body = new { code = ex.Code, message = ex.Message };
            return ex.Kind switch
            {
                SocialErrorKind.NotFound => NotFound(body),
                SocialErrorKind.Forbidden => StatusCode(StatusCodes.Status403Forbidden, body),
                _ => Conflict(body),
            };
        }
    }

    private Guid? GetAuthenticatedUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}
