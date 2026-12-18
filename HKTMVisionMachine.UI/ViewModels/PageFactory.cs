using System;
using Microsoft.Extensions.DependencyInjection;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>Tao ViewModel trang tu DI moi lan mo trang (giong hanh vi cu: trang PLC/Vision/... duoc tao moi).</summary>
    public sealed class PageFactory
    {
        private readonly IServiceProvider _services;

        public PageFactory(IServiceProvider services)
        {
            _services = services;
        }

        public T Create<T>() where T : class
        {
            return _services.GetRequiredService<T>();
        }
    }
}
