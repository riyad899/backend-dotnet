using DotnetServer.Modules.Common.Interfaces;
using System.Reflection;

namespace DotnetServer.Core.Extensions
{
    public static class ModuleExtensions
    {
        private static readonly List<IModule> RegisteredModules = new();

        public static IServiceCollection RegisterModules(this IServiceCollection services)
        {
            var modules = DiscoverModules();

            foreach (var module in modules)
            {
                module.RegisterModule(services);
                RegisteredModules.Add(module);
            }

            return services;
        }

        public static WebApplication MapModules(this WebApplication app)
        {
            foreach (var module in RegisteredModules)
            {
                module.MapEndpoints(app);
            }

            return app;
        }

        private static IEnumerable<IModule> DiscoverModules()
        {
            return Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(t => typeof(IModule).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                .Select(Activator.CreateInstance)
                .Cast<IModule>();
        }
    }
}
