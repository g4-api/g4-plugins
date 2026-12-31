using G4.Models;
using G4.Plugins;
using G4.WebDriver.Exceptions;
using G4.WebDriver.Remote.Uia;

using System;

namespace G4.Extensions;

/// <summary>
/// Checks the session and sends native keyboard input for the User32 actions, so they report problems the same way.
/// </summary>
internal static class User32KeyboardExtensions
{
    #region *** Methods      ***
    /// <summary>
    /// Gets the driver of the session as one that sends native input.
    /// </summary>
    /// <param name="plugin">The User32 action that runs.</param>
    /// <param name="pluginData">The rule, which names the action in the error.</param>
    /// <returns>The driver of the session.</returns>
    /// <exception cref="NotSupportedException">The driver of the session cannot send native input.</exception>
    public static IUser32Driver GetUser32Driver(this PluginBase plugin, PluginDataModel pluginData)
    {
        // Use the session as it is when its driver can send native input.
        if (plugin.WebDriver is IUser32Driver driver)
        {
            return driver;
        }

        // Report the session, because a silent return looks like a completed action.
        var driverName = plugin.WebDriver?.GetType().Name ?? "no driver";
        var message = $"'{pluginData.Rule.PluginName}' needs a UIA driver session, but the session has {driverName}.";
        throw new NotSupportedException(message);
    }

    /// <summary>
    /// Focuses the requested element, if any, and sends the keys or the text of a request.
    /// </summary>
    /// <param name="plugin">The keyboard action that runs.</param>
    /// <param name="pluginData">The rule and its parameters.</param>
    /// <param name="request">The keys or the text to send. Its options come from the parameters.</param>
    /// <exception cref="NotSupportedException">The driver of the session cannot send native input.</exception>
    /// <exception cref="InvalidArgumentException">A parameter or a key is not supported.</exception>
    /// <exception cref="NoSuchElementException">The requested element was not found.</exception>
    /// <exception cref="WebDriverTimeoutException">The server did not answer the input in time.</exception>
    public static void SendUser32KeyboardInput(
        this PluginBase plugin,
        PluginDataModel pluginData,
        User32KeyboardInputRequest request
    )
    {
        // Stop when the session cannot type.
        var driver = plugin.GetUser32Driver(pluginData);

        // Check the delay before the focus moves, so a wrong one changes nothing on the screen.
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
        var element = GetElement(plugin, pluginData);
        var isMissing = element == null && !string.IsNullOrEmpty(pluginData.Rule.OnElement);

        // Stop when the element is missing, because the keys land in another control. The simulator has no elements.
        if (isMissing && plugin.WebDriver is UiaDriver)
        {
            throw new NoSuchElementException($"The element '{pluginData.Rule.OnElement}' was not found.");
        }

        // Move the focus after the local checks. The server can still reject the layout or a character.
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

        // Name the rejected value and the range, so the rule can be corrected.
        var message = $"The delay '{value}' is not supported. " +
            $"Use a time from 0 to {User32KeyboardInputOptions.MaxDelay} milliseconds.";
        throw new InvalidArgumentException(message);
    }

    // Finds the requested element, or returns null when the rule names none.
    private static IUser32Element GetElement(PluginBase plugin, PluginDataModel pluginData)
    {
        // Report a search that ran out of time as a missing element, because that names the element to correct.
        try
        {
            return plugin.GetUser32Element(pluginData);
        }
        catch (WebDriverTimeoutException e)
        {
            var message = $"The element '{pluginData.Rule.OnElement}' was not found in time.";
            throw new NoSuchElementException(message, innerException: e);
        }
    }
    #endregion
}
