using FinanceTracker.Application.Auth;
using FinanceTracker.Application.Auth;
using FinanceTracker.Application.Budgets;
using FinanceTracker.Application.Budgets;
using FinanceTracker.Application.Categories;
using FinanceTracker.Application.Export;
using FinanceTracker.Application.Reports;
using FinanceTracker.Application.Reports;
using FinanceTracker.Application.Transactions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using FinanceTracker.Application.Export;

namespace FinanceTracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IBudgetService, BudgetService>();
        services.AddScoped<IExportService, ExportService>();
        return services;
    }
}