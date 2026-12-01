using G4.WebDriver.Exceptions;
using G4.WebDriver.Models;
using G4.WebDriver.Remote;
using G4.WebDriver.Remote.Sap;
using G4.WebDriver.Remote.Sap.Models;
using G4.WebDriver.Simulator;

using System;
using System.Collections.Generic;

namespace G4.UnitTests.Framework
{
    /// <summary>
    /// Represents a simulated SAP driver that records the SAP session commands a plugin sends.
    /// </summary>
    /// <remarks>
    /// The driver is a simulator driver, so the test framework accepts it wherever it accepts a simulator, and it
    /// adds the SAP members of <see cref="ISapDriver"/>. Nothing is sent to a server: each virtual key is appended
    /// to a list the test reads back. It re-implements the element lookup, so a plugin that searches through the
    /// driver interface receives the elements the test registered instead of random simulator elements. Create one
    /// instance per test, because the recorded calls are never cleared.
    /// </remarks>
    public class SapSimulatorDriver : SimulatorDriver, ISapDriver, ISearchContext
    {
        #region *** Constructors ***
        /// <summary>
        /// Initializes a new instance of the <see cref="SapSimulatorDriver"/> class with an empty session and no
        /// registered elements.
        /// </summary>
        public SapSimulatorDriver()
            : base(sessionModel: NewSession())
        { }
        #endregion

        #region *** Properties   ***
        /// <summary>
        /// Gets the elements the driver finds, keyed by the exact locator value a rule uses in <c>onElement</c>.
        /// </summary>
        /// <remarks>A locator that is not registered is reported as an element that does not exist.</remarks>
        public IDictionary<string, IWebElement> Elements { get; } =
            new Dictionary<string, IWebElement>(StringComparer.Ordinal);

        /// <summary>
        /// Gets the virtual keys the driver received, in call order.
        /// </summary>
        /// <remarks>
        /// <c>IsCurrentWindow</c> is true when the key was sent without a window name; <c>Window</c> is then null.
        /// </remarks>
        public IList<(int VirtualKey, string Window, bool IsCurrentWindow)> VirtualKeyCalls { get; } = [];
        #endregion

        #region *** Methods      ***
        /// <inheritdoc />
        public string GetDocument()
        {
            // The simulated session has no SAP object tree; an empty document keeps callers running.
            return string.Empty;
        }

        /// <inheritdoc />
        public string GetDocument(By by)
        {
            // The simulated session has no SAP object tree; an empty document keeps callers running.
            return string.Empty;
        }

        /// <inheritdoc />
        public SapStatusBarModel GetStatusBar()
        {
            // The simulated session shows no status message.
            return new SapStatusBarModel();
        }

        /// <inheritdoc />
        public void SendVirtualKey(int virtualKey)
        {
            // Record the key as sent to the current window, so a test can tell it from a named window.
            VirtualKeyCalls.Add((virtualKey, Window: null, IsCurrentWindow: true));
        }

        /// <inheritdoc />
        public void SendVirtualKey(int virtualKey, string window)
        {
            // Record the key with the window name the plugin resolved.
            VirtualKeyCalls.Add((virtualKey, window, IsCurrentWindow: false));
        }

        /// <summary>
        /// Finds the element registered for the locator value.
        /// </summary>
        /// <param name="by">The locator a plugin searches with.</param>
        /// <returns>The registered element.</returns>
        /// <exception cref="NoSuchElementException">Thrown when no element is registered for the locator.</exception>
        IWebElement ISearchContext.FindElement(By by)
        {
            // Return the element the test registered for this exact locator.
            if (Elements.TryGetValue(key: by.Value, value: out var element))
            {
                return element;
            }

            // Report any other locator as missing, the way a real driver reports an element that is not on screen.
            var message = $"No simulated SAP element is registered for the locator '{by.Value}'.";
            throw new NoSuchElementException(message);
        }

        // Creates the empty session the simulator needs to start; the SAP tests use no capabilities.
        private static SessionModel NewSession()
        {
            // Give the simulator a capabilities object so it starts without a null check failing.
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
}
