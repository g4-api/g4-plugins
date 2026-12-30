using G4.Attributes;
using G4.Extensions;
using G4.Models;

namespace G4.Plugins.Ui.Actions.User32
{
    [G4Plugin(
        assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
        manifest: $"G4.Plugins.Ui.Actions.User32.Manifests.{nameof(SetUser32Focus)}.json")]
    public class SetUser32Focus(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
    {
        protected override PluginResponseModel OnSend(PluginDataModel pluginData)
        {
            // Fail when the session cannot send native input, so a flow never goes on without it.
            this.GetUser32Driver(pluginData);

            // Get the element using provided plugin data.
            var element = this.GetUser32Element(pluginData);

            // If the element found, set focus to the element.
            element?.SetFocus();

            // Return new plugin response.
            return this.NewPluginResponse();
        }
    }
}
