-- Local development only: registers Core.Platform as the service client of the Auth service.
-- The secret itself is stored only in Core.Platform's .NET user-secrets (Authorization:ClientSecret); this is its BCrypt hash.
-- Run once against the local Auth database (timesheet). Safe to re-run: the client is replaced.
DELETE FROM ServiceClients WHERE ClientId = 'core-platform';
INSERT INTO ServiceClients (Id, ClientId, SecretHash, AllowedScopes, IsEnabled, Description)
VALUES (UUID(), 'core-platform', '$2a$12$lC7dHWt5XVRPHSlSXBGGAuM5UQfKGQDpWCU89bjvPUrm5EEZMQGhu', 'authz.context.read authz.version.read directory.read', 1, 'Core.Platform business API (local development)');
