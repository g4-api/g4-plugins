using G4.Attributes;
using G4.Extensions;
using G4.Models;

namespace G4.Plugins.Common.Actions
{
    [G4Plugin(
        assembly: "G4.Plugins.Common, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
        manifest: $"G4.Plugins.Common.Actions.Manifests.{nameof(StopAutomation)}.json"
    )]
    public class StopAutomation(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
    {
        protected override PluginResponseModel OnSend(PluginDataModel pluginData)
        {
            // Ask the engine to stop the whole automation this rule belongs to: this run, every other run
            // that shares its automation id, and every data row of the same invocation. The engine starts no
            // more stages, jobs or rules on them and closes the drivers each run opened itself, which is the
            // same stop a client asks for with its Stop request. The call returns at once. A plugin that was
            // created outside a run has no invoker and therefore nothing to stop.
            Invoker?.RequestStop();

            // Return a standard success response; the stop is not a failure of this rule or of the run.
            return this.NewPluginResponse();
        }
    }
}
