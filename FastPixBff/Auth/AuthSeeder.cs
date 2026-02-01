using FastPixBff.Data;
using FastPixBff.Entities;
using Microsoft.EntityFrameworkCore;

namespace FastPixBff.Auth;

public static class AuthSeeder
{
    public static async Task SeedAsync(
        FastPixDbContext db,
        AuthSeedOptions options,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (options.Clients.Count == 0)
        {
            logger.LogInformation("Auth seed: no clients configured.");
            return;
        }

        foreach (var seed in options.Clients)
        {
            if (string.IsNullOrWhiteSpace(seed.ClientId))
            {
                logger.LogWarning("Auth seed: skipping client with empty ClientId.");
                continue;
            }

            var secretHash = !string.IsNullOrWhiteSpace(seed.ClientSecret)
                ? SecretHasher.Hash(seed.ClientSecret)
                : seed.ClientSecretHash;

            if (string.IsNullOrWhiteSpace(secretHash))
            {
                logger.LogWarning("Auth seed: client {ClientId} skipped because no secret/hash provided.", seed.ClientId);
                continue;
            }

            var client = await db.ApiClients
                .FirstOrDefaultAsync(c => c.ClientId == seed.ClientId, ct);

            if (client == null)
            {
                client = new ApiClient
                {
                    Id = Guid.NewGuid(),
                    ClientId = seed.ClientId,
                    Name = string.IsNullOrWhiteSpace(seed.Name) ? seed.ClientId : seed.Name,
                    SecretHash = secretHash,
                    Scopes = string.IsNullOrWhiteSpace(seed.Scopes) ? "charges:read" : seed.Scopes,
                    IsActive = seed.IsActive,
                    CreatedAt = DateTime.UtcNow
                };

                db.ApiClients.Add(client);
                logger.LogInformation("Auth seed: created client {ClientId}.", seed.ClientId);
                continue;
            }

            var updated = false;

            if (!string.IsNullOrWhiteSpace(seed.Name) && client.Name != seed.Name)
            {
                client.Name = seed.Name;
                updated = true;
            }

            if (!string.IsNullOrWhiteSpace(seed.Scopes) && client.Scopes != seed.Scopes)
            {
                client.Scopes = seed.Scopes;
                updated = true;
            }

            if (client.IsActive != seed.IsActive)
            {
                client.IsActive = seed.IsActive;
                updated = true;
            }

            if (!string.IsNullOrWhiteSpace(seed.ClientSecret) || !string.IsNullOrWhiteSpace(seed.ClientSecretHash))
            {
                if (client.SecretHash != secretHash)
                {
                    client.SecretHash = secretHash;
                    updated = true;
                }
            }

            if (updated)
                logger.LogInformation("Auth seed: updated client {ClientId}.", seed.ClientId);
        }

        await db.SaveChangesAsync(ct);
    }
}
