using Circle.Core.Data;
using Circle.Core.Constants;
using Circle.Core.Enums;
using Circle.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Circle.Core.Services;

public class FinanceCategorySeeder
{
    public static async Task SeedDefaultsAsync(CircleDbContext db, Guid groupId, bool useRussian, CancellationToken ct = default)
    {
        if (await db.FinanceCategories.AnyAsync(c => c.GroupId == groupId, ct))
            return;

        var names = useRussian ? DefaultFinanceCategories.NamesRu : DefaultFinanceCategories.Names;
        for (var i = 0; i < names.Length; i++)
        {
            db.FinanceCategories.Add(new FinanceCategory
            {
                Id = Guid.NewGuid(),
                GroupId = groupId,
                Name = names[i],
                IsDefault = true,
                SortOrder = i
            });
        }

        await db.SaveChangesAsync(ct);
    }
}

public static class RolePermissions
{
    public static bool CanManageFinances(MemberRole role, bool financeVisibleToAdults)
        => role == MemberRole.Admin || (financeVisibleToAdults && role == MemberRole.Adult);

    public static bool CanSetAlarmForOthers(MemberRole role)
        => role is MemberRole.Admin or MemberRole.Adult;

    public static bool CanAssignRoles(MemberRole role)
        => role == MemberRole.Admin;
}
