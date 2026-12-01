using System.Text.Json;
using System.Globalization;
using System.Text.RegularExpressions;
using DevicesApp.Data;
using DevicesApp.Models;
using DevicesApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevicesApp.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class ChatApiController : ControllerBase
{
    private const string GeminiEndpoint =
        "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";

    private static readonly string[] ActionTypes =
    [
        "none",
        "createClient", "updateClient", "deleteClient",
        "createDevice", "updateDevice", "deleteDevice",
        "createPhoneNumber", "updatePhoneNumber", "deletePhoneNumber",
        "createReservation", "endReservation"
    ];

    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ChatApiController> _logger;

    public ChatApiController(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<ChatApiController> logger)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessage(
        [FromBody] ChatRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { message = "Enter a message to send." });
        }

        var apiKey = _configuration["GeminiSettings:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "The AI assistant is not configured. Contact an administrator." });
        }

        var clients = ClientStore.GetAll();
        var devices = DeviceStore.GetAll();
        var phoneNumbers = PhoneNumberStore.GetAll();
        var reservations = ReservationStore.GetAll();
        var clientNames = clients.ToDictionary(client => client.Id, client => client.Name);
        var deviceNames = devices.ToDictionary(device => device.Id, device => device.Name);
        var phoneNumbersById = phoneNumbers.ToDictionary(phone => phone.Id);

        if (request.PendingAction is not null)
        {
            var pendingResponse = ResumePendingAction(request.PendingAction, request.Message, clients, devices);
            if (pendingResponse is not null)
            {
                return pendingResponse;
            }
        }
        else if (IsExplicitAddRequest(request.Message))
        {
            var addAction = InferPendingAdd(request.Message, []);
            if (addAction is not null)
            {
                ResolveRelatedRecordIds(addAction, clients, devices, phoneNumbers);
                ResolvePendingDevice(addAction, request.Message, devices);
                if (addAction.Type == "createClient")
                {
                    ApplyClientDetails(addAction, request.Message);
                }

                return CreateAddResponse(addAction, devices);
            }
        }

        if (request.PendingAction is null && ChatReadViews.Match(request.Message) is { } readView)
        {
            return Ok(ChatReadViews.Build(readView, devices, clients, phoneNumbers, reservations));
        }

        var availability = ChatReadViews.GetDeviceAvailability(devices, phoneNumbers, reservations);
        var reservedPhoneIds = reservations.Where(r => r.EED is null).Select(r => r.PhoneNumberId).ToHashSet();
        var liveData = JsonSerializer.Serialize(new
        {
            counts = new
            {
                clients = clients.Count,
                devices = devices.Count,
                phoneNumbers = phoneNumbers.Count,
                activeReservations = reservations.Count(reservation => reservation.EED is null)
            },
            clients = clients.Select(client => new
            {
                id = client.Id,
                name = client.Name,
                type = client.Type.ToString()
            }),
            devices = availability.Select(device => new { id = device.Id, name = device.Name, totalNumbers = device.TotalNumbers, reservedNumbers = device.ReservedNumbers, availableNumbers = device.AvailableNumbers, availability = device.Status }),
            phoneNumbers = phoneNumbers.Select(phone => new
            {
                id = phone.Id,
                number = phone.Number,
                deviceId = phone.DeviceId,
                deviceName = deviceNames.GetValueOrDefault(phone.DeviceId),
                status = reservedPhoneIds.Contains(phone.Id) ? "reserved" : "available"
            }),
            reservations = reservations.Select(reservation => new
            {
                id = reservation.Id,
                clientId = reservation.ClientId,
                clientName = clientNames.GetValueOrDefault(reservation.ClientId),
                phoneNumberId = reservation.PhoneNumberId,
                phoneNumber = phoneNumbersById.GetValueOrDefault(reservation.PhoneNumberId)?.Number,
                beginDate = reservation.BED.ToString("yyyy-MM-dd"),
                endDate = reservation.EED?.ToString("yyyy-MM-dd"),
                status = reservation.EED is null ? "active" : "ended"
            })
        });

        var systemInstructions = $"""
            You are the AI assistant inside Reserva, a device, client, phone-number, and reservation management app.
            Answer questions using the live data provided below. Do not claim you lack access to this app's data.
            Use the user's language. Be direct, helpful, and concise.
            For a requested app change, return exactly one proposed action using the response schema. Never claim it has been completed: the app will show the proposal and ask the user to confirm before saving.
            If the request is ambiguous or lacks a required value, keep the relevant action type and any known values in the action object, then ask one specific clarifying question. Never set action.type to "none" for an unfinished add request.
            Never invent record IDs or values. Use the IDs shown in live data. Dates must use YYYY-MM-DD.
            For an individual client, a birthDate is required when creating one. Do not change a field the user did not ask to change.
            When adding a phone number, include the selected device's exact ID or exact name from the live data. When creating a reservation, include the selected client's exact ID or name and phone number's exact ID or number.
            Deleting a phone number also deletes its reservation history; make this clear in the response.
            Supported actions are create/update/delete client, create/update/delete device, create/update/delete phone number, create reservation, and end reservation.

            For unfiltered requests for device availability, client lists, phone-number status, active reservations, or dashboard statistics, set view to the matching view name and action.type to "none". The application constructs authoritative tables and summaries from backend records; do not fabricate table rows or statistics.
            Use view "none" for ordinary conversation, filtered searches, multi-intent requests, or proposed changes. Never replace an unfinished action with a read view.
            A device is available if availableNumbers is greater than zero. Some reserved numbers do not make the entire device unavailable. Zero numbers means no phone numbers, not fully reserved.

            Live Reserva data:
            {liveData}
            """;

        var contents = (request.History ?? [])
            .Where(turn => turn is not null &&
                (turn.Role == "user" || turn.Role == "assistant") &&
                !string.IsNullOrWhiteSpace(turn.Text))
            .TakeLast(8)
            .Select(turn => new
            {
                role = turn.Role == "assistant" ? "model" : "user",
                parts = new[] { new { text = turn.Text } }
            })
            .ToList();
        contents.Add(new
        {
            role = "user",
            parts = new[] { new { text = request.Message } }
        });

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, GeminiEndpoint);
        httpRequest.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
        httpRequest.Content = JsonContent.Create(new
        {
            systemInstruction = new
            {
                parts = new[] { new { text = systemInstructions } }
            },
            contents,
            generationConfig = new
            {
                responseMimeType = "application/json",
                responseSchema = new
                {
                    type = "OBJECT",
                    properties = new
                    {
                        response = new { type = "STRING" },
                        view = new { type = "STRING", @enum = ChatReadViews.Names },
                        action = new
                        {
                            type = "OBJECT",
                            properties = new
                            {
                                type = new { type = "STRING", @enum = ActionTypes },
                                id = new { type = "INTEGER" },
                                name = new { type = "STRING" },
                                clientType = new
                                {
                                    type = "STRING",
                                    @enum = new[] { "Individual", "Organization" }
                                },
                                birthDate = new { type = "STRING" },
                                number = new { type = "STRING" },
                                deviceId = new { type = "INTEGER" },
                                deviceName = new { type = "STRING" },
                                clientId = new { type = "INTEGER" },
                                clientName = new { type = "STRING" },
                                phoneNumberId = new { type = "INTEGER" },
                                phoneNumber = new { type = "STRING" },
                                beginDate = new { type = "STRING" },
                                endDate = new { type = "STRING" }
                            },
                            required = new[] { "type" }
                        }
                    },
                    required = new[] { "response", "action", "view" }
                },
                maxOutputTokens = 512,
                temperature = 0.2
            }
        });

        using var response = await _httpClientFactory.CreateClient()
            .SendAsync(httpRequest, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = await TryReadProviderErrorAsync(response, cancellationToken);
            _logger.LogWarning(
                "Gemini request failed with status code {StatusCode}: {ProviderError}",
                response.StatusCode,
                errorMessage ?? response.ReasonPhrase ?? "No provider details.");
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = "The AI assistant could not complete the request. Please try again." });
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var responseJson = await JsonDocument.ParseAsync(
            responseStream,
            cancellationToken: cancellationToken);

        if (!responseJson.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0 ||
            !candidates[0].TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            return BadGateway("The AI assistant returned an empty response. Please try again.");
        }

        var responseText = parts.EnumerateArray()
            .Where(part => part.TryGetProperty("text", out _))
            .Select(part => part.GetProperty("text").GetString())
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));

        if (responseText is null)
        {
            return BadGateway("The AI assistant returned an empty response. Please try again.");
        }

        try
        {
            using var modelResult = JsonDocument.Parse(responseText);
            var root = modelResult.RootElement;
            if (!root.TryGetProperty("response", out var responseElement) ||
                responseElement.ValueKind != JsonValueKind.String ||
                !root.TryGetProperty("action", out var actionElement))
            {
                return BadGateway("The AI assistant returned an invalid response. Please try again.");
            }

            var assistantText = responseElement.GetString();
            ChatAction? action;
            try
            {
                action = JsonSerializer.Deserialize<ChatAction>(
                    actionElement.GetRawText(),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
            }
            catch (JsonException)
            {
                _logger.LogWarning("Gemini returned an action that could not be parsed.");
                action = null;
            }

            if (string.IsNullOrWhiteSpace(assistantText))
            {
                return BadGateway("The AI assistant returned an empty response. Please try again.");
            }

            // Gemini may select a known read view, but never supplies its data or bypasses a proposal.
            if (request.PendingAction is null && action?.Type == "none" &&
                root.TryGetProperty("view", out var viewElement) && viewElement.ValueKind == JsonValueKind.String &&
                viewElement.GetString() is { } selectedView && selectedView != "none" &&
                ChatReadViews.Names.Contains(selectedView, StringComparer.Ordinal))
            {
                return Ok(ChatReadViews.Build(selectedView, devices, clients, phoneNumbers, reservations));
            }

            if (action is null || !ActionTypes.Contains(action.Type, StringComparer.Ordinal))
            {
                action = InferPendingAdd(request.Message, request.History ?? []);
                if (action is null)
                {
                    return Ok(new
                    {
                        response = assistantText,
                        action = (ChatAction?)null,
                        pendingAction = (ChatAction?)null
                    });
                }
            }

            ResolveRelatedRecordIds(action, clients, devices, phoneNumbers);
            ResolvePendingDevice(action, request.Message, devices);
            if (action.Type == "createClient")
            {
                ApplyClientDetails(action, request.Message);
            }
            if (action.Type != "none" && !HasRequiredActionFields(action))
            {
                return Ok(new
                {
                    response = GetClarification(action, devices),
                    action = (ChatAction?)null,
                    pendingAction = action
                });
            }

            action.RecordLabel = GetRecordLabel(
                action,
                clients,
                devices,
                phoneNumbers,
                reservations,
                clientNames,
                phoneNumbersById,
                deviceNames);

            return Ok(new
            {
                response = assistantText,
                action = action.Type == "none" ? null : action,
                pendingAction = (ChatAction?)null
            });
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(
                "Gemini returned an invalid JSON response ({ExceptionType}).",
                exception.GetType().Name);
            var pendingAdd = InferPendingAdd(request.Message, request.History ?? []);
            if (pendingAdd is not null)
            {
                ResolveRelatedRecordIds(pendingAdd, clients, devices, phoneNumbers);
                ResolvePendingDevice(pendingAdd, request.Message, devices);
                if (!HasRequiredActionFields(pendingAdd))
                {
                    return Ok(new
                    {
                        response = GetClarification(pendingAdd, devices),
                        action = (ChatAction?)null,
                        pendingAction = pendingAdd
                    });
                }

                pendingAdd.RecordLabel = pendingAdd.Type == "createPhoneNumber"
                    ? devices.FirstOrDefault(device => device.Id == pendingAdd.DeviceId)?.Name
                    : null;
                return Ok(new
                {
                    response = GetReadyToConfirmMessage(pendingAdd),
                    action = pendingAdd,
                    pendingAction = (ChatAction?)null
                });
            }

            return BadGateway("The AI assistant returned an invalid response. Please try again.");
        }
        catch (InvalidOperationException)
        {
            return BadGateway("The AI assistant returned an invalid response. Please try again.");
        }
        catch (KeyNotFoundException)
        {
            return BadGateway("The AI assistant returned an invalid response. Please try again.");
        }
    }

    private IActionResult? ResumePendingAction(
        ChatAction pendingAction,
        string message,
        IReadOnlyCollection<Client> clients,
        IReadOnlyCollection<Device> devices)
    {
        if (Regex.IsMatch(message, @"^\s*(cancel|never mind|nevermind|stop)\s*[.!]?\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            return Ok(new
            {
                response = "Okay, I cancelled that request. How else can I help you?",
                action = (ChatAction?)null,
                pendingAction = (ChatAction?)null
            });
        }

        if (pendingAction.Type is not ("createPhoneNumber" or "createClient" or "createDevice"))
        {
            return null;
        }

        if (pendingAction.Type == "createPhoneNumber")
        {
            if (string.IsNullOrWhiteSpace(pendingAction.Number))
            {
                var numberMatch = Regex.Match(message, @"(?<!\d)\d{8}(?!\d)");
                if (numberMatch.Success)
                {
                    pendingAction.Number = numberMatch.Value;
                }
            }

            ResolvePendingDevice(pendingAction, message, devices);
        }
        else if (pendingAction.Type == "createClient")
        {
            ApplyClientDetails(pendingAction, message);
        }
        else if (pendingAction.Type == "createDevice" &&
                 string.IsNullOrWhiteSpace(pendingAction.Name))
        {
            pendingAction.Name = message.Trim().Trim('.', '!', '?', '"', '\'');
        }

        if (HasRequiredActionFields(pendingAction))
        {
            pendingAction.RecordLabel = pendingAction.Type switch
            {
                "createPhoneNumber" => devices.FirstOrDefault(device => device.Id == pendingAction.DeviceId)?.Name,
                _ => null
            };
            return Ok(new
            {
                response = GetReadyToConfirmMessage(pendingAction),
                action = pendingAction,
                pendingAction = (ChatAction?)null
            });
        }

        return Ok(new
        {
            response = GetClarification(pendingAction, devices),
            action = (ChatAction?)null,
            pendingAction
        });
    }

    private IActionResult CreateAddResponse(
        ChatAction action,
        IReadOnlyCollection<Device> devices)
    {
        if (!HasRequiredActionFields(action))
        {
            return Ok(new
            {
                response = GetClarification(action, devices),
                action = (ChatAction?)null,
                pendingAction = action
            });
        }

        action.RecordLabel = action.Type == "createPhoneNumber"
            ? devices.FirstOrDefault(device => device.Id == action.DeviceId)?.Name
            : null;
        return Ok(new
        {
            response = GetReadyToConfirmMessage(action),
            action,
            pendingAction = (ChatAction?)null
        });
    }

    private static ChatAction? InferPendingAdd(
        string message,
        IReadOnlyCollection<ChatHistoryEntry> history)
    {
        var sourceText = HasAddIntent(message)
            ? message
            : history.TakeLast(4)
                .Where(turn => turn.Role == "user" && HasAddIntent(turn.Text))
                .Select(turn => turn.Text)
                .LastOrDefault();

        if (sourceText is null)
        {
            return null;
        }

        if (Regex.IsMatch(sourceText, @"\b(phone|number|mobile)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            var phoneAction = new ChatAction { Type = "createPhoneNumber" };
            var number = Regex.Match(sourceText, @"(?<!\d)\d{8}(?!\d)");
            if (number.Success)
            {
                phoneAction.Number = number.Value;
            }

            return phoneAction;
        }

        if (Regex.IsMatch(sourceText, @"\b(client|customer)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            var clientAction = new ChatAction { Type = "createClient" };
            ApplyClientDetails(clientAction, sourceText);
            return clientAction;
        }

        if (Regex.IsMatch(sourceText, @"\b(device|equipment)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            var deviceAction = new ChatAction { Type = "createDevice" };
            deviceAction.Name = Regex.Replace(
                    sourceText,
                    @"\b(i|want|to|please|add|create|register|new|a|an|the|device|equipment|called|named)\b",
                    " ",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                .Trim(' ', ',', '.', '!', '?', '"', '\'');
            return deviceAction;
        }

        return null;
    }

    private static bool HasAddIntent(string message) =>
        Regex.IsMatch(
            message,
            @"\b(add|create|register|new)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static bool IsExplicitAddRequest(string message) =>
        Regex.IsMatch(
            message,
            @"\b(add|create|register)\b.*\b(client|customer|phone|number|mobile|device|equipment)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static void ResolvePendingDevice(
        ChatAction action,
        string message,
        IReadOnlyCollection<Device> devices)
    {
        var idMatch = Regex.Match(
            message,
            @"\b(?:device\s*)?(?:id\s*[:#]?\s*|#\s*)(\d+)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (idMatch.Success &&
            int.TryParse(idMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var deviceId) &&
            devices.Any(device => device.Id == deviceId))
        {
            action.DeviceId = deviceId;
            action.DeviceName = devices.First(device => device.Id == deviceId).Name;
            return;
        }

        var nameMatches = devices
            .Where(device => message.Contains(device.Name, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (nameMatches.Count == 1)
        {
            action.DeviceId = nameMatches[0].Id;
            action.DeviceName = nameMatches[0].Name;
        }
        else if (nameMatches.Count > 1)
        {
            action.DeviceId = null;
            action.DeviceName = null;
        }
    }

    private static void ApplyClientDetails(ChatAction action, string message)
    {
        if (Regex.IsMatch(message, @"\b(organization|organisation|company|business)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            action.ClientType = "Organization";
        }
        else if (Regex.IsMatch(message, @"\b(individual|person|personal)\b",
                     RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            action.ClientType = "Individual";
        }
        else
        {
            var typeMatch = Regex.Match(
                message,
                @"\btype\s*[:=]?\s*([01])\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (typeMatch.Success)
            {
                action.ClientType = typeMatch.Groups[1].Value == "0"
                    ? "Individual"
                    : "Organization";
            }
        }

        if (action.ClientType == "Individual" &&
            TryExtractBirthDate(message, out var birthDate))
        {
            action.BirthDate = birthDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (string.IsNullOrWhiteSpace(action.Name))
        {
            action.Name = ExtractClientName(message);
        }
    }

    private static bool TryExtractBirthDate(string text, out DateTime birthDate)
    {
        birthDate = default;
        var dateMatch = Regex.Match(
            text,
            @"\b(?:\d{4}[-/]\d{1,2}[-/]\d{1,2}|\d{1,2}[-/.]\d{1,2}[-/.]\d{2,4}|(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:tember)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)\s+\d{1,2},?\s+\d{4}|\d{1,2}\s+(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:tember)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)\s+\d{4})\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        return dateMatch.Success &&
            DateTime.TryParse(
                dateMatch.Value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out birthDate);
    }

    private static string? ExtractClientName(string message)
    {
        var labeledName = Regex.Match(
            message,
            @"\b(?:client\s+)?name\s*[:=]\s*([^,;\n]+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (labeledName.Success)
        {
            return CleanClientName(labeledName.Groups[1].Value);
        }

        var namedClient = Regex.Match(
            message,
            @"\b(?:client|customer)\s+(?:named|called)\s+([^,;\n]+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (namedClient.Success)
        {
            return CleanClientName(namedClient.Groups[1].Value);
        }

        var name = Regex.Replace(
            message,
            @"\b(?:\d{4}[-/]\d{1,2}[-/]\d{1,2}|\d{1,2}[-/.]\d{1,2}[-/.]\d{2,4}|(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:tember)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)\s+\d{1,2},?\s+\d{4}|\d{1,2}\s+(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:tember)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)\s+\d{4})\b",
            " ",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        name = Regex.Replace(
            name,
            @"\b(birth\s*date|date\s+of\s+birth|dob|name|type|organization|organisation|company|business|individual|person|personal|client|customer|add|create|register|new|a|an|the|as|named|called|born|on|please|i|want|to)\b|[:=]",
            " ",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return CleanClientName(name);
    }

    private static string? CleanClientName(string value)
    {
        var withoutOtherFields = Regex.Replace(
            value,
            @"\b(type|birth\s*date|date\s+of\s+birth|dob)\s*[:=]?.*$",
            " ",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var cleaned = Regex.Replace(withoutOtherFields, @"\s+", " ")
            .Trim(' ', ',', '.', '!', '?', '"', '\'');
        return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
    }

    private static string GetReadyToConfirmMessage(ChatAction action) =>
        action.Type switch
        {
            "createPhoneNumber" =>
                $"Ready to add phone number {action.Number} to {action.DeviceName}. Please confirm the change.",
            "createClient" =>
                $"Ready to add {action.ClientType?.ToLowerInvariant()} client {action.Name}. Please confirm the change.",
            "createDevice" =>
                $"Ready to add device {action.Name}. Please confirm the change.",
            _ => "I’m ready to make that change. Please confirm it."
        };

    private static bool HasRequiredActionFields(ChatAction action) =>
        action.Type switch
        {
            "createClient" =>
                !string.IsNullOrWhiteSpace(action.Name) &&
                action.ClientType is "Individual" or "Organization" &&
                (action.ClientType != "Individual" || !string.IsNullOrWhiteSpace(action.BirthDate)),
            "updateClient" =>
                action.Id > 0 &&
                (!string.IsNullOrWhiteSpace(action.Name) ||
                 action.ClientType is "Individual" or "Organization" ||
                 !string.IsNullOrWhiteSpace(action.BirthDate)),
            "deleteClient" => action.Id > 0,
            "createDevice" => !string.IsNullOrWhiteSpace(action.Name),
            "updateDevice" => action.Id > 0 && !string.IsNullOrWhiteSpace(action.Name),
            "deleteDevice" => action.Id > 0,
            "createPhoneNumber" =>
                !string.IsNullOrWhiteSpace(action.Number) && action.DeviceId > 0,
            "updatePhoneNumber" =>
                action.Id > 0 &&
                (!string.IsNullOrWhiteSpace(action.Number) || action.DeviceId > 0),
            "deletePhoneNumber" => action.Id > 0,
            "createReservation" => action.ClientId > 0 && action.PhoneNumberId > 0,
            "endReservation" => action.Id > 0,
            _ => false
        };

    private static void ResolveRelatedRecordIds(
        ChatAction action,
        IReadOnlyCollection<Client> clients,
        IReadOnlyCollection<Device> devices,
        IReadOnlyCollection<PhoneNumber> phoneNumbers)
    {
        if (action.DeviceId is null && !string.IsNullOrWhiteSpace(action.DeviceName))
        {
            var matches = devices
                .Where(device => string.Equals(
                    device.Name.Trim(),
                    action.DeviceName.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (matches.Count == 1)
            {
                action.DeviceId = matches[0].Id;
            }
        }

        if (action.ClientId is null && !string.IsNullOrWhiteSpace(action.ClientName))
        {
            var matches = clients
                .Where(client => string.Equals(
                    client.Name.Trim(),
                    action.ClientName.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (matches.Count == 1)
            {
                action.ClientId = matches[0].Id;
            }
        }

        if (action.PhoneNumberId is null && !string.IsNullOrWhiteSpace(action.PhoneNumber))
        {
            var matches = phoneNumbers
                .Where(phone => string.Equals(
                    phone.Number.Trim(),
                    action.PhoneNumber.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (matches.Count == 1)
            {
                action.PhoneNumberId = matches[0].Id;
            }
        }
    }

    private static string GetClarification(ChatAction action, IReadOnlyCollection<Device> devices)
    {
        return action.Type switch
        {
            "createClient" when string.IsNullOrWhiteSpace(action.Name) =>
                "What is the client's name?",
            "createClient" when string.IsNullOrWhiteSpace(action.ClientType) =>
                $"Should {action.Name} be an Individual or an Organization?",
            "createClient" when action.ClientType == "Individual" &&
                string.IsNullOrWhiteSpace(action.BirthDate) =>
                $"What is {action.Name}'s birth date? Individual clients must be over 18.",
            "createDevice" when string.IsNullOrWhiteSpace(action.Name) =>
                "What should the new device be called?",
            "createPhoneNumber" when string.IsNullOrWhiteSpace(action.Number) =>
                "What 8-digit Lebanese mobile number should I add?",
            "createPhoneNumber" when action.DeviceId is null =>
                $"Which device should I assign the number to? Available devices: {FormatDeviceChoices(devices)}",
            "createReservation" when action.ClientId is null =>
                "Which client should this reservation be for? Please give the client's name.",
            "createReservation" when action.PhoneNumberId is null =>
                "Which phone number should I reserve? Please provide the number.",
            "updateClient" when action.Id is null =>
                "Which client would you like to update? Please give the client's name or ID.",
            "updateClient" =>
                "What would you like to change for this client: name, type, or birth date?",
            "updateDevice" when action.Id is null =>
                "Which device would you like to update? Please give its name or ID.",
            "updateDevice" =>
                "What should the new device name be?",
            "updatePhoneNumber" when action.Id is null =>
                "Which phone number would you like to update? Please give the number or ID.",
            "updatePhoneNumber" =>
                "What would you like to change for this phone number: the number, its assigned device, or both?",
            "deleteClient" =>
                "Which client would you like to delete? Please give the client's name or ID.",
            "deleteDevice" =>
                "Which device would you like to delete? Please give its name or ID.",
            "deletePhoneNumber" =>
                "Which phone number would you like to delete? Please give the number or ID.",
            "endReservation" =>
                "Which active reservation should I end? Please give the client's name or phone number.",
            _ => "I need a little more detail before I can prepare that change. What record should I use, and what should I change?"
        };
    }

    private static string FormatDeviceChoices(IReadOnlyCollection<Device> devices)
    {
        if (devices.Count == 0)
        {
            return "there are no devices yet; add a device first";
        }

        return string.Join(", ", devices.Select(device => $"{device.Name} (ID {device.Id})"));
    }

    private static string? GetRecordLabel(
        ChatAction action,
        IReadOnlyCollection<Client> clients,
        IReadOnlyCollection<Device> devices,
        IReadOnlyCollection<PhoneNumber> phoneNumbers,
        IReadOnlyCollection<Reservation> reservations,
        IReadOnlyDictionary<int, string> clientNames,
        IReadOnlyDictionary<int, PhoneNumber> phoneNumbersById,
        IReadOnlyDictionary<int, string> deviceNames)
    {
        return action.Type switch
        {
            "updateClient" or "deleteClient" =>
                clients.FirstOrDefault(client => client.Id == action.Id)?.Name,
            "updateDevice" or "deleteDevice" =>
                devices.FirstOrDefault(device => device.Id == action.Id)?.Name,
            "updatePhoneNumber" or "deletePhoneNumber" =>
                phoneNumbers.FirstOrDefault(phone => phone.Id == action.Id)?.Number,
            "endReservation" => GetReservationLabel(
                reservations.FirstOrDefault(reservation => reservation.Id == action.Id),
                clientNames,
                phoneNumbersById),
            "createPhoneNumber" => deviceNames.GetValueOrDefault(action.DeviceId ?? 0),
            "createReservation" => GetNewReservationLabel(
                action,
                clientNames,
                phoneNumbersById),
            _ => null
        };
    }

    private static string? GetNewReservationLabel(
        ChatAction action,
        IReadOnlyDictionary<int, string> clientNames,
        IReadOnlyDictionary<int, PhoneNumber> phoneNumbersById)
    {
        var client = clientNames.GetValueOrDefault(action.ClientId ?? 0);
        var number = phoneNumbersById.GetValueOrDefault(action.PhoneNumberId ?? 0)?.Number;
        return client is null || number is null ? null : $"{client} / {number}";
    }

    private static string? GetReservationLabel(
        Reservation? reservation,
        IReadOnlyDictionary<int, string> clientNames,
        IReadOnlyDictionary<int, PhoneNumber> phoneNumbersById)
    {
        if (reservation is null)
        {
            return null;
        }

        var client = clientNames.GetValueOrDefault(reservation.ClientId, "Unknown client");
        var number = phoneNumbersById.GetValueOrDefault(reservation.PhoneNumberId)?.Number
            ?? "Unknown phone number";
        return $"{client} / {number}";
    }

    private ObjectResult BadGateway(string message) =>
        StatusCode(StatusCodes.Status502BadGateway, new { message });

    private static async Task<string?> TryReadProviderErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        JsonDocument errorJson;
        try
        {
            errorJson = await JsonDocument.ParseAsync(
                responseStream,
                cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }

        using (errorJson)
        {
            if (errorJson.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String)
            {
                return message.GetString();
            }
        }

        return null;
    }
}
