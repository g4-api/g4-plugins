using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Remote.Swing;

using System;
using System.Linq;
using System.Text.Json;

namespace G4.Plugins.Ui.Actions.Swing;

[G4Plugin(
    assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
    manifest: $"G4.Plugins.Ui.Actions.Swing.Manifests.{nameof(InvokeSwingMethod)}.json"
)]
public class InvokeSwingMethod(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
{
    protected override PluginResponseModel OnSend(PluginDataModel pluginData)
    {
        // Stop on any other driver before anything is read, because only the Swing driver knows the command.
        if (WebDriver is not ISwingDriver)
        {
            var message = $"The {nameof(InvokeSwingMethod)} plugin requires the Swing driver (SwingDriver), " +
                $"but the session uses '{WebDriver?.GetType().Name ?? "no driver"}'.";
            throw new NotSupportedException(message);
        }

        // Read the call before the control is located, so a wrong value sends nothing to the driver.
        var method = pluginData.Parameters.Get(key: "Method", defaultValue: string.Empty);
        var json = pluginData.Parameters.Get(key: "Arguments", defaultValue: "[]");
        var arguments = ConvertToArguments(json);

        // Locate the control the rule names. The Swing driver returns Swing elements only, and a control that is
        // missing fails with the driver's own exception.
        var element = (ISwingElement)this.GetElement(pluginData.Rule, pluginData.Element);

        // Call the method. The driver refuses a method that is not on its list, and the step fails with its message.
        element.InvokeMethod(method, arguments);

        return this.NewPluginResponse();
    }

    // Converts a JSON array into the arguments in call order; each one keeps its JSON type. Any other text throws.
    private static object[] ConvertToArguments(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);

            return [.. document.RootElement.EnumerateArray().Select(i => i.ConvertToValue())];
        }
        catch (Exception e)
        {
            // Name the parameter for the author of the flow. The message stands alone, because the engine reports only
            // the innermost exception.
            var message = $"The Arguments parameter is not a JSON array of plain values: {e.GetBaseException().Message}";
            throw new FormatException(message);
        }
    }
}
