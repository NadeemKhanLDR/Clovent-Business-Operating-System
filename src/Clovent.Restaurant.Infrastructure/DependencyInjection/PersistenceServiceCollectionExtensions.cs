using Clovent.Platform.Bootstrap;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application;
using Clovent.Restaurant.Application.PaymentMethods;
using Clovent.Restaurant.Continuity;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.DiningAreas;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.Infrastructure.Continuity;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Infrastructure.Repositories;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Outbox;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.QuickOrderTemplates;
using Clovent.Restaurant.Sales;
using Clovent.Restaurant.ServiceCharges;
using Clovent.Restaurant.Shifts;
using Clovent.Restaurant.SmartRecommendations;
using Clovent.Restaurant.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clovent.Restaurant.Infrastructure.DependencyInjection;

/// <summary>Restaurant's own Persistence-layer registration, following the same AddApplication()/AddInfrastructure()/AddPersistence() convention as every other module.</summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>The <c>ConnectionStrings</c> configuration key this module reads its SQL Server connection string from.</summary>
    public const string ConnectionStringName = "Restaurant";

    /// <summary>
    /// Registers <see cref="RestaurantDbContext"/>, every repository
    /// implementation (DiningArea/Table/Order/OrderLine/KitchenTicket/Payment/PaymentMethod/Discount/ServiceCharge/DailySalesSequence),
    /// the <see cref="IUnitOfWork"/> seam, and an <see cref="IPersistenceInitializer"/>
    /// that applies migrations.
    /// </summary>
    /// <exception cref="InvalidOperationException">No <c>ConnectionStrings:Restaurant</c> value is configured.</exception>
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        // Runtime persistence must never silently become unscoped when only Infrastructure
        // is composed. Design-time and disposable contexts opt out only by explicit construction.
        services.TryAddSingleton<Clovent.Platform.Execution.IExecutionContextAccessor,
            Clovent.Platform.Execution.ExecutionContextAccessor>();
        var connectionString = configuration.GetConnectionString("Default")
            ?? configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Missing required connection string 'ConnectionStrings:Default' or 'ConnectionStrings:{ConnectionStringName}'.");

        services.AddDbContext<RestaurantDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Restaurant"))
                   .ConfigureWarnings(warnings => warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)));

        services.TryAddScoped<IDiningAreaRepository, DiningAreaRepository>();
        services.TryAddScoped<ITableRepository, TableRepository>();
        services.TryAddScoped<IOrderRepository, OrderRepository>();
        services.TryAddScoped<IOrderLineRepository, OrderLineRepository>();
        services.TryAddScoped<IKitchenTicketRepository, KitchenTicketRepository>();
        services.TryAddScoped<IPaymentRepository, PaymentRepository>();
        services.TryAddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
        services.TryAddScoped<IMethodAdministration, MethodAdministration>();
        services.TryAddScoped<IPaymentMethodTransactionReader, PaymentMethodTransactionReader>();
        services.TryAddScoped<IDiscountRepository, DiscountRepository>();
        services.TryAddScoped<IServiceChargeRepository, ServiceChargeRepository>();
        services.TryAddScoped<IDailySalesSequenceRepository, DailySalesSequenceRepository>();
        services.TryAddScoped<IOrderNumberSequenceRepository, OrderNumberSequenceRepository>();
        services.TryAddScoped<IActivityLogEntryRepository, ActivityLogEntryRepository>();
        services.TryAddScoped<ICustomerRepository, CustomerRepository>();
        services.TryAddScoped<ICustomerLedgerEntryRepository, CustomerLedgerEntryRepository>();
        services.TryAddScoped<ICustomerPaymentAllocationRepository, CustomerPaymentAllocationRepository>();
        services.TryAddScoped<IShiftRepository, ShiftRepository>();
        services.TryAddScoped<Clovent.Restaurant.Attendance.IAttendanceSessionRepository, AttendanceSessionRepository>();
        services.TryAddScoped<IRecommendationRuleRepository, RecommendationRuleRepository>();
        services.TryAddScoped<ISuggestionEventRepository, SuggestionEventRepository>();
        services.TryAddScoped<IQuickOrderTemplateRepository, QuickOrderTemplateRepository>();
        services.TryAddScoped<Clovent.Restaurant.DayClose.IBusinessDayCloseRepository, BusinessDayCloseRepository>();
        services.TryAddScoped<IOutboxRepository, OutboxRepository>();
        services.TryAddScoped<Clovent.Restaurant.QuickBooks.IQuickBooksSyncMapRepository, QuickBooksSyncMapRepository>();
        services.TryAddScoped<Clovent.Restaurant.AuditAlerts.ICashierAuditAlertRepository, CashierAuditAlertRepository>();
        services.TryAddScoped<Clovent.Restaurant.Refunds.IRefundRepository, RefundRepository>();
        services.TryAddSingleton<IContinuityJournalStore, ProtectedContinuityJournalStore>();
        services.TryAddSingleton<IOperationalCacheStore, ProtectedOperationalCacheStore>();

        services.TryAddScoped<Clovent.Restaurant.Application.SmartCombos.ISmartComboStore, SmartComboStore>();
        services.TryAddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IPersistenceInitializer, RestaurantPersistenceInitializer>();

        return services;
    }
}

