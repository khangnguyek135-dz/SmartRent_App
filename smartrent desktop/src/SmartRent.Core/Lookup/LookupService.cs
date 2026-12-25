using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

public sealed class LookupService(IDataContext data, IUserContext user) : ILookupService
{
    public IReadOnlyList<LookupItem> GetRooms(int propertyId) =>
        !user.CanAccessProperty(propertyId) ? [] : data.Rooms.Find(r => r.PropertyId == propertyId)
            .OrderBy(r => r.Code).Select(r => new LookupItem(r.Id, r.Code)).ToList();

    public IReadOnlyList<LookupItem> GetProperties(bool includeArchived = false) =>
        data.Properties.Find(p => includeArchived || p.Status != PropertyStatus.Archived)
            .Where(p => user.CanAccessProperty(p.Id))
            .OrderBy(p => p.Name)
            .Select(p => new LookupItem(p.Id, p.Name, p.FullAddress, p.AccentHex))
            .ToList();

    public IReadOnlyList<LookupItem> GetStaff() =>
        data.Users.Find(u => u.Status == UserStatus.Active)
            .OrderBy(u => u.Role).ThenBy(u => u.FullName)
            .Select(u => new LookupItem(u.Id, u.FullName, $"{u.Title} · {StatusMapper.Map(u.Role).Label}", u.AvatarHex))
            .ToList();

    public IReadOnlyList<LookupItem> GetCashCategories(CashDirection? direction = null) =>
        data.CashCategories.Find(c => !c.IsArchived && (direction == null || c.Direction == direction))
            .Select(c => new LookupItem(c.Id, c.Name, Labels.Of(c.Direction), c.ColorHex))
            .ToList();
}
