using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using PatiVet.Models.Dtos;
using PatiVet.Models.Entities;
using PatiVet.Services;

namespace PatiVet.Mcp;

/// <summary>
/// Yapay zekâ asistanlarına açılan MCP araçları. İş kuralları MVC ve REST API ile ortak servis katmanındadır;
/// kullanıcı kimliği araç parametresi olarak alınmaz, her zaman doğrulanmış erişim anahtarından okunur.
/// </summary>
[McpServerToolType]
public sealed class PatiVetTools
{
    private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd.MM.yyyy" };
    private static readonly string[] TimeFormats = { "HH:mm", "H:mm" };

    private readonly IAppointmentService _appointments;
    private readonly IVeterinarianQueryService _veterinarians;
    private readonly IVaccinationService _vaccinations;
    private readonly IPetQueryService _pets;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PatiVetTools(
        IAppointmentService appointments,
        IVeterinarianQueryService veterinarians,
        IVaccinationService vaccinations,
        IPetQueryService pets,
        IHttpContextAccessor httpContextAccessor)
    {
        _appointments = appointments;
        _veterinarians = veterinarians;
        _vaccinations = vaccinations;
        _pets = pets;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "hizmetleri_listele", Title = "Hizmetleri listele", ReadOnly = true, OpenWorld = false)]
    [Description("Randevu alınabilecek klinik hizmetlerini kimlik (id), süre (dakika) ve ücret (TL) bilgisiyle listeler. " +
                 "Diğer araçların istediği hizmetId değeri buradan alınır.")]
    public async Task<List<ServiceDto>> ListServicesAsync(CancellationToken cancellationToken)
    {
        var services = await _appointments.GetBookableServicesAsync(cancellationToken);
        return services.Select(ServiceDto.From).ToList();
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun saatler", ReadOnly = true, OpenWorld = false)]
    [Description("Bir hizmet için verilen tarihte müsait olan veteriner hekimleri ve randevu alınabilecek başlangıç " +
                 "saatlerini döndürür. Hekim listesi boşsa o gün uygun saat yoktur.")]
    public async Task<ServiceAvailabilityDto> GetAvailableSlotsAsync(
        [Description("Hizmetin kimliği (hizmetleri_listele aracından alınır).")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-21).")] string tarih,
        CancellationToken cancellationToken)
    {
        if (!TryParseDate(tarih, out var date))
            throw new McpException("Tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-21).");
        if (date < DateOnly.FromDateTime(DateTime.Today))
            throw new McpException("Geçmiş bir tarih için müsaitlik sorgulanamaz.");

        var availability = await _veterinarians.GetAvailabilityAsync(hizmetId, date, cancellationToken)
            ?? throw new McpException("Hizmet bulunamadı veya şu anda aktif değil. Geçerli kimlikler için hizmetleri_listele aracını kullanın.");

        return ServiceAvailabilityDto.From(availability);
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true, OpenWorld = false)]
    [Description("Oturumdaki üyenin kendi evcil hayvanının aşı geçmişini ve sıradaki dozlarını döndürür. " +
                 "daysRemaining negatifse doz gecikmiştir. Aynı adda birden fazla hayvan varsa hepsi listelenir.")]
    public async Task<List<VaccinationScheduleDto>> GetVaccinationScheduleAsync(
        [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi,
        CancellationToken cancellationToken)
    {
        var ownerId = GetCurrentUserId();
        var pets = await FindPetsAsync(hayvanAdi, ownerId, cancellationToken);
        if (pets.Count == 0)
            throw new McpException(PetNotFoundMessage(hayvanAdi));

        var schedules = new List<VaccinationScheduleDto>();
        foreach (var pet in pets)
        {
            var schedule = await _vaccinations.GetScheduleForOwnerAsync(pet.Id, ownerId, cancellationToken);
            if (schedule is not null)
                schedules.Add(VaccinationScheduleDto.From(schedule));
        }

        return schedules;
    }

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur", ReadOnly = false, Destructive = false,
        Idempotent = false, OpenWorld = false)]
    [Description("Oturumdaki üyenin kendi evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur; randevu klinik onayından " +
                 "sonra kesinleşir. Çakışma varsa kayıt yapılmaz, nedeni (message) ve aynı gün için boş saatler (suggestedSlots) döner. " +
                 "Çağırmadan önce hayvan, hizmet, hekim, tarih ve saati kullanıcıya onaylatın.")]
    public async Task<AppointmentToolResultDto> CreateAppointmentAsync(
        [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi,
        [Description("Hizmetin kimliği (hizmetleri_listele aracından alınır).")] int hizmetId,
        [Description("Veteriner hekimin kimliği (uygun_saatler aracından alınır).")] int veterinerId,
        [Description("Randevu tarihi, yyyy-MM-dd biçiminde (ör. 2026-12-21).")] string tarih,
        [Description("Başlangıç saati, HH:mm biçiminde (ör. 14:30).")] string saat,
        [Description("Hekime iletilecek isteğe bağlı not (en fazla 500 karakter).")] string? notlar = null,
        [Description("Yalnızca aynı adda birden fazla hayvan varsa gereklidir: hayvanın kimliği.")] int? hayvanId = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseDate(tarih, out var date))
            return AppointmentToolResultDto.Failed("Tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-21).");
        if (!TimeOnly.TryParseExact(saat?.Trim(), TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var startTime))
            return AppointmentToolResultDto.Failed("Saat HH:mm biçiminde olmalıdır (ör. 14:30).");

        var ownerId = GetCurrentUserId();
        var pets = await FindPetsAsync(hayvanAdi, ownerId, cancellationToken);
        if (hayvanId is int petId)
            pets = pets.Where(p => p.Id == petId).ToList();

        if (pets.Count == 0)
            return AppointmentToolResultDto.Failed(PetNotFoundMessage(hayvanAdi));
        if (pets.Count > 1)
        {
            var options = string.Join(", ", pets.Select(p => $"{p.Id} ({p.Species}, {p.Breed})"));
            return AppointmentToolResultDto.Failed(
                $"Bu adda birden fazla evcil hayvanınız var. hayvanId parametresiyle birini seçin: {options}.");
        }

        var result = await _appointments.CreateAsync(new AppointmentRequest(
            OwnerId: ownerId,
            PetId: pets[0].Id,
            ClinicServiceId: hizmetId,
            VeterinarianId: veterinerId,
            Date: date,
            StartTime: startTime,
            OwnerNotes: notlar), cancellationToken);

        if (!result.Succeeded)
        {
            return AppointmentToolResultDto.Failed(
                result.ErrorMessage ?? "Randevu oluşturulamadı.",
                result.SuggestedSlots.Select(s => s.ToString("HH:mm", CultureInfo.InvariantCulture)).ToList());
        }

        // Yanıtta hayvan, hizmet ve hekim adları da yer alsın diye kayıt ilişkileriyle yeniden okunur.
        var created = await _appointments.GetForOwnerAsync(result.Appointment!.Id, ownerId, cancellationToken)
                      ?? result.Appointment;
        return AppointmentToolResultDto.Created(AppointmentDto.From(created));
    }

    private string GetCurrentUserId() =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new McpException("Bu işlem için oturum açmalısınız.");

    private async Task<List<Pet>> FindPetsAsync(string? name, string ownerId, CancellationToken ct) =>
        string.IsNullOrWhiteSpace(name)
            ? new List<Pet>()
            : await _pets.FindByNameForOwnerAsync(name, ownerId, ct);

    private static string PetNotFoundMessage(string? name) =>
        $"'{name?.Trim()}' adında size ait bir evcil hayvan bulunamadı.";

    private static bool TryParseDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text?.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
