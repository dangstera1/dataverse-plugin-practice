using System;
using FakeXrmEasy;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.PluginTelemetry;

namespace DataversePluginPractice.Tests
{
    /// <summary>
    /// Runs a plugin against FakeXrmEasy v1's in-memory Dataverse.
    ///
    /// Why this exists: Microsoft's newer PluginBase template asks the service provider for ILogger
    /// and IExecutionContext. FakeXrmEasy v1 is older than those, and its built-in provider THROWS for
    /// services it doesn't know. So we hand the plugin our own provider, the same "front desk" Dataverse
    /// gives a real plugin, wired to FakeXrmEasy's fake organization service and fake tracing.
    /// </summary>
    public static class PluginTestHarness
    {
        public static void Execute(XrmFakedContext context, XrmFakedPluginExecutionContext pluginContext, IPlugin plugin)
        {
            plugin.Execute(new FakeServiceProvider(context, pluginContext));
        }

        private sealed class FakeServiceProvider : IServiceProvider
        {
            private readonly XrmFakedContext _context;
            private readonly IPluginExecutionContext _pluginContext;

            public FakeServiceProvider(XrmFakedContext context, IPluginExecutionContext pluginContext)
            {
                _context = context;
                _pluginContext = pluginContext;
            }

            public object GetService(Type serviceType)
            {
                // IPluginExecutionContext inherits IExecutionContext, so one object answers both.
                if (serviceType == typeof(IPluginExecutionContext) || serviceType == typeof(IExecutionContext))
                    return _pluginContext;

                if (serviceType == typeof(ITracingService))
                    return _context.GetFakeTracingService(); // read it in tests with .DumpTrace()

                if (serviceType == typeof(IOrganizationServiceFactory))
                    return new FakeServiceFactory(_context.GetOrganizationService());

                // No Application Insights or Service Bus in tests. PluginBase stores null, which is fine.
                if (serviceType == typeof(ILogger) || serviceType == typeof(IServiceEndpointNotificationService))
                    return null;

                throw new NotSupportedException($"Test harness has no fake for {serviceType.FullName}.");
            }
        }

        /// <summary>
        /// Real Dataverse returns a service scoped to the user ID you pass. The fake has no security model,
        /// so both InitiatingUserService and PluginUserService get the same in-memory service.
        /// </summary>
        private sealed class FakeServiceFactory : IOrganizationServiceFactory
        {
            private readonly IOrganizationService _service;

            public FakeServiceFactory(IOrganizationService service) => _service = service;

            public IOrganizationService CreateOrganizationService(Guid? userId) => _service;
        }
    }
}
