using DevicesApp.Data;
using DevicesApp.Models;
using DevicesApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace DevicesApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DevicesApiController : ControllerBase
{
    // GET /api/devicesapi/GetAllDevices
    [HttpGet("GetAllDevices")]
    public IActionResult GetAllDevices()
    {
        var devices = DeviceStore.GetAll();
        return Ok(devices);
    }

    // GET /api/devicesapi/GetFilteredDevices?term=xxx
    [HttpGet("GetFilteredDevices")]
    public IActionResult GetFilteredDevices([FromQuery] string? term)
    {
        var all = DeviceStore.GetAll();

        if (string.IsNullOrWhiteSpace(term))
        {
            return Ok(all);
        }

        var lower = term.ToLower();

        var filtered = DeviceFilterService.ApplyFilters(
            all,
            d => d.Name.ToLower().Contains(lower),
            d => d.Id > 0
        );

        return Ok(filtered);
    }

    // POST /api/devicesapi/AddDevice
    [HttpPost("AddDevice")]
    public IActionResult AddDevice([FromBody] Device device)
    {
        var validationError = ValidateDevice(device, out var name);
        if (validationError is not null)
        {
            return BadRequest(new { message = validationError });
        }

        var created = DeviceStore.Add(name);
        return Ok(new { created.Id, created.Name, message = "Device added successfully." });
    }

    // PUT /api/devicesapi/UpdateDevice/5
    [HttpPut("UpdateDevice/{id:int}")]
    public IActionResult UpdateDevice(int id, [FromBody] Device device)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "A valid device ID is required." });
        }

        var validationError = ValidateDevice(device, out var name);
        if (validationError is not null)
        {
            return BadRequest(new { message = validationError });
        }

        var success = DeviceStore.Update(id, name);

        if (!success)
        {
            return NotFound(new { message = "Device not found." });
        }

        return Ok(new { id, name, message = "Device updated successfully." });
    }

    // DELETE /api/devicesapi/DeleteDevice/5
    [HttpDelete("DeleteDevice/{id:int}")]
    public IActionResult DeleteDevice(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "A valid device ID is required." });
        }

        // Check if any phone number is using this device
        var phones = PhoneNumberStore.GetAll();
        if (phones.Any(p => p.DeviceId == id))
        {
            return BadRequest(new { message = "Cannot delete this device because it is assigned to a phone number." });
        }

        var success = DeviceStore.Delete(id);
        if (!success)
        {
            return NotFound(new { message = "Device not found." });
        }

        return Ok(new { message = "Device deleted." });
    }

    private static string? ValidateDevice(Device? device, out string name)
    {
        name = device?.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Device name is required.";
        }

        return name.Length > 100
            ? "Device name must be 100 characters or fewer."
            : null;
    }
}