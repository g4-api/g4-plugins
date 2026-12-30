using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Models;
using G4.WebDriver.Remote;
using G4.WebDriver.Remote.Uia;

using System.Net.Http;

namespace G4.Plugins.Ui.Actions.User32
{
    [G4Plugin(
        assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
        manifest: $"G4.Plugins.Ui.Actions.User32.Manifests.{nameof(SwitchKeyboardLayout)}.json")]
    public class SwitchKeyboardLayout(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
    {
        protected override PluginResponseModel OnSend(PluginDataModel pluginData)
        {
            // Verify that the current WebDriver supports the IUser32Driver interface.
            // If it doesn't, return a new (empty) plugin response indicating no action was performed.
            if (WebDriver is not IUser32Driver)
            {
                return this.NewPluginResponse();
            }

            // Retrieve the keyboard layout from the plugin data or parameters.
            // Check if 'Keys' argument is present in plugin data and extract the value.
            var keyboardLayout = pluginData.Parameters.Get(key: "KeyboardLayout", defaultValue: string.Empty);

            // Determine the keys to send based on the availability of 'Keys' argument.
            keyboardLayout = !string.IsNullOrEmpty(keyboardLayout)
                ? keyboardLayout
                : pluginData.Rule.Argument;

            // Set the default keyboard layout to 'en-US' if the value is empty or null.
            keyboardLayout = string.IsNullOrEmpty(keyboardLayout) ? "en-US" : keyboardLayout;

            // Send the key inputs using the specified WebDriver, keys, delay, and sticky keys flag.
            SwitchLayout(WebDriver, keyboardLayout);

            // Return a new plugin response indicating that the operation completed successfully.
            return this.NewPluginResponse();
        }

        // Sends a request to switch the keyboard layout.
        private static void SwitchLayout(IWebDriver driver, string keyboardLayout)
        {
            // Use the command invoker of the session, which limits the time and reports the server's own error.
            driver.Invoker.Invoke(new WebDriverCommandModel
            {
                Data = new { Layout = keyboardLayout },
                Method = HttpMethod.Post,
                Route = "/session/$[session]/user32/layouts",
                Session = ((IWebDriverSession)driver).Session.OpaqueKey
            });
        }
    }
}
