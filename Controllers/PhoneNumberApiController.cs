using DevicesApp.Data;
using DevicesApp.Models;
using Microsoft.AspNetCore.Mvc;
using NumberParseException = PhoneNumbers.NumberParseException;
using PhoneNumberType = PhoneNumbers.PhoneNumberType;
using PhoneNumberUtil = PhoneNumbers.PhoneNumberUtil;

namespace DevicesApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PhoneNumbersApiController : ControllerBase
{
    // GET /api/phonenumbersapi/GetAllPhoneNumbers
    [HttpGet("GetAllPhoneNumbers")]
    public IActionResult GetAllPhoneNumbers()
    {
        var list = PhoneNumberStore.GetAll();
        return Ok(list);
    }

    // GET /api/phonenumbersapi/GetFilteredPhoneNumbers?number=xxx&deviceId=1
    [HttpGet("GetFilteredPhoneNumbers")]
    public IActionResult GetFilteredPhoneNumbers(
        [FromQuery] string? number,
        [FromQuery] int? deviceId)
    {
        var all = PhoneNumberStore.GetAll();

        if (string.IsNullOrWhiteSpace(number) && !deviceId.HasValue)
        {
            return Ok(all);
        }

        var lower = (number ?? "").ToLower();

        var filtered = all.Where(p =>
            (string.IsNullOrWhiteSpace(number) || p.Number.ToLower().Contains(lower)) &&
            (!deviceId.HasValue || p.DeviceId == deviceId.Value)
        );

        return Ok(filtered);
    }

    // POST /api/phonenumbersapi/AddPhoneNumber
    [HttpPost("AddPhoneNumber")]
    public IActionResult AddPhoneNumber([FromBody] PhoneNumber phone)
    {
        var validationError = ValidatePhoneNumber(phone, out var number);
        if (validationError is not null)
        {
            return BadRequest(new { message = validationError });
        }

        if (DeviceStore.GetById(phone.DeviceId) is null)
        {
            return BadRequest(new { message = "Select an existing device." });
        }

        var created = PhoneNumberStore.Add(number, phone.DeviceId);
        return Ok(new
        {
            created.Id,
            created.Number,
            created.DeviceId,
            message = "Phone number added successfully."
        });
    }

    // PUT /api/phonenumbersapi/UpdatePhoneNumber/5
    [HttpPut("UpdatePhoneNumber/{id:int}")]
    public IActionResult UpdatePhoneNumber(int id, [FromBody] PhoneNumber phone)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "A valid phone number ID is required." });
        }

        var validationError = ValidatePhoneNumber(phone, out var number);
        if (validationError is not null)
        {
            return BadRequest(new { message = validationError });
        }

        if (DeviceStore.GetById(phone.DeviceId) is null)
        {
            return BadRequest(new { message = "Select an existing device." });
        }

        var success = PhoneNumberStore.Update(id, number, phone.DeviceId);

        if (!success)
        {
            return NotFound(new { message = "Phone number not found." });
        }

        return Ok(new
        {
            id,
            number,
            deviceId = phone.DeviceId,
            message = "Phone number updated successfully."
        });
    }

    // DELETE /api/phonenumbersapi/DeletePhoneNumber/5
    [HttpDelete("DeletePhoneNumber/{id:int}")]
    public IActionResult DeletePhoneNumber(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "A valid phone number ID is required." });
        }

        var result = PhoneNumberStore.Delete(id);
        if (result == PhoneNumberDeleteResult.ActiveReservation)
        {
            return BadRequest(new { message = "Cannot delete this phone number because it is currently reserved by a client." });
        }

        if (result == PhoneNumberDeleteResult.NotFound)
        {
            return NotFound(new { message = "Phone number not found." });
        }

        return Ok(new { message = "Phone number and its reservation history were deleted." });
    }

    private static string? ValidatePhoneNumber(PhoneNumber? phone, out string number)
    {
        if (phone is null)
        {
            number = string.Empty;
            return "Phone number is required.";
        }

        number = phone.Number?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(number))
        {
            return "Phone number is required.";
        }

        if (number.Length != 8 || number.Any(character => character < '0' || character > '9'))
        {
            return "Enter an 8-digit Lebanese phone number.";
        }

        var phoneNumberUtil = PhoneNumberUtil.GetInstance();
        try
        {
            var parsedNumber = phoneNumberUtil.Parse(number, "LB");
            if (!phoneNumberUtil.IsValidNumber(parsedNumber) ||
                phoneNumberUtil.GetRegionCodeForNumber(parsedNumber) != "LB")
            {
                return "Enter a valid Lebanese phone number.";
            }

            if (phoneNumberUtil.GetNumberType(parsedNumber) != PhoneNumberType.MOBILE)
            {
                return "Please enter a valid Lebanese mobile number (not a fixed-line).";
            }
        }
        catch (NumberParseException)
        {
            return "Enter a valid Lebanese phone number.";
        }

        return phone.DeviceId <= 0
            ? "Device must be selected."
            : null;
    }
}