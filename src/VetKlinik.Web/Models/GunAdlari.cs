using System.Globalization;

namespace VetKlinik.Web.Models;

public static class GunAdlari
{
    // Pazartesiden başlayan sıra
    public static readonly DayOfWeek[] Sirali =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string Turkce(this DayOfWeek gun) =>
        CultureInfo.GetCultureInfo("tr-TR").DateTimeFormat.GetDayName(gun);
}
