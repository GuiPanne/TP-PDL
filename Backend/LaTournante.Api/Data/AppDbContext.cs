using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Les DbSet<TEntity> des entités du domaine (tournois, équipes, matchs, ...)
    // seront ajoutés ici au fur et à mesure de l'implémentation des besoins.
}
