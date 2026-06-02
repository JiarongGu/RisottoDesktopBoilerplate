using RisottoDesktop.Modules.Core.Models;

namespace RisottoDesktop.Modules.Core
{

    /// <summary>
    /// Common interface for all module facades to enable polymorphic routing
    /// </summary>
    public interface IModuleFacade
    {
        Task<IpcResponse> HandleMessageAsync(IpcRequest request);
    }
}
