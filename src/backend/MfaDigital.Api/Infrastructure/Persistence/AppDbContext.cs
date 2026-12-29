using Microsoft.EntityFrameworkCore;

namespace MfaDigital.Api.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
