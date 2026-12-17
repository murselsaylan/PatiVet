namespace PatiVet.Models.Dtos;

/// <summary>
/// randevu_olustur MCP aracının sonucu. Çakışmada <see cref="Message"/> nedeni açıklar,
/// <see cref="SuggestedSlots"/> aynı gün ve hekim için boş başlangıç saatlerini (HH:mm) içerir.
/// </summary>
public sealed record AppointmentToolResultDto(
    bool Success,
    string Message,
    IReadOnlyList<string> SuggestedSlots,
    AppointmentDto? Appointment)
{
    public static AppointmentToolResultDto Created(AppointmentDto appointment) => new(
        true,
        $"Randevu oluşturuldu ve onay bekliyor (durum: {appointment.Status}).",
        Array.Empty<string>(),
        appointment);

    public static AppointmentToolResultDto Failed(string message, IReadOnlyList<string>? suggestedSlots = null) => new(
        false,
        message,
        suggestedSlots ?? Array.Empty<string>(),
        null);
}
