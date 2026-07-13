using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Dtos;
using TaskFlow.Infrastructure;

namespace TaskFlow.Api.Services;

public interface IUserService
{
    /// <summary>Lists all users as a non-sensitive directory for name resolution and assignment.</summary>
    Task<IReadOnlyList<UserSummaryDto>> GetAllAsync(CancellationToken ct = default);
}

public class UserService : IUserService
{
    private readonly TaskFlowDbContext _db;
    public UserService(TaskFlowDbContext db) => _db = db;

    public async Task<IReadOnlyList<UserSummaryDto>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Users
            .OrderBy(u => u.Name)
            .Select(u => new UserSummaryDto(u.Id, u.Name, u.Role))
            .ToListAsync(ct);
}
