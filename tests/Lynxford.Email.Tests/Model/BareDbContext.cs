using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email.Tests.Model;

internal sealed class BareDbContext(DbContextOptions<BareDbContext> options) : DbContext(options);
