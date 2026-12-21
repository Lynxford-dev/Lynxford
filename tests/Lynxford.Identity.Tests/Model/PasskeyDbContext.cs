using Microsoft.EntityFrameworkCore;

namespace Lynxford.Identity.Tests.Model;

// The same model on Identity's schema version 3, which has passkeys. A type of its own: EF builds a model once per type.
internal sealed class PasskeyDbContext(DbContextOptions<PasskeyDbContext> options) : TestDbContext(options);
