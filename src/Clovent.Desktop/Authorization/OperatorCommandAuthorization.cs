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
            "roles" or "users" or "businesssettings" or "paymentmethods" => codes.Contains("menu." + area),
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
        "CreatePaymentMethodCommand" => "paymentmethods.create",
        "RenamePaymentMethodCommand" => "paymentmethods.edit",
        "ActivatePaymentMethodCommand" => "paymentmethods.activate",
        "DeactivatePaymentMethodCommand" => "paymentmethods.deactivate",
        "OverrideOrderLinePriceCommand" => "pos.priceoverride",
        "ApplyDiscountToOrderCommand" or "RemoveDiscountFromOrderCommand" => "pos.discount",
        "ApplyServiceChargeToOrderCommand" or "RemoveServiceChargeFromOrderCommand" => "pos.servicecharge",
        "RemoveOrderLineCommand" or "VoidOrderLineCommand" or "UnvoidOrderLineCommand" or "VoidOrderCommand" or "VoidPaymentCommand" => "pos.void",
        "CancelOrderCommand" => "pos.cancel",
        "SplitOrderCommand" => "pos.splitbill",
        "TransferOrderTableCommand" => "pos.transfertable",
        "MergeTablesCommand" => "pos.mergetables",
        "ReopenOrderCommand" => "pos.reopen",
        "CompleteOrderCommand" or "AdvanceDeliveryCommand" => "pos.complete",
        "OpenShiftCommand" => "shifts.open",
        "CloseShiftCommand" => "shifts.close",
        "RecordCashMovementCommand" => "shifts.cashmovement",
        "CloseBusinessDayCommand" => "endofday.close",
        _ => null
    };
}
