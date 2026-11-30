namespace MoviesArchive.Domain.Models.Social;

// BlockerId bloqueou BlockedId (tabela "UserBlocks"). O bloqueio vale para os dois lados:
// nenhum dos dois vê o perfil, as avaliações e as respostas do outro, nem pode segui-lo ou interagir.
public class UserBlock
{
    public UserBlock(Guid blockerId, Guid blockedId)
    {
        BlockerId = blockerId;
        BlockedId = blockedId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid BlockerId { get; set; }
    public Guid BlockedId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
