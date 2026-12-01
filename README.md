# Reserva

Reserva is a device and phone-number reservation system built during a software development internship at Vanrise. Administrators can manage devices and clients, assign numbers, review reservation history, and export filtered reports.

## Features

- Searchable AngularJS grids and a responsive dashboard with light and dark themes.
- ASP.NET Core JSON APIs backed by SQL Server.
- Cookie-based administrator sessions and account management.
- A Gemini assistant that asks for confirmation before applying proposed changes.

## Local development

Install the .NET 10 SDK and SQL Server. Review the schema and stored procedure scripts in `Sql` for your local database. Set `ConnectionStrings__DevicesDB` in your environment. For AI features, also set `GeminiSettings__ApiKey`. Run `dotnet run --project DevicesApp.csproj` and follow [administrator setup](AUTHENTICATION.md) to create your local account.
