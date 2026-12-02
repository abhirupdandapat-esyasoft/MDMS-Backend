
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;

namespace MDMS.Api.Authorization;

public sealed class ReadAccessScope
{
    private readonly IUnitOfWork _unitOfWork;

    private readonly ICurrentUserService _currentUser;

    public ReadAccessScope(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public CurrentUser Actor =>
        _currentUser.GetRequired();

    private IQueryable<TEntity> Query<TEntity>()
        where TEntity : class
    {
        return _unitOfWork
            .GetRepository<TEntity>()
            .Query();
    }

    public IQueryable<User> Users()
    {
        var actor = Actor;

        var query = Query<User>();

        if (actor.IsEnterpriseAdmin)
        {
            return query;
        }

        if (actor.IsZoneAdmin)
        {
            return query.Where(x =>
                x.ZoneId == actor.ZoneId
                &&
                (
                    x.Role == UserRole.EndUser
                    || x.Id == actor.UserId
                ));
        }

        return query.Where(x =>
            x.Id == actor.UserId);
    }

    public IQueryable<Zone> Zones()
    {
        var actor = Actor;

        var query = Query<Zone>();

        if (actor.IsEnterpriseAdmin)
        {
            return query;
        }

        return query.Where(x =>
            x.Id == actor.ZoneId);
    }

    public IQueryable<Meter> Meters()
    {
        var actor = Actor;

        var query = Query<Meter>();

        if (actor.IsEnterpriseAdmin)
        {
            return query;
        }

        if (actor.IsZoneAdmin)
        {
            return query.Where(x =>
                x.ZoneId == actor.ZoneId
                && x.Owner.ZoneId == actor.ZoneId
                && x.Owner.Role == UserRole.EndUser);
        }

        return query.Where(x =>
            x.OwnerId == actor.UserId
            && x.ZoneId == actor.ZoneId);
    }

    public IQueryable<Bill> Bills()
    {
        var actor = Actor;

        var query = Query<Bill>();

        if (actor.IsEnterpriseAdmin)
        {
            return query;
        }

        if (actor.IsZoneAdmin)
        {
            return query.Where(x =>
                x.ZoneId == actor.ZoneId);
        }

        return query.Where(x =>
            x.UserId == actor.UserId
            && x.ZoneId == actor.ZoneId);
    }

    public IQueryable<BillDay> BillDays()
    {
        var actor = Actor;

        var query = Query<BillDay>();

        if (actor.IsEnterpriseAdmin)
        {
            return query;
        }

        if (actor.IsZoneAdmin)
        {
            return query.Where(x =>
                x.Bill.ZoneId == actor.ZoneId);
        }

        return query.Where(x =>
            x.Bill.UserId == actor.UserId
            && x.Bill.ZoneId == actor.ZoneId);
    }

    public IQueryable<MeterReading> MeterReadings()
    {
        var actor = Actor;

        var query = Query<MeterReading>();

        if (actor.IsEnterpriseAdmin)
        {
            return query;
        }

        if (actor.IsZoneAdmin)
        {
            return query.Where(x =>
                x.Meter.ZoneId == actor.ZoneId
                && x.Meter.Owner.ZoneId == actor.ZoneId
                && x.Meter.Owner.Role == UserRole.EndUser);
        }

        return query.Where(x =>
            x.Meter.OwnerId == actor.UserId
            && x.Meter.ZoneId == actor.ZoneId);
    }

    public IQueryable<Alert> Alerts()
    {
        var actor = Actor;

        if (actor.IsCustomer)
        {
            throw new ForbiddenException(
                "Administrative alerts are not accessible.");
        }

        var query = Query<Alert>();

        if (actor.IsEnterpriseAdmin)
        {
            return query;
        }

        return query.Where(x =>
            x.ZoneId == actor.ZoneId);
    }

    public IQueryable<Notification> Notifications()
    {
        var actor = Actor;

        return Query<Notification>()
            .Where(x =>
                x.UserId == actor.UserId);
    }

    public IQueryable<AuditLog> AuditLogs()
    {
        var actor = Actor;

        if (!actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Only enterprise administrators "
                + "can access audit logs.");
        }

        return Query<AuditLog>();
    }

    public IQueryable<UserSettings> UserSettings()
    {
        var actor = Actor;

        return Query<UserSettings>()
            .Where(x =>
                x.UserId == actor.UserId);
    }

    public IQueryable<ZoneSettings> ZoneSettings()
    {
        var actor = Actor;

        var query = Query<ZoneSettings>();

        if (!actor.IsZoneAdmin)
        {
            return query.Where(x => false);
        }

        return query.Where(x =>
            x.ZoneId == actor.ZoneId);
    }

    public IQueryable<EnterpriseSettings>
        EnterpriseSettings()
    {
        var actor = Actor;

        var query = Query<EnterpriseSettings>();

        if (!actor.IsEnterpriseAdmin)
        {
            return query.Where(x => false);
        }

        return query;
    }
}
