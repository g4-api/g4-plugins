using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Remote.Swing;

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace G4.Plugins.Ui.Actions.Swing;

[G4Plugin(
    assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
    manifest: $"G4.Plugins.Ui.Actions.Swing.Manifests.{nameof(SetSwingCell)}.json"
)]
public class SetSwingCell(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
{
    protected override PluginResponseModel OnSend(PluginDataModel pluginData)
    {
        // Stop on any other driver before anything is read, because only the Swing driver knows the command.
        if (WebDriver is not ISwingDriver)
        {
            var message = $"The {nameof(SetSwingCell)} plugin requires the Swing driver (SwingDriver), " +
                $"but the session uses '{WebDriver?.GetType().Name ?? "no driver"}'.";
            throw new NotSupportedException(message);
        }

        // Read the address and the text before the table is located, so a wrong value sends nothing to the driver.
        var isBase64 = pluginData.Parameters.ContainsKey(key: "Base64");
        var column = pluginData.Parameters.Get(key: "Column", defaultValue: string.Empty);
        var row = pluginData.Parameters.Get(key: "Row", defaultValue: string.Empty);
        var value = ResolveText(plugin: this, pluginData, key: "Value", isBase64);
        var where = ConvertToWhere(ResolveText(plugin: this, pluginData, key: "Where", isBase64));

        // Require one way to find the row, because with both or none the wrong record can change.
        if (string.IsNullOrEmpty(row) == (where is null))
        {
            const string message = "The rule requires either Row or Where to find the row.";
            throw new ArgumentException(message);
        }

        // Locate the control the rule names. The Swing driver returns Swing elements only, and a control that is
        // missing fails with the driver's own exception.
        var element = (ISwingElement)this.GetElement(pluginData.Rule, pluginData.Element);

        // Let the driver find the cell, so a row outside the visible part is found as well.
        var cell = where is null
            ? element.FindCell(ConvertToRow(row), column)
            : element.FindCell(where, column);

        // Replace the text. Typing opens the editor of the cell and stores the text; typing alone adds to it.
        cell.Clear();
        cell.SendKeys(value);

        return this.NewPluginResponse();
    }

    // Reads the position of the row. Any other text throws and names the parameter.
    private static int ConvertToRow(string row)
    {
        if (int.TryParse(row, out var number) && number >= 0)
        {
            return number;
        }

        var message = $"The Row parameter is not a position from 0: '{row}'.";
        throw new FormatException(message);
    }

    // Reads the texts that name the row by the header of their column. An empty text means the rule has none.
    private static Dictionary<string, string> ConvertToWhere(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        }
        catch (JsonException e)
        {
            // Name the parameter for the author of the flow. The message stands alone, because the engine reports only
            // the innermost exception.
            var message = $"The Where parameter is not a JSON object of texts: {e.Message}";
            throw new FormatException(message);
        }
    }

    // Reads a parameter that can be Base64. The macros of a decoded text are resolved here, because the engine cannot
    // read them while the text is encoded.
    private static string ResolveText(
        PluginBase plugin,
        PluginDataModel pluginData,
        string key,
        bool isBase64
    )
    {
        var text = pluginData.Parameters.Get(key, defaultValue: string.Empty);

        if (!isBase64)
        {
            return text;
        }

        try
        {
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(text.Trim()));

            return plugin.Invoker.ResolveMacros(plugin, pluginData.Rule, decoded);
        }
        catch (FormatException e)
        {
            // Name the parameter for the author of the flow. The message stands alone, because the engine reports only
            // the innermost exception.
            var message = $"The {key} parameter is not a valid Base64 text: {e.Message}";
            throw new FormatException(message);
        }
    }
}
