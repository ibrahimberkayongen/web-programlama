namespace VetKlinik.Models;

public class KlinikCalismaSaati
{
    public int Id { get; set; }
    public DayOfWeek Gun { get; set; }
    public TimeOnly Acilis { get; set; }
    public TimeOnly Kapanis { get; set; }
    public bool KapaliMi { get; set; }
}
