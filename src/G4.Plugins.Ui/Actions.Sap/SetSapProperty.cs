using G4.Attributes;
using G4.Extensions;
using G4.Models;
using G4.WebDriver.Exceptions;
using G4.WebDriver.Remote.Sap;

using System;
using System.Text;
using System.Text.Json;

namespace G4.Plugins.Ui.Actions.Sap
{
    [G4Plugin(
        assembly: "G4.Plugins.Ui, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null",
        manifest: $"G4.Plugins.Ui.Actions.Sap.Manifests.{nameof(SetSapProperty)}.json")]
    public class SetSapProperty(G4PluginSetupModel pluginSetup) : PluginBase(pluginSetup)
    {
        // Decodes Base64 input as strict UTF-8, so bytes that are not text fail the step instead of reaching SAP GUI
        // as replacement characters.
        private static readonly UTF8Encoding StrictEncoding = new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

        protected override PluginResponseModel OnSend(PluginDataModel pluginData)
        {
            // Keep the rule at hand, because every failure is reported against it.
            var rule = pluginData.Rule;

            // Stop before reading anything when the session is not a SAP session, because the property exists only
            // on a SAP GUI control; the failure is reported so a flow on the wrong driver never passes silently.
            if (WebDriver is not ISapDriver)
            {
                var message = $"The {nameof(SetSapProperty)} plugin requires the SAP driver (SapDriver), " +
                    $"but the session uses '{WebDriver?.GetType().Name ?? "no driver"}'.";
                return NewFailureResponse(plugin: this, rule, exception: new NotSupportedException(message));
            }

            // Read the SAP GUI Scripting property name; the manifest makes it mandatory, so it is never empty here.
            var name = pluginData.Parameters.Get(key: "Name", defaultValue: string.Empty);

            // Read the value before the element is located, so an invalid value calls nothing on the driver.
            object value;

            try
            {
                value = ConvertToValue(json: ResolveValueJson(plugin: this, pluginData));
            }
            catch (Exception exception)
            {
                // Report Base64 that does not decode and JSON that is not one plain value.
                var detail = exception.GetBaseException().Message;
                var message = $"The {nameof(SetSapProperty)} plugin cannot read the Value parameter " +
                    $"as one JSON text, number, true, false or null value: {detail}";
                var failure = new FormatException(message, innerException: exception);
                return NewFailureResponse(plugin: this, rule, exception: failure);
            }

            // Locate the SAP control the rule names; a lookup that finds nothing fails with the driver's own
            // exception before any property is set.
            var element = this.GetElement(rule, element: pluginData.Element);

            // Report a rule that resolves no element and set nothing, because a property belongs to a control.
            if (element is null)
            {
                var message = $"The {nameof(SetSapProperty)} plugin requires the SAP control in OnElement, " +
                    "but the rule resolved no element.";
                return NewFailureResponse(plugin: this, rule, exception: new NoSuchElementException(message));
            }

            // Report an element that is not a SAP control and set nothing, because only the SAP driver's elements
            // expose SAP GUI Scripting properties.
            if (element is not ISapElement sapElement)
            {
                var message = $"The {nameof(SetSapProperty)} plugin requires a SAP driver (SapDriver) element, " +
                    $"but the element is '{element.GetType().Name}'.";
                return NewFailureResponse(plugin: this, rule, exception: new NotSupportedException(message));
            }

            // Assign the value to the property; a property the driver does not allow, or a control that is gone,
            // fails with the driver's exception.
            sapElement.SetProperty(name, value);

            return this.NewPluginResponse();
        }

        // Converts the JSON text of the Value parameter into the .NET value SAP GUI Scripting receives, keeping the
        // JSON type: text stays a string, a number without a fraction stays a whole number (Int32, or Int64 when it
        // does not fit), any other number becomes a Double, true and false stay Booleans, and null stays null. A
        // redacted "***" is ordinary text. Text that is not JSON, an array, or an object throws, and the caller
        // reports it. The helper has no side effects.
        private static object ConvertToValue(string json)
        {
            // Parse the text once; the document is released as soon as the value is copied out of it.
            using var document = JsonDocument.Parse(json);
            var item = document.RootElement;

            // Keep text as text, so the text "0" never turns into the number 0.
            if (item.ValueKind == JsonValueKind.String)
            {
                return item.GetString();
            }

            // Keep a whole number as a whole number, because SAP GUI rejects a floating-point row index or position.
            if (item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out var number))
            {
                return number;
            }

            if (item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out var longNumber))
            {
                return longNumber;
            }

            // Pass a number with a fraction or an exponent as a floating-point number.
            if (item.ValueKind == JsonValueKind.Number)
            {
                return item.GetDouble();
            }

            // Keep Booleans as Booleans.
            if (item.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                return item.GetBoolean();
            }

            // Keep an explicit null, which clears the property.
            if (item.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            // Reject arrays and objects, which SAP GUI Scripting cannot assign as one value.
            var message = $"A JSON {item.ValueKind} is not a text, number, true, false or null value.";
            throw new FormatException(message);
        }

        // Reports a failure the plugin detected before it called the SAP control. The exception is added to the
        // plugin's exceptions with the rule that failed, so the engine returns it with the step, and the response
        // carries it; nothing else changes and nothing is thrown.
        private static PluginResponseModel NewFailureResponse(
            PluginBase plugin,
            G4RuleModelBase rule,
            Exception exception)
        {
            // Record the failure against the rule so the report names the step that failed.
            plugin.AddExceptions(new G4ExceptionModel(rule, exception));

            // Return the response that carries the recorded failure.
            return plugin.NewPluginResponse();
        }

        // Resolves the JSON text of the Value parameter. Without the Base64 switch the text is returned as the rule
        // carries it, because the engine already resolved its macros. With the switch the text is decoded from
        // Base64 as UTF-8 first, and the macros of the decoded text are resolved here, because the engine cannot
        // read them while the text is encoded. Base64 that does not decode throws, and the caller reports it.
        private static string ResolveValueJson(PluginBase plugin, PluginDataModel pluginData)
        {
            // Read the value as the rule carries it; the manifest makes it mandatory, so it is never missing here.
            var valueData = pluginData.Parameters.Get(key: "Value", defaultValue: string.Empty);

            // Use plain JSON as it is.
            if (!pluginData.Parameters.ContainsKey(key: "Base64"))
            {
                return valueData;
            }

            // Decode strictly, so text that is not Base64 fails here instead of being read as JSON.
            var json = StrictEncoding.GetString(bytes: Convert.FromBase64String(s: valueData.Trim()));

            // Resolve the macros the engine did not see while the text was encoded.
            return plugin.Invoker.ResolveMacros(plugin, rule: pluginData.Rule, input: json);
        }
    }
}
