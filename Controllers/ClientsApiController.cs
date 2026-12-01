using DevicesApp.Data;
using DevicesApp.Models;
using DevicesApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace DevicesApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClientsApiController : ControllerBase
{
    // GET /api/clientsapi/GetAllClients
    [HttpGet("GetAllClients")]
    public IActionResult GetAllClients()
    {
        var clients = ClientStore.GetAll();
        return Ok(clients);
    }
    
    // GET /api/clientsapi/GetFilteredClients?name=xxx&type=0
    [HttpGet("GetFilteredClients")]
    public IActionResult GetFilteredClients(
        [FromQuery] string? name,
        [FromQuery] int? type)
    {
        var all = ClientStore.GetAll();

        if (string.IsNullOrWhiteSpace(name) && !type.HasValue)
        {
            return Ok(all);
        }

        var lowerName = (name ?? "").ToLower();

        var filtered = all.Where(c =>
            (string.IsNullOrWhiteSpace(name) || c.Name.ToLower().Contains(lowerName)) &&
            (!type.HasValue || (int)c.Type == type.Value)
        );

        return Ok(filtered);
    }

    // POST /api/clientsapi/AddClient
    [HttpPost("AddClient")]
    public IActionResult AddClient([FromBody] ClientInput client)
    {
        var validationError = ValidateClient(client, out var name, out var type, out var birthDate);
        if (validationError is not null)
        {
            return BadRequest(new { message = validationError });
        }

        var created = ClientStore.Add(name, type, birthDate);
        return Ok(new
        {
            created.Id,
            created.Name,
            created.Type,
            created.BirthDate,
            message = "Client added successfully."
        });
    }

    // PUT /api/clientsapi/UpdateClient/5
    [HttpPut("UpdateClient/{id:int}")]
    public IActionResult UpdateClient(int id, [FromBody] ClientInput client)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "A valid client ID is required." });
        }

        var validationError = ValidateClient(client, out var name, out var type, out var birthDate);
        if (validationError is not null)
        {
            return BadRequest(new { message = validationError });
        }

        var success = ClientStore.Update(id, name, type, birthDate);

        if (!success)
        {
            return NotFound(new { message = "Client not found." });
        }

        return Ok(new
        {
            id,
            name,
            type,
            birthDate,
            message = "Client updated successfully."
        });
    }

    // GET /api/clientsapi/GetActiveReservations/5
    [HttpGet("GetActiveReservations/{clientId:int}")]
    public IActionResult GetActiveReservations(int clientId)
    {
        var all = ReservationStore.GetAll();
        var active = all.Where(r => r.ClientId == clientId && r.EED == null).ToList();
        return Ok(active);
    }

    // POST /api/clientsapi/ReservePhone
    [HttpPost("ReservePhone")]
    public IActionResult ReservePhone([FromBody] Reservation reservation)
    {
        if (reservation == null || reservation.ClientId <= 0 || reservation.PhoneNumberId <= 0)
        {
            return BadRequest(new { message = "Client and Phone Number are required." });
        }

        if (ClientStore.GetById(reservation.ClientId) is null)
        {
            return BadRequest(new { message = "The selected client does not exist." });
        }

        if (PhoneNumberStore.GetById(reservation.PhoneNumberId) is null)
        {
            return BadRequest(new { message = "The selected phone number does not exist." });
        }

        // Check if the phone is already actively reserved
        var all = ReservationStore.GetAll();
        var activeForThisPhone = all.FirstOrDefault(r =>
            r.PhoneNumberId == reservation.PhoneNumberId && r.EED == null);

        if (activeForThisPhone != null)
        {
            return BadRequest(new { message = "This phone number is already reserved." });
        }

        // Default BED to today if not provided
        var bed = reservation.BED == default ? DateTime.Today : reservation.BED;

        var created = ReservationStore.Add(reservation.ClientId, reservation.PhoneNumberId, bed);
        return Ok(new
        {
            created.Id,
            created.ClientId,
            created.PhoneNumberId,
            created.BED,
            created.EED,
            message = "Phone number reserved successfully."
        });
    }

    // PUT /api/clientsapi/UnreservePhone/5
    [HttpPut("UnreservePhone/{id:int}")]
    public IActionResult UnreservePhone(int id)
    {
        var success = ReservationStore.End(id, DateTime.Today);

        if (!success)
        {
            return NotFound(new { message = "Reservation not found or already ended." });
        }

        return Ok(new { id = id, message = "Unreserved successfully." });
    }

    // DELETE /api/clientsapi/DeleteClient/5
    [HttpDelete("DeleteClient/{id:int}")]
    public IActionResult DeleteClient(int id)
    {
        if (id <= 0 || ClientStore.GetById(id) is null)
        {
            return NotFound(new { message = "Client not found." });
        }

        // 1. Find all ACTIVE reservations for this client and end them
        var allReservations = ReservationStore.GetAll();
        var activeForClient = allReservations.Where(r => r.ClientId == id && r.EED == null).ToList();
        
        foreach (var reservation in activeForClient)
        {
            ReservationStore.End(reservation.Id, DateTime.Today);
        }

        // 2. Delete the client
        var success = ClientStore.Delete(id);
        if (!success)
        {
            return NotFound(new { message = "Client not found." });
        }
        
        return Ok(new { message = "Client deleted and their active reservations were ended." });
    }

    private static string? ValidateClient(
        ClientInput? client,
        out string name,
        out ClientType type,
        out DateTime? birthDate)
    {
        name = client?.Name?.Trim() ?? string.Empty;
        type = default;
        birthDate = null;

        if (client is null || string.IsNullOrWhiteSpace(name))
        {
            return "Client name is required.";
        }

        if (name.Length > 100)
        {
            return "Client name must be 100 characters or fewer.";
        }

        if (!client.Type.HasValue)
        {
            return "Client type is required.";
        }

        type = client.Type.Value;
        if (!Enum.IsDefined(typeof(ClientType), type))
        {
            return "Select a valid client type.";
        }

        if (type != ClientType.Individual)
        {
            return null;
        }

        if (!client.BirthDate.HasValue)
        {
            return "Birth date is required for individual clients.";
        }

        if (client.BirthDate.Value.Date >= DateTime.Today.AddYears(-18))
        {
            return "Individual clients must be older than 18.";
        }

        birthDate = client.BirthDate.Value.Date;
        return null;
    }
}