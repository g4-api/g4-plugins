using G4.WebDriver.Exceptions;
using G4.WebDriver.Models;
using G4.WebDriver.Remote;
using G4.WebDriver.Remote.Swing;
using G4.WebDriver.Simulator;

using System;
using System.Collections.Generic;

namespace G4.UnitTests.Framework;

/// <summary>
/// Represents a simulated Swing driver with one control, which records the Swing commands a plugin sends.
/// </summary>
/// <remarks>
/// Nothing is sent to a server. It re-implements the element lookup, so a plugin that searches through the driver
/// interface receives the control of the test instead of a random simulator element. Create one instance per test,
/// because the recorded calls are never cleared.
/// </remarks>
public class SwingSimulatorDriver : SimulatorDriver, ISwingDriver, ISearchContext
{
    #region *** Constants    ***
    /// <summary>
    /// The only locator the driver finds.
    /// </summary>
    public const string ControlLocator = "//JTable[@name='orders']";
    #endregion

    #region *** Constructors ***
    /// <summary>
    /// Initializes a new instance of the <see cref="SwingSimulatorDriver"/> class with one control.
    /// </summary>
    public SwingSimulatorDriver()
        : base(sessionModel: NewSession())
    {
        Control = new SwingSimulatorElement(parent: this);
    }
    #endregion

    #region *** Properties   ***
    /// <summary>
    /// Gets the control behind <see cref="ControlLocator"/>.
    /// </summary>
    public SwingSimulatorElement Control { get; }

    /// <summary>
    /// Gets the menu commands the window received, in call order.
    /// </summary>
    public IList<(string[] Path, TimeSpan? Timeout)> MenuCalls { get; } = [];
    #endregion

    #region *** Methods      ***
    /// <inheritdoc />
    public IWebElement FindElementAt(int x, int y)
    {
        return Control;
    }

    /// <inheritdoc />
    public string GetDocument()
    {
        return string.Empty;
    }

    /// <inheritdoc />
    public string GetDocument(By by)
    {
        return string.Empty;
    }

    /// <inheritdoc />
    public void InvokeMenu(params string[] path)
    {
        MenuCalls.Add((path, Timeout: null));
    }

    /// <inheritdoc />
    public void InvokeMenu(string[] path, TimeSpan timeout)
    {
        MenuCalls.Add((path, timeout));
    }

    /// <summary>
    /// Finds the control of the test.
    /// </summary>
    /// <param name="by">The locator a plugin searches with.</param>
    /// <returns>The control.</returns>
    /// <exception cref="NoSuchElementException">Thrown for any other locator.</exception>
    IWebElement ISearchContext.FindElement(By by)
    {
        if (by.Value == ControlLocator)
        {
            return Control;
        }

        // Report any other locator as missing, the way a real driver does.
        var message = $"No simulated Swing control has the locator '{by.Value}'.";
        throw new NoSuchElementException(message);
    }

    // Creates the empty session the simulator needs to start.
    private static SessionModel NewSession()
    {
        return new SessionModel
        {
            Capabilities = new CapabilitiesModel
            {
                AlwaysMatch = new Dictionary<string, object>()
            }
        };
    }
    #endregion
}
