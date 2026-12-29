using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Remote.Swing;

using System;
using System.Text.Json;

namespace G4.Plugins.Ui.Actions.Swing;

[G4Plugin(
    assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
    manifest: $"G4.Plugins.Ui.Actions.Swing.Manifests.{nameof(SelectSwingFiles)}.json"
)]
public class SelectSwingFiles(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
{
    protected override PluginResponseModel OnSend(PluginDataModel pluginData)
    {
        // Stop on any other driver before anything is read, because only the Swing driver knows the command.
        if (WebDriver is not ISwingDriver)
        {
            var message = $"The {nameof(SelectSwingFiles)} plugin requires the Swing driver (SwingDriver), " +
                $"but the session uses '{WebDriver?.GetType().Name ?? "no driver"}'.";
            throw new NotSupportedException(message);
        }

        // Read the paths before the chooser is located, so a wrong value sends nothing to the driver.
        var value = pluginData.Parameters.Get(key: "Paths", defaultValue: string.Empty);
        var paths = ConvertToTexts(value);

        // Locate the control the rule names. The Swing driver returns Swing elements only, and a control that is
        // missing fails with the driver's own exception.
        var element = (ISwingElement)this.GetElement(pluginData.Rule, pluginData.Element);

        // Choose and confirm in one command. A file that does not exist fails, and the chooser stays open.
        element.SetFiles(paths);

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
            var message = $"The Paths parameter is not a JSON array of texts: {e.Message}";
            throw new FormatException(message);
        }
    }
}
