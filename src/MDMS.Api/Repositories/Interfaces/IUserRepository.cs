using MDMS.Api.Models;

namespace MDMS.Api.Repositories.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> FindByEmailAsync(
        string email,
        bool tracking = false,
        CancellationToken ct = default);

    Task<bool> EmailExistsAsync(
        string email,
        CancellationToken ct = default);

    IQueryable<User> QueryByZone(
        string zoneId,
        bool tracking = false);
}