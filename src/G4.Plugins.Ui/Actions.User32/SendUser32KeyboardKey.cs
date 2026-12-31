using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Exceptions;
using G4.WebDriver.Extensions;
using G4.WebDriver.Remote.Uia;

using System;
using System.Text.Json;

namespace G4.Plugins.Ui.Actions.User32
{
    [G4Plugin(
        assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
        manifest: $"G4.Plugins.Ui.Actions.User32.Manifests.{nameof(SendUser32KeyboardKey)}.json")]
    public class SendUser32KeyboardKey(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
    {
        protected override PluginResponseModel OnSend(PluginDataModel pluginData)
        {
            // Read the keys from the Key parameter, or from the rule's argument when there is none.
            var keysData = pluginData.Parameters.Get("Key", pluginData.Rule.Argument);

            // Send the keys. The rule fails when one of them, an option or the driver is not supported.
            var request = new User32KeyboardInputRequest { ScanCodes = NewKeys(keysData) };
            this.SendUser32KeyboardInput(pluginData, request);

            return this.NewPluginResponse();
        }

        // Converts the key data, which holds one key or a JSON array of keys, into the names the driver knows.
        private static string[] NewKeys(string keysData)
        {
            // Read the keys, one or many.
            var labels = GetLabels(keysData);

            // Require at least one key, because an empty press looks like a success.
            if (labels is null or [] or [null or ""])
            {
                const string message = "No key was given. Set the Key parameter or the argument.";
                throw new InvalidArgumentException(message);
            }

            // Accept a named key or one character. The driver knows which characters its layout has.
            foreach (var label in labels)
            {
                if (label?.Length != 1 && KeyboardKey.Find(label) == null)
                {
                    throw new InvalidArgumentException($"The key '{label}' is not supported.");
                }
            }

            // Send one spelling for each key, because the driver knows only its own names.
            return Array.ConvertAll(labels, label => label.ConvertToCanonicalKey());

            // Reads the labels, and explains a JSON array that holds something else than text.
            static string[] GetLabels(string keysData)
            {
                try
                {
                    return keysData.AssertJson()
                        ? JsonSerializer.Deserialize<string[]>(keysData)
                        : [keysData];
                }
                catch (JsonException e)
                {
                    var message = $"The keys '{keysData}' are not a list of key names.";
                    throw new InvalidArgumentException(message, e);
                }
            }
        }
    }
}
