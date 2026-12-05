namespace Kcetas.Auth.Contracts;

// Diğer modüllerin kullanıcılar hakkında sorduğu soru (örn. iş emrini atarken "bu personel var mı?").
public interface IUsers
{
    Task<bool> ExistsAsync(Guid userId, CancellationToken ct);
}
