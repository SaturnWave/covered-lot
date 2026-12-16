using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;

namespace CoveredLotCloud
{
    /// <summary>Registers the client of Unity's services that the module's endpoints receive.</summary>
    public sealed class ModuleSetup : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config) => config.AddGameApiClient();
    }
}
