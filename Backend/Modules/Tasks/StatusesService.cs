using Backend.Common;
using Backend.Data;
using Backend.Modules.Auth;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Tasks;

public enum DeleteStatusResult
{
    Deleted,
    NotFound,
    LastRemaining,
    InUse,
}

public class StatusesService(AppDbContext db, ICurrentUserService currentUser)
{
    public async Task<List<StatusResponse>> GetAllAsync()
    {
        var statuses = await db.Statuses.OrderBy(s => s.Order).ToListAsync();
        return statuses.Select(ToResponse).ToList();
    }

    public async Task<StatusResponse> CreateAsync(CreateStatusRequest request)
    {
        if (!currentUser.CanManageContent)
        {
            throw new ForbiddenException();
        }

        var maxOrder = await db.Statuses.AnyAsync() ? await db.Statuses.MaxAsync(s => s.Order) : 0;

        var status = new Status { Name = request.Name, Order = maxOrder + 1 };
        db.Statuses.Add(status);
        await db.SaveChangesAsync();

        return ToResponse(status);
    }

    public async Task<StatusResponse?> UpdateAsync(int id, UpdateStatusRequest request)
    {
        if (!currentUser.CanManageContent)
        {
            throw new ForbiddenException();
        }

        var status = await db.Statuses.FindAsync(id);
        if (status is null)
        {
            return null;
        }

        status.Name = request.Name;
        await db.SaveChangesAsync();

        return ToResponse(status);
    }

    public async Task<StatusResponse?> SetColorAsync(int id, string? color)
    {
        if (!currentUser.CanManageContent)
        {
            throw new ForbiddenException();
        }

        var status = await db.Statuses.FindAsync(id);
        if (status is null)
        {
            return null;
        }

        status.Color = color;
        await db.SaveChangesAsync();

        return ToResponse(status);
    }

    public async Task<DeleteStatusResult> DeleteAsync(int id)
    {
        if (!currentUser.CanManageContent)
        {
            throw new ForbiddenException();
        }

        var status = await db.Statuses.FindAsync(id);
        if (status is null)
        {
            return DeleteStatusResult.NotFound;
        }

        if (await db.Statuses.CountAsync() <= 1)
        {
            return DeleteStatusResult.LastRemaining;
        }

        var inUse = await db.Tasks.AnyAsync(t => t.StatusId == id);
        if (inUse)
        {
            return DeleteStatusResult.InUse;
        }

        db.Statuses.Remove(status);
        await db.SaveChangesAsync();
        return DeleteStatusResult.Deleted;
    }

    private static StatusResponse ToResponse(Status status) => new(status.Id, status.Name, status.Order, status.Color);
}
