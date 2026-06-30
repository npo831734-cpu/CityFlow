using Microsoft.EntityFrameworkCore;
using CityFlow.Models;

namespace CityFlow.Tests.Helpers;

/// <summary>
/// Factoría de contextos de BD en memoria para tests unitarios.
/// Cada llamada a Create() genera una BD aislada con un nombre único (GUID),
/// por lo que los tests no comparten estado entre sí aunque corran en paralelo.
/// No llama a EnsureCreated() para evitar que se inserten los datos semilla
/// (admin + 3 eventos iniciales) que contaminarían las aserciones de los tests.
/// </summary>
public static class DbContextFactory
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // GUID asegura aislamiento total
            .Options;
        return new AppDbContext(options);
    }
}
