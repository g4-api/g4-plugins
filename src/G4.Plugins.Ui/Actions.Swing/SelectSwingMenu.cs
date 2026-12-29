using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Remote.Swing;

using System;
using System.Text.Json;

namespace G4.Plugins.Ui.Actions.Swing;

[G4Plugin(
    assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
    manifest: $"G4.Plugins.Ui.Actions.Swing.Manifests.{nameof(SelectSwingMenu)}.json"
)]
public class SelectSwingMenu(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
{
    protected override PluginResponseModel OnSend(PluginDataModel pluginData)
    {
        // Stop on any other driver before anything is read, because only the Swing driver knows the command.
        if (WebDriver is not ISwingDriver driver)
        {
            var message = $"The {nameof(SelectSwingMenu)} plugin requires the Swing driver (SwingDriver), " +
                $"but the session uses '{WebDriver?.GetType().Name ?? "no driver"}'.";
            throw new NotSupportedException(message);
        }

        // Read the path before anything opens, so a wrong value sends nothing to the driver.
        var value = pluginData.Parameters.Get(key: "Path", defaultValue: string.Empty);
        var path = ConvertToTexts(value);
        var timeout = pluginData
            .Parameters
            .Get(key: "Timeout", defaultValue: string.Empty)
            .ConvertToTimeSpan(defaultValue: TimeSpan.FromSeconds(3));
        var isContextMenu = pluginData.Parameters.ContainsKey(key: "ContextMenu");

        // Locate the owner of the menu; a rule without one means the menu bar of the current window.
        var element = (ISwingElement)this.GetElement(pluginData.Rule, pluginData.Element);

        // Choose in one command, because an open menu closes when another window comes to the front.
        if (isContextMenu)
        {
            // A context menu belongs to a control, so the menu bar cannot take its place.
            if (element is null)
            {
                const string message = "The ContextMenu switch requires the control to right-click in OnElement.";
                throw new ArgumentException(message);
            }

            element.InvokeContextMenu(path, timeout);
        }
        else if (element is null)
        {
            driver.InvokeMenu(path, timeout);
        }
        else
        {
            element.InvokeMenu(path, timeout);
        }

        return this.NewPluginResponse();
    }

    // Reads one text, or a JSON array of texts when the value starts with a bracket. Broken JSON throws and names the
    // parameter, so the author of the flow knows what to correct.
    private static string[] ConvertToTexts(string value)
    {
        // Take a plain text as the only item, so a single one needs no JSON and no escaped characters.
        if (!value.TrimStart().StartsWith('['))
        {
            return [value];
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(value);
        }
        catch (JsonException e)
        {
            // The message stands alone, because the engine reports only the innermost exception.
            var message = $"The Path parameter is not a JSON array of texts: {e.Message}";
            throw new FormatException(message);
        }
    }
}
