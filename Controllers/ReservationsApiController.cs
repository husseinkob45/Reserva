using DevicesApp.Data;
using DevicesApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace DevicesApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservationsApiController : ControllerBase
{
    // GET /api/reservationsapi/GetAllReservations
    [HttpGet("GetAllReservations")]
    public IActionResult GetAllReservations()
    {
        var list = ReservationStore.GetAll();
        return Ok(list);
    }

    // GET /api/reservationsapi/GetFilteredReservations?clientId=1&phoneNumberId=3
    [HttpGet("GetFilteredReservations")]
    public IActionResult GetFilteredReservations(
        [FromQuery] int? clientId,
        [FromQuery] int? phoneNumberId)
    {
        var all = ReservationStore.GetAll();

        if (!clientId.HasValue && !phoneNumberId.HasValue)
        {
            return Ok(all);
        }

        var filtered = all.Where(r =>
            (!clientId.HasValue || r.ClientId == clientId.Value) &&
            (!phoneNumberId.HasValue || r.PhoneNumberId == phoneNumberId.Value)
        );

        return Ok(filtered);
    }

    // POST /api/reservationsapi/AddReservation
    [HttpPost("AddReservation")]
    public IActionResult AddReservation([FromBody] Reservation reservation)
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
            return BadRequest(new
            {
                message = "This phone number is already reserved by another client."
            });
        }

        // BED defaults to today if not provided
        var bed = reservation.BED == default ? DateTime.Today : reservation.BED;

        var created = ReservationStore.Add(
            reservation.ClientId,
            reservation.PhoneNumberId,
            bed
        );
        return Ok(new
        {
            created.Id,
            created.ClientId,
            created.PhoneNumberId,
            created.BED,
            created.EED,
            message = "Reservation added successfully."
        });
    }

    // PUT /api/reservationsapi/EndReservation/5
    [HttpPut("EndReservation/{id:int}")]
    public IActionResult EndReservation(int id, [FromBody] Reservation reservation)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "A valid reservation ID is required." });
        }

        if (reservation == null)
        {
            return BadRequest(new { message = "Invalid reservation data." });
        }

        var existing = ReservationStore.GetById(id);
        if (existing is null || existing.EED is not null)
        {
            return NotFound(new { message = "Reservation not found or already ended." });
        }

        var eed = reservation.EED ?? DateTime.Today;
        if (eed.Date < existing.BED.Date)
        {
            return BadRequest(new { message = "End date cannot be earlier than the begin date." });
        }

        var success = ReservationStore.End(id, eed);

        if (!success)
        {
            return NotFound(new { message = "Reservation not found or already ended." });
        }

        return Ok(new { id, eed, message = "Reservation ended successfully." });
    }
}