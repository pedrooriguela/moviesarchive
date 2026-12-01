using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MoviesArchive.Domain.Dtos;
using MoviesArchive.Domain.Interfaces;

namespace MoviesArchive.Api.Controllers;

[ApiController]
public sealed class SupportController(IUserRepository users, IEmailService emailService, ILogger<SupportController> logger) : ControllerBase
{
    [HttpPost("api/support/messages")]
    [EnableRateLimiting("support-message")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SendMessageAsync([FromBody] SupportMessageRequestDto request)
    {
        var administrators = await users.SearchAsync(null, onlyAdmins: true, limit: 100);
        if (administrators.Count == 0)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "O canal de suporte está indisponível no momento. Tente novamente mais tarde." });

        var body = $"Mensagem enviada pelo formulário de suporte do Movies Archive.\n\n" +
                   $"Nome para contato: {request.Name.Trim()}\n" +
                   $"E-mail para resposta: {request.Email.Trim()}\n\n" +
                   $"Descrição do problema:\n{request.Description.Trim()}";
        var sent = 0;
        foreach (var administrator in administrators)
        {
            try
            {
                await emailService.SendAsync(administrator.Email, "Solicitação de suporte — Movies Archive", body);
                sent++;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Falha ao encaminhar mensagem de suporte ao administrador {AdminId}.", administrator.Id);
            }
        }

        if (sent == 0)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "Não foi possível enviar sua mensagem agora. Tente novamente mais tarde." });

        return NoContent();
    }
}
