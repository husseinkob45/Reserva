namespace DevicesApp.Models;

public class Reservation
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int PhoneNumberId { get; set; }
    public DateTime BED { get; set; }       // Begin Effective Date
    public DateTime? EED { get; set; }      // End Effective Date (nullable)
}