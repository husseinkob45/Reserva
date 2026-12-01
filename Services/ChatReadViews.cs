using System.Globalization;
using System.Text.RegularExpressions;
using DevicesApp.Models;

namespace DevicesApp.Services;

public static class ChatReadViews
{
    public static readonly string[] Names = ["none", "deviceAvailability", "clients", "phoneNumbers", "activeReservations", "dashboard"];

    // Deliberately narrow fast path: filtered, multi-intent and conversational requests still go to Gemini.
    public static string? Match(string message)
    {
        var text = Regex.Replace(message.Trim().ToLowerInvariant().TrimEnd('.', '?', '!'), @"\s+", " ");
        return text switch
        {
            "show me all devices and their availability" or "show me all devices" or "list all devices" or "show device availability" => "deviceAvailability",
            "show me the client list" or "show me all clients" or "list all clients" => "clients",
            "show me all phone numbers" or "show phone-number reservation status" or "list all phone numbers" => "phoneNumbers",
            "show me the active reservations" or "show active reservations" or "list active reservations" => "activeReservations",
            "give me a summary of the dashboard" or "show dashboard statistics" or "dashboard summary" => "dashboard",
            _ => null
        };
    }

    public static IReadOnlyList<DeviceAvailability> GetDeviceAvailability(
        IReadOnlyCollection<Device> devices, IReadOnlyCollection<PhoneNumber> phones, IReadOnlyCollection<Reservation> reservations)
    {
        // Count reserved phone numbers, not reservation rows: duplicate active rows cannot inflate utilization.
        var reserved = reservations.Where(r => r.EED is null).Select(r => r.PhoneNumberId).ToHashSet();
        var byDevice = phones.GroupBy(p => p.DeviceId).ToDictionary(g => g.Key, g => g.ToList());
        return devices.OrderBy(d => d.Name).ThenBy(d => d.Id).Select(d =>
        {
            var numbers = byDevice.GetValueOrDefault(d.Id) ?? [];
            var occupied = numbers.Count(p => reserved.Contains(p.Id));
            var available = numbers.Count - occupied;
            return new DeviceAvailability(d.Id, d.Name, numbers.Count, occupied, available,
                numbers.Count == 0 ? "No phone numbers" : available > 0 ? "Available" : "Fully reserved");
        }).ToList();
    }

    public static ChatStructuredResponse Build(string view, IReadOnlyCollection<Device> devices,
        IReadOnlyCollection<Client> clients, IReadOnlyCollection<PhoneNumber> phones, IReadOnlyCollection<Reservation> reservations)
    {
        var active = reservations.Where(r => r.EED is null).OrderByDescending(r => r.BED).ThenBy(r => r.Id).ToList();
        var reserved = active.Select(r => r.PhoneNumberId).ToHashSet();
        var deviceNames = devices.ToDictionary(d => d.Id, d => d.Name);
        var clientNames = clients.ToDictionary(c => c.Id, c => c.Name);
        var phoneById = phones.ToDictionary(p => p.Id);
        ChatResponseBlock table;
        switch (view)
        {
            case "deviceAvailability":
                var rows = GetDeviceAvailability(devices, phones, reservations);
                table = Table("Device availability", ["Device", "Total numbers", "Reserved", "Available", "Availability"],
                    rows.Select(d => (IReadOnlyList<string>)[d.Name, Number(d.TotalNumbers), Number(d.ReservedNumbers), Number(d.AvailableNumbers), d.Status]).ToList(), "No devices have been registered.");
                return Result(view, "Availability is based on phone numbers with no active reservation. A device remains available when at least one number is free.",
                    new ChatResponseBlock { Type = "summary", Items = [new("Devices", rows.Count), new("Available numbers", rows.Sum(d => d.AvailableNumbers)), new("Reserved numbers", rows.Sum(d => d.ReservedNumbers))] }, table);
            case "clients":
                table = Table("Clients", ["Client ID", "Name", "Type"], clients.OrderBy(c => c.Name).ThenBy(c => c.Id)
                    .Select(c => (IReadOnlyList<string>)[Number(c.Id), c.Name, c.Type.ToString()]).ToList(), "No clients have been registered.");
                return Result(view, "Client records from Reserva.", table);
            case "phoneNumbers":
                table = Table("Phone-number reservation status", ["Phone number", "Device", "Status"], phones.OrderBy(p => p.Number).ThenBy(p => p.Id)
                    .Select(p => (IReadOnlyList<string>)[p.Number, deviceNames.GetValueOrDefault(p.DeviceId) ?? $"Unknown device (#{p.DeviceId})", reserved.Contains(p.Id) ? "Reserved" : "Available"]).ToList(), "No phone numbers have been registered.");
                return Result(view, "A number is reserved when it has a reservation with no end date.", table);
            case "activeReservations":
                table = Table("Active reservations", ["Reservation", "Client", "Phone number", "Device", "Start date"], active.Select(r =>
                {
                    var phone = phoneById.GetValueOrDefault(r.PhoneNumberId);
                    return (IReadOnlyList<string>)[Number(r.Id), clientNames.GetValueOrDefault(r.ClientId) ?? $"Unknown client (#{r.ClientId})",
                        phone?.Number ?? $"Unknown number (#{r.PhoneNumberId})", phone is null ? "Unknown device" : deviceNames.GetValueOrDefault(phone.DeviceId) ?? $"Unknown device (#{phone.DeviceId})", r.BED.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)];
                }).ToList(), "There are no active reservations.");
                return Result(view, "Active reservations have no end date, matching Reserva's dashboard definition.",
                    new ChatResponseBlock { Type = "summary", Items = [new("Active reservations", active.Count)] }, table);
            case "dashboard":
                return Result(view, "Current workspace totals, using the same active-reservation definition as the dashboard.",
                    new ChatResponseBlock { Type = "summary", Title = "Dashboard statistics", Items = [new("Devices", devices.Count), new("Clients", clients.Count), new("Phone numbers", phones.Count), new("Active reservations", active.Count)] });
            default:
                throw new ArgumentOutOfRangeException(nameof(view));
        }
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static ChatResponseBlock Table(string title, IReadOnlyList<string> headings, IReadOnlyList<IReadOnlyList<string>> rows, string empty) =>
        new() { Type = "table", Title = title, Headings = headings, Rows = rows, EmptyMessage = empty };
    private static ChatStructuredResponse Result(string view, string text, params ChatResponseBlock[] blocks) => new()
    {
        Type = view == "dashboard" ? "summary" : "table",
        Response = text,
        Blocks = [new ChatResponseBlock { Type = "text", Text = text }, .. blocks]
    };
}
