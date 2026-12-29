using G4.WebDriver.Remote;
using G4.WebDriver.Remote.Swing;
using G4.WebDriver.Simulator;

using System;
using System.Collections.Generic;

namespace G4.UnitTests.Framework;

/// <summary>
/// Represents a simulated Swing control that records the Swing commands a plugin sends to it.
/// </summary>
/// <remarks>
/// Nothing is sent to a server. A command that finds a control returns this element, so a test reads every call in one
/// list. Create one instance per test, because the list is never cleared.
/// </remarks>
/// <param name="parent">The simulator driver that owns the element.</param>
public class SwingSimulatorElement(SimulatorDriver parent) : SimulatorElement(parent), ISwingElement, IWebElement
{
    #region *** Properties   ***
    /// <summary>
    /// Gets the commands the element received, in call order, each with its arguments as passed.
    /// </summary>
    public IList<(string Command, object[] Arguments)> Calls { get; } = [];
    #endregion

    #region *** Methods      ***
    /// <inheritdoc />
    public void CloseFrame()
    {
        Calls.Add((nameof(CloseFrame), []));
    }

    /// <inheritdoc />
    public void CloseNode()
    {
        Calls.Add((nameof(CloseNode), []));
    }

    /// <inheritdoc />
    public void ExpandNode()
    {
        Calls.Add((nameof(ExpandNode), []));
    }

    /// <inheritdoc />
    public IWebElement FindCell(IDictionary<string, string> where, string column)
    {
        Calls.Add((nameof(FindCell), [where, column]));

        return this;
    }

    /// <inheritdoc />
    public IWebElement FindCell(int row, int column)
    {
        Calls.Add((nameof(FindCell), [row, column]));

        return this;
    }

    /// <inheritdoc />
    public IWebElement FindCell(int row, string column)
    {
        Calls.Add((nameof(FindCell), [row, column]));

        return this;
    }

    /// <inheritdoc />
    public IWebElement FindItem(int index)
    {
        Calls.Add((nameof(FindItem), [index]));

        return this;
    }

    /// <inheritdoc />
    public IWebElement FindItem(string text)
    {
        Calls.Add((nameof(FindItem), [text]));

        return this;
    }

    /// <inheritdoc />
    public IWebElement FindNode(params string[] path)
    {
        Calls.Add((nameof(FindNode), [path]));

        return this;
    }

    /// <inheritdoc />
    public IWebElement FindNode(string[] path, TimeSpan timeout)
    {
        Calls.Add((nameof(FindNode), [path, timeout]));

        return this;
    }

    /// <inheritdoc />
    public object GetPropertyValue(string name)
    {
        Calls.Add((nameof(GetPropertyValue), [name]));

        return null;
    }

    /// <inheritdoc />
    public void InvokeContextMenu(params string[] path)
    {
        Calls.Add((nameof(InvokeContextMenu), [path]));
    }

    /// <inheritdoc />
    public void InvokeContextMenu(string[] path, TimeSpan timeout)
    {
        Calls.Add((nameof(InvokeContextMenu), [path, timeout]));
    }

    /// <inheritdoc />
    public void InvokeMenu(params string[] path)
    {
        Calls.Add((nameof(InvokeMenu), [path]));
    }

    /// <inheritdoc />
    public void InvokeMenu(string[] path, TimeSpan timeout)
    {
        Calls.Add((nameof(InvokeMenu), [path, timeout]));
    }

    /// <inheritdoc />
    public object InvokeMethod(string method, params object[] arguments)
    {
        Calls.Add((nameof(InvokeMethod), [method, arguments]));

        return null;
    }

    /// <inheritdoc />
    public void RestoreFrame()
    {
        Calls.Add((nameof(RestoreFrame), []));
    }

    /// <inheritdoc />
    public void SetFiles(params string[] paths)
    {
        Calls.Add((nameof(SetFiles), [paths]));
    }

    /// <inheritdoc />
    public void SetFrameActive()
    {
        Calls.Add((nameof(SetFrameActive), []));
    }

    /// <inheritdoc />
    public void SetFrameMaximized()
    {
        Calls.Add((nameof(SetFrameMaximized), []));
    }

    /// <inheritdoc />
    public void SetProperty(string name, object value)
    {
        Calls.Add((nameof(SetProperty), [name, value]));
    }

    /// <inheritdoc />
    IWebElement IWebElement.Clear()
    {
        // Record the command, so a test sees that the old text goes before the new one comes.
        Calls.Add((nameof(Clear), []));

        return this;
    }

    /// <inheritdoc />
    void IWebElement.SendKeys(string text)
    {
        // Record the text as the control receives it.
        Calls.Add((nameof(SendKeys), [text]));
    }
    #endregion
}
