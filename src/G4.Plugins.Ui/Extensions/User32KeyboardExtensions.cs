using G4.Models;
using G4.Plugins;
using G4.WebDriver.Exceptions;
using G4.WebDriver.Extensions;
using G4.WebDriver.Remote.Uia;

using System;

namespace G4.Extensions;

/// <summary>
/// Sends native keyboard input for the User32 keyboard actions, so they check and report problems the same way.
/// </summary>
internal static class User32KeyboardExtensions
{
    /// <summary>
    /// Focuses the requested element, if any, and sends the keys or the text of a request.
    /// </summary>
    /// <param name="plugin">The keyboard action that runs.</param>
    /// <param name="pluginData">The rule and its parameters.</param>
    /// <param name="request">The keys or the text to send. Its options come from the parameters.</param>
    /// <exception cref="NotSupportedException">The driver of the session cannot send native input.</exception>
    /// <exception cref="InvalidArgumentException">A parameter or a key is not supported.</exception>
    /// <exception cref="NoSuchElementException">The requested element was not found.</exception>
    public static void SendUser32KeyboardInput(
        this PluginBase plugin,
        PluginDataModel pluginData,
        User32KeyboardInputRequest request
    )
    {
        // Report a session that cannot type, because a silent return looks like typed text.
        if (plugin.WebDriver is not IUser32Driver driver)
        {
            var driverName = plugin.WebDriver?.GetType().Name ?? "no driver";
            var message = $"'{pluginData.Rule.PluginName}' needs a UIA driver session, but the session has {driverName}.";
            throw new NotSupportedException(message);
        }

        // Check the options before the focus moves, so a wrong rule changes nothing on the screen.
        request.Options = new User32KeyboardInputOptions
        {
            Delay = GetDelay(pluginData),
            KeyboardLayout = pluginData.Parameters.Get(
                key: "KeyboardLayout",
                defaultValue: User32KeyboardInputOptions.DefaultKeyboardLayout
            ),
            StickyKeys = pluginData.Parameters.ContainsKey("Sticky")
        };

        // Focus the requested element. Without it, the keys go to the element that has the focus.
        var element = plugin.GetUser32Element(pluginData);
        var isMissing = element == null && !string.IsNullOrEmpty(pluginData.Rule.OnElement);

        // Stop when the element is missing, because the keys land in another control. The simulator has no elements.
        if (isMissing && plugin.WebDriver is UiaDriver)
        {
            throw new NoSuchElementException($"The element '{pluginData.Rule.OnElement}' was not found.");
        }

        element?.SetFocus();
        driver.SendKeyboardInput(request);
    }

    // Reads the pause between keys. A rule without a delay uses the default pause, and 0 means no pause.
    private static int GetDelay(PluginDataModel pluginData)
    {
        var value = pluginData.Parameters.Get(key: "Delay", defaultValue: string.Empty);

        // Use the pause of the driver when the rule sets none.
        if (string.IsNullOrEmpty(value))
        {
            return User32KeyboardInputOptions.DefaultDelay;
        }

        // A value that is no time turns into the lowest time, which the range check rejects.
        var delay = value.ConvertToTimeSpan(defaultValue: TimeSpan.MinValue).TotalMilliseconds;

        // Accept the range that the driver accepts.
        if (delay is >= 0 and <= User32KeyboardInputOptions.MaxDelay)
        {
            return (int)delay;
        }

        var message = $"The delay '{value}' is not supported. " +
            $"Use a time from 0 to {User32KeyboardInputOptions.MaxDelay} milliseconds.";
        throw new InvalidArgumentException(message);
    }
}
