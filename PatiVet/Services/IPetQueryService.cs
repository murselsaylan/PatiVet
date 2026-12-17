using PatiVet.Models.Entities;

namespace PatiVet.Services;

/// <summary>Üyenin kendi evcil hayvanlarına ilişkin sorgular.</summary>
public interface IPetQueryService
{
    /// <summary>
    /// Üyeye ait, adı verilen metinle (Türkçe kurallarla, büyük/küçük harf duyarsız) aynı olan hayvanlar.
    /// Aynı adda birden fazla hayvan olabileceği için liste döner.
    /// </summary>
    Task<List<Pet>> FindByNameForOwnerAsync(string name, string ownerId, CancellationToken ct = default);
}
