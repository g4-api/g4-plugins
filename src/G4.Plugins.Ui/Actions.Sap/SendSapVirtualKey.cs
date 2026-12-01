using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Exceptions;
using G4.WebDriver.Remote;
using G4.WebDriver.Remote.Sap;

using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace G4.Plugins.Ui.Actions.Sap
{
    [G4Plugin(
        assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
        manifest: $"G4.Plugins.Ui.Actions.Sap.Manifests.{nameof(SendSapVirtualKey)}.json"
    )]
    public class SendSapVirtualKey(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
    {
        // The longest time, in seconds, the window pattern may run on an element identifier before the step fails,
        // so an unexpected identifier cannot hang the automation.
        private const int PatternTimeoutSeconds = 5;

        // The pattern that finds the window segment, such as wnd[0], inside a SAP GUI Scripting identifier such as
        // /app/con[0]/ses[0]/wnd[0]/usr/txtName. The SAP driver names the target window of a virtual key by it.
        private const string WindowPattern = @"wnd\[\d+\]";

        protected override PluginResponseModel OnSend(PluginDataModel pluginData)
        {
            // Keep the rule at hand, because every failure is reported against it.
            var rule = pluginData.Rule;

            // Stop before reading anything when the session is not a SAP session, because a virtual key exists only
            // in SAP GUI; the failure is reported so a flow on the wrong driver never passes silently.
            if (WebDriver is not ISapDriver sapDriver)
            {
                var message = $"The {nameof(SendSapVirtualKey)} plugin requires the SAP driver (SapDriver), " +
                    $"but the session uses '{WebDriver?.GetType().Name ?? "no driver"}'.";

                return NewFailureResponse(
                    plugin: this,
                    rule,
                    exception: new NotSupportedException(message)
                );
            }

            // Read the SAP virtual key number, such as 0 for Enter or 3 for Back, with the invariant culture so the
            // same rule reads the same key on every machine.
            var keyData = pluginData.Parameters.Get(key: "Key", defaultValue: string.Empty);
            var isKey = int.TryParse(
                s: keyData,
                style: NumberStyles.Integer,
                provider: CultureInfo.InvariantCulture,
                result: out var virtualKey
            );

            // Report a key that is not a whole number and send nothing, so a typing mistake never reaches SAP GUI
            // as another key.
            if (!isKey)
            {
                var message = $"The {nameof(SendSapVirtualKey)} plugin requires a whole number in the Key parameter, " +
                    $"but received '{keyData}'.";

                return NewFailureResponse(
                    plugin: this,
                    rule,
                    exception: new FormatException(message)
                );
            }

            // Send the key to the current window when the rule names no element. An element inherited from a loop
            // or an extraction scope is ignored, because only OnElement selects a window.
            if (string.IsNullOrEmpty(rule.OnElement))
            {
                sapDriver.SendVirtualKey(virtualKey);

                return this.NewPluginResponse();
            }

            // Locate the element the rule names; a lookup that finds nothing fails with the driver's own exception
            // before any key is sent.
            var element = this.GetElement(rule, element: pluginData.Element);

            // Resolve the window that owns the element, because the SAP driver addresses a window by its name.
            var window = ResolveWindowName(element);

            // Report an element that belongs to no SAP window and send nothing, so the key never lands on the
            // current window by accident.
            if (string.IsNullOrEmpty(window))
            {
                var message = $"The {nameof(SendSapVirtualKey)} plugin cannot resolve a SAP window, such as wnd[0], " +
                    $"from the element located by '{rule.OnElement}'.";

                return NewFailureResponse(
                    plugin: this,
                    rule,
                    exception: new NoSuchWindowException(message)
                );
            }

            // Send the key to the resolved window; a window that is no longer open fails with the driver's exception.
            sapDriver.SendVirtualKey(virtualKey, window);

            return this.NewPluginResponse();
        }

        // Reports a failure the plugin detected before it called the SAP driver. The exception is added to the
        // plugin's exceptions with the rule that failed, so the engine returns it with the step, and the response
        // carries it; nothing else changes and nothing is thrown.
        private static PluginResponseModel NewFailureResponse(
            PluginBase plugin,
            G4RuleModelBase rule,
            Exception exception
        )
        {
            // Record the failure against the rule so the report names the step that failed.
            plugin.AddExceptions(new G4ExceptionModel(rule, exception));

            // Return the response that carries the recorded failure.
            return plugin.NewPluginResponse();
        }

        // Resolves the name of the SAP window that owns an element, such as wnd[0], from the element's SAP GUI
        // Scripting identifier, such as /app/con[0]/ses[0]/wnd[0]. A window element resolves to itself and a control
        // resolves to its window. Returns an empty string when there is no element or its identifier holds no window
        // segment. The helper only reads the identifier; a pattern that runs past the timeout fails the step.
        private static string ResolveWindowName(IWebElement element)
        {
            // Read the SAP identifier of the element; a missing element has no window.
            var identifier = element?.GetAttribute(attributeName: "id") ?? string.Empty;

            // Take the window segment of the identifier, which is the name the SAP driver expects.
            var match = Regex.Match(
                input: identifier,
                pattern: WindowPattern,
                options: RegexOptions.None,
                matchTimeout: TimeSpan.FromSeconds(PatternTimeoutSeconds)
            );

            // Return the window name, or an empty value when the identifier names no window.
            return match.Success
                ? match.Value
                : string.Empty;
        }
    }
}
