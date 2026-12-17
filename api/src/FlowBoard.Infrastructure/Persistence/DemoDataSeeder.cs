using System.Security.Cryptography;
using FlowBoard.Application.Abstractions;
using FlowBoard.Application.Auth;
using FlowBoard.Domain;
using Microsoft.EntityFrameworkCore;

namespace FlowBoard.Infrastructure.Persistence;

/// <summary>HU-15: the demo account and its sample board.</summary>
public sealed class DemoDataSeeder(AppDbContext db, IPasswordHasher hasher, TimeProvider clock)
{
    public static readonly Guid DemoBoardId = Guid.Parse("0193f1a0-0000-7000-8000-00000000b0a1");
    public const string DemoBoardName = "Lanzamiento FlowBoard";

    /// <summary>Creates the demo user and board if they are missing. Safe to run on every start.</summary>
    public async Task SeedAsync(CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == DemoAccount.Email, ct);
        if (user is null)
        {
            // Random password: the demo account is only reachable through POST /api/auth/demo.
            var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            user = User.Create(DemoAccount.Name, DemoAccount.Email, hasher.Hash(password), clock.GetUtcNow());
            db.Users.Add(user);
        }

        if (!await db.Boards.AnyAsync(b => b.Id == DemoBoardId, ct))
        {
            db.Boards.Add(BuildDemoBoard(user.Id));
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>Puts the demo board back to its initial state (used before a live demo).</summary>
    public async Task ResetAsync(CancellationToken ct)
    {
        await db.Boards.Where(b => b.Id == DemoBoardId).ExecuteDeleteAsync(ct);
        await SeedAsync(ct);
    }

    private Board BuildDemoBoard(Guid ownerId)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var board = Board.Create(DemoBoardName, ownerId, now, DemoBoardId);
        var columns = board.Columns.OrderBy(c => c.Position).ToArray();

        (int Column, string Title, string Description, CardPriority Priority, int? DueInDays)[] cards =
        [
            (0, "Grabar video de 30 s de la demo", "Portátil y celular moviendo la misma tarjeta, como plan B si no hay internet.", CardPriority.High, 1),
            (0, "Imprimir códigos QR para la feria", "QR al portafolio con enlace a la demo, el repositorio y el CV.", CardPriority.Medium, 1),
            (0, "Publicar el lanzamiento en LinkedIn", "Incluir el GIF del tiempo real y el diagrama de arquitectura.", CardPriority.Low, 4),
            (1, "Pulir la vista móvil del tablero", "Scroll horizontal con snap en menos de 768 px y botones de 44 px.", CardPriority.High, 0),
            (1, "Revisar arrastrar y soltar con teclado", "Espacio para tomar, flechas para mover, Espacio para soltar.", CardPriority.Medium, -1),
            (1, "Configurar CI/CD en GitHub Actions", "Build, pruebas e imagen Docker en cada push a main.", CardPriority.Medium, 2),
            (2, "Diseñar el modelo de datos", "Posiciones fraccionarias y xmin como token de concurrencia.", CardPriority.Medium, null),
            (2, "Tiempo real con SignalR", "IRealtimeNotifier en Application, SignalRNotifier en Api.", CardPriority.High, null),
        ];

        var nextPosition = new double?[columns.Length];
        foreach (var (column, title, description, priority, dueInDays) in cards)
        {
            var position = Positioning.Between(nextPosition[column], null);
            nextPosition[column] = position;
            db.Cards.Add(Card.Create(
                columns[column].Id,
                title,
                description,
                dueInDays is { } d ? today.AddDays(d) : null,
                priority,
                position,
                ownerId,
                now));
        }

        return board;
    }
}
