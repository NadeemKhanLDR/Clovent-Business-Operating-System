using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Application.Shifts.Commands;
using MediatR;

namespace Clovent.Desktop.Authorization;

internal static class OperatorGrants
{
    internal static bool Allows(ISet<string> codes, string feature)
    {
        if (!codes.Contains("feature." + feature)) return false;
        var area = feature.Split('.')[0];
        return area switch
        {
            "roles" or "users" or "businesssettings" => codes.Contains("menu." + area),
            "pos" => codes.Contains("menu.pos") ||
                     feature == "pos.collect" && codes.Contains("menu.customerreceivables"),
            _ => true
        };
    }

    internal static string? RequiredFeature(Type type) => type.Name switch
    {
        "CreateRoleCommand" => "roles.create",
        "RenameRoleCommand" => "roles.edit",
        "AssignPermissionToRoleCommand" or "RemovePermissionFromRoleCommand" => "roles.assignpermission",
        "AssignUserToRoleCommand" or "RemoveUserFromRoleCommand" => "users.assignrole",
        "CreateUserCommand" => "users.create",
        "UpdateUserCommand" => "users.edit",
        "ActivateUserCommand" => "users.activate",
        "DeactivateUserCommand" => "users.deactivate",
        "AssignUserBranchCommand" => "users.assignbranch",
        "AssignUserCompanyCommand" => "users.assigncompany",
        "CreateBusinessSettingsCommand" or "UpdateBusinessSettingsCommand" => "businesssettings.edit",
        "OverrideOrderLinePriceCommand" => "pos.priceoverride",
        "ApplyDiscountToOrderCommand" or "RemoveDiscountFromOrderCommand" => "pos.discount",
        "RemoveOrderLineCommand" or "VoidOrderLineCommand" or "UnvoidOrderLineCommand" or "VoidOrderCommand" or "VoidPaymentCommand" => "pos.void",
        "ReopenOrderCommand" => "pos.reopen",
        "CompleteOrderCommand" or "AdvanceDeliveryCommand" => "pos.complete",
        _ => null
    };
}
