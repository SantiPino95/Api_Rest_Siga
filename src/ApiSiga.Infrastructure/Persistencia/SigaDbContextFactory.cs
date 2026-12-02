using ApiSiga.Core.Abstracciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ApiSiga.Infrastructure.Persistencia;

/// <summary>Permite ejecutar `dotnet ef` sin levantar la API.</summary>
public sealed class SigaDbContextFactory : IDesignTimeDbContextFactory<SigaDbContext>
{
    // Cadena de conexión usada solo por las herramientas de migraciones.
    private const string CadenaDiseno =
        "Server=localhost;Database=Siga;Trusted_Connection=True;TrustServerCertificate=True;";

    /// <summary>Crea el contexto con una cadena fija y un usuario "nulo" para las migraciones.</summary>
    public SigaDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<SigaDbContext>()
            .UseSqlServer(CadenaDiseno)
            .Options;

        return new SigaDbContext(opciones, UsuarioActualNulo.Instancia);
    }
}
