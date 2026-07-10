using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

/// <summary>
/// Implementação IUnitOfWork usando EF Core / PostgreSQL
/// Será usado para persistir as alterações na DB
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly ChatbotDbContext _context;

    /// <summary>
    /// Injeta o DbContext via DI
    /// </summary>
    public UnitOfWork(ChatbotDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default
    ) => _context.SaveChangesAsync(cancellationToken);
}