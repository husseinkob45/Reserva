# Local administrator setup

Start the application once to create the Users table. To provision an administrator, run Sql/SeedAdminUser.sql in a local SQL session. Immediately after the GO line, declare @Username as nvarchar(128) and @PasswordHash as varchar(64). Supply a unique username and the hexadecimal SHA-256 digest of the UTF-8 password, matching the demo application. Keep these values outside version control. The script inserts a new user and will not reset an existing account.

The application uses HTTP-only authentication cookies. Keep the runtime Keys directory private. The password hashing implementation is intended for local demonstration.
