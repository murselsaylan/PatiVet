using Microsoft.AspNetCore.Mvc.Rendering;

namespace PatiVet.Models.Enums;

/// <summary>
/// <see cref="DayOfWeek"/> değerleri için Türkçe gün adları ve Pazartesi ile başlayan hafta sıralaması.
/// </summary>
public static class TurkishDays
{
    public static readonly DayOfWeek[] Week =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string Name(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };

    /// <summary>Pazartesi = 0 … Pazar = 6 sıralama anahtarı.</summary>
    public static int SortKey(DayOfWeek day) => ((int)day + 6) % 7;

    public static SelectList ToSelectList(DayOfWeek? selected = null) =>
        new(Week.Select(d => new { Value = d.ToString(), Text = Name(d) }), "Value", "Text", selected?.ToString());
}
