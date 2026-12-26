using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core;

namespace SmartRent.SqlServer;

public static class SqlRegistration
{
    public static IServiceCollection AddSmartRentSql(this IServiceCollection services, string connection)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped(_ => new RentalDb(connection));
        services.AddScoped<SqlUnit>();
        services.AddScoped<IDataContext>(sp => sp.GetRequiredService<SqlUnit>());
        services.AddSingleton(_ => new UserSession(() =>
        {
            using var db = new RentalDb(connection);
            return db.Set<Workspace>().AsNoTracking().Select(w => w.Permissions).Single();
        }));
        services.AddSingleton<IUserContext>(sp => sp.GetRequiredService<UserSession>());
        services.AddSingleton<IMailSecrets, MemoryMailSecrets>();
        var business = new ServiceCollection().AddBusinessServices().AddSingleton<IBackupService, SqlBackup>();
        foreach (var descriptor in business)
        {
            var implementation = descriptor.ImplementationType!;
            services.AddScoped(implementation);
            services.AddSingleton(descriptor.ServiceType, sp =>
            {
                var proxy = (OperationProxy)DispatchProxy.Create(descriptor.ServiceType, typeof(OperationProxy));
                proxy.factory = sp.GetRequiredService<IServiceScopeFactory>();
                proxy.service = implementation;
                return proxy;
            });
        }
        return services;
    }

    // A form can keep a service for its entire lifetime. Its EF scope ends only
    // when the returned task completes, even on exceptions or cancellation.
    internal class OperationProxy : DispatchProxy
    {
        internal IServiceScopeFactory factory = null!;
        internal Type service = null!;
        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            var m = method!;
            var ct = args?.OfType<CancellationToken>().FirstOrDefault() ?? default;
            ct.ThrowIfCancellationRequested();
            if (!typeof(Task).IsAssignableFrom(m.ReturnType))
            {
                using var scope = factory.CreateScope();
                return Call(scope, m, args);
            }
            if (m.ReturnType == typeof(Task))
                return Task.Run(async () =>
                {
                    using var scope = factory.CreateScope();
                    await (Task)Call(scope, m, args)!;
                }, ct);
            return typeof(OperationProxy).GetMethod(nameof(RunAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(m.ReturnType.GenericTypeArguments[0]).Invoke(this, [m, args, ct]);
        }

        private Task<T> RunAsync<T>(MethodInfo m, object?[]? args, CancellationToken ct) => Task.Run(async () =>
        {
            using var scope = factory.CreateScope();
            return await (Task<T>)Call(scope, m, args)!;
        }, ct);

        private object? Call(IServiceScope scope, MethodInfo method, object?[]? args)
        {
            try { return method.Invoke(scope.ServiceProvider.GetRequiredService(service), args); }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }
    }
}
