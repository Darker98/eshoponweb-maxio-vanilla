using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.eShopWeb.ApplicationCore.Interfaces;

/// <summary>
/// UC2 precondition: "at service startup (and again before the first usage call), the
/// integration has verified that the configured component handle resolves to a component of
/// metered kind on the family - otherwise it refuses to record usage." The result is cached for
/// the lifetime of the process after the first check, so the catalog is not re-read on every
/// usage call.
/// </summary>
public interface IMeteredComponentValidator
{
    /// <summary>True if the configured metered component is confirmed valid; false otherwise.</summary>
    Task<bool> EnsureValidAsync(CancellationToken cancellationToken = default);
}
