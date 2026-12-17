using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;

namespace PatiVet.Services;

/// <summary><see cref="IPetQueryService"/> uygulaması.</summary>
public class PetQueryService : IPetQueryService
{
    private static readonly StringComparer PetNameComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly ApplicationDbContext _db;

    public PetQueryService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Pet>> FindByNameForOwnerAsync(string name, string ownerId, CancellationToken ct = default)
    {
        var pets = await _db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Id)
            .ToListAsync(ct);

        // SQLite büyük/küçük harf karşılaştırmasını yalnızca ASCII için yaptığından ad filtresi bellekte uygulanır.
        var text = name.Trim();
        return pets.Where(p => PetNameComparer.Equals(p.Name.Trim(), text)).ToList();
    }
}
