using Clovent.Restaurant.Application.PaymentMethods.Dtos;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Shared;
using MediatR;

namespace Clovent.Restaurant.Application.PaymentMethods.Commands;

/// <summary>Saves the inline name and Active edits in one unit of work.</summary>
public sealed record SavePaymentMethodCommand(PaymentMethodDto? Original, string Name, bool Active) : IRequest<PaymentMethodDto>;

/// <summary>Authorizes and applies an inline create or edit.</summary>
public sealed class SavePaymentMethodCommandHandler(
    IPaymentMethodRepository repository,
    IPaymentMethodManagementAccess access, IMethodAdministration? administration = null) : IRequestHandler<SavePaymentMethodCommand, PaymentMethodDto>
{
    /// <inheritdoc/>
    public async Task<PaymentMethodDto> Handle(SavePaymentMethodCommand request, CancellationToken cancellationToken)
    {
        var original = request.Original;
        await access.DemandAsync(original is null ? "create" : "edit", cancellationToken);

        var name = PaymentMethodName.Create(request.Name);
        if (administration != null)
        {
            var before = original == null ? null : new MethodRow(original.PaymentMethodId, original.Name,
                original.Status == "Active", original.CreatedAtUtc, 0, false);
            var result = await administration.Execute(new(Change: new(before, name.Value, request.Active)), cancellationToken);
            return result.Saved ?? throw new InvalidOperationException("Unable to save the payment method.");
        }
        var all = await repository.GetAllAsync(cancellationToken);
        if (all.Any(method => method.Id.Value != original?.PaymentMethodId &&
            string.Equals(method.Name.Value, name.Value, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("A payment method with this name already exists.");

        if (original is null)
        {
            if (!request.Active)
                await access.DemandAsync("deactivate", cancellationToken);

            var created = PaymentMethod.Create(name);
            if (!request.Active)
                created.Deactivate();
            await repository.AddAsync(created, cancellationToken);
            return PaymentMethodDto.FromDomain(created);
        }

        var method = all.FirstOrDefault(item => item.Id.Value == original.PaymentMethodId)
            ?? throw new NotFoundException(nameof(PaymentMethod), original.PaymentMethodId);
        if (PaymentMethodDto.FromDomain(method) != original)
            throw new InvalidOperationException("This payment method changed after you opened it. Cancel and refresh the list.");

        var wasActive = method.Status == RestaurantStatus.Active;
        if (wasActive != request.Active)
            await access.DemandAsync(request.Active ? "activate" : "deactivate", cancellationToken);
        if (PaymentMethod.RequiredCoreNames.Contains(method.Name.Value, StringComparer.OrdinalIgnoreCase) &&
            (!request.Active || !string.Equals(method.Name.Value, name.Value, StringComparison.Ordinal)))
            throw new InvalidOperationException("This payment method is required for POS operation. Its name and active status are protected.");

        method.Rename(name);
        if (wasActive != request.Active)
        {
            if (request.Active)
                method.Activate();
            else
                method.Deactivate();
        }

        return PaymentMethodDto.FromDomain(method);
    }
}
