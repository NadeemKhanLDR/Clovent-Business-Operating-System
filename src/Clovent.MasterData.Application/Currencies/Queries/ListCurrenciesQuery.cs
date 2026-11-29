using Clovent.MasterData.Application.Currencies.Dtos;
using Clovent.MasterData.Currencies;
using Clovent.Platform.Execution;
using MediatR;

namespace Clovent.MasterData.Application.Currencies.Queries;

/// <summary>Retrieves every currency in the catalog.</summary>
public sealed record ListCurrenciesQuery : IRequest<IReadOnlyCollection<CurrencyDto>>, IStartupOrCommissioningScope;

/// <summary>Handles <see cref="ListCurrenciesQuery"/>.</summary>
public sealed class ListCurrenciesQueryHandler(ICurrencyRepository currencyRepository)
    : IRequestHandler<ListCurrenciesQuery, IReadOnlyCollection<CurrencyDto>>
{
    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<CurrencyDto>> Handle(ListCurrenciesQuery request, CancellationToken cancellationToken)
    {
        var currencies = await currencyRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return [.. currencies.Select(CurrencyDto.FromDomain)];
    }
}
