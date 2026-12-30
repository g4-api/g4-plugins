using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Extensions;
using G4.WebDriver.Remote.Uia;

namespace G4.Plugins.Ui.Actions.User32
{
    [G4Plugin(
        assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
        manifest: $"G4.Plugins.Ui.Actions.User32.Manifests.{nameof(SendUser32Keys)}.json")]
    public class SendUser32Keys(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
    {
        protected override PluginResponseModel OnSend(PluginDataModel pluginData)
        {
            // Read the text from the Keys parameter, or from the rule's argument when there is none.
            var keys = pluginData.Parameters.Get(key: "Keys", defaultValue: string.Empty);
            var text = string.IsNullOrEmpty(keys)
                ? pluginData.Rule.Argument
                : keys;

            // Type the text. The rule fails when the text, an option, the element or the driver is not supported.
            var request = new User32KeyboardInputRequest { Text = text ?? string.Empty };
            this.SendUser32KeyboardInput(pluginData, request);

            return this.NewPluginResponse();
        }
    }
}
