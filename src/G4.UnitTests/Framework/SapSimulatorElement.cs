using G4.WebDriver.Remote.Sap;
using G4.WebDriver.Simulator;

using System.Collections.Generic;

namespace G4.UnitTests.Framework
{
    /// <summary>
    /// Represents a simulated SAP GUI control that records the SAP GUI Scripting calls a plugin makes on it.
    /// </summary>
    /// <remarks>
    /// The element is a simulator element, so every W3C element command keeps its simulated behavior, and it adds
    /// the SAP members of <see cref="ISapElement"/>. Nothing is sent to a server: each call is appended to a list
    /// the test reads back, in call order. Create one instance per test, because the lists are never cleared.
    /// </remarks>
    public class SapSimulatorElement : SimulatorElement, ISapElement
    {
        #region *** Constructors ***
        /// <summary>
        /// Initializes a new instance of the <see cref="SapSimulatorElement"/> class with its SAP identifier.
        /// </summary>
        /// <param name="parent">The simulator driver that owns the element.</param>
        /// <param name="sapId">
        /// The SAP GUI Scripting identifier returned as the <c>id</c> attribute, such as
        /// <c>/app/con[0]/ses[0]/wnd[0]</c>.
        /// </param>
        public SapSimulatorElement(SimulatorDriver parent, string sapId)
            : base(parent)
        {
            // Expose the SAP identifier the way the SAP driver server does, as the id attribute.
            Attributes["id"] = sapId;
        }
        #endregion

        #region *** Properties   ***
        /// <summary>
        /// Gets the method calls the element received, in call order, each with its arguments as passed.
        /// </summary>
        public IList<(string Method, object[] Arguments)> MethodCalls { get; } = [];

        /// <summary>
        /// Gets the property assignments the element received, in call order, each with its value as passed.
        /// </summary>
        public IList<(string Name, object Value)> PropertyCalls { get; } = [];
        #endregion

        #region *** Methods      ***
        /// <inheritdoc />
        public object InvokeMethod(string method, params object[] arguments)
        {
            // Record the call instead of sending it, so a test can assert the method, the order and the types.
            MethodCalls.Add((method, arguments));

            // A simulated method returns nothing, like a SAP method without a result.
            return null;
        }

        /// <inheritdoc />
        public void SetProperty(string name, object value)
        {
            // Record the assignment instead of sending it, so a test can assert the name and the value type.
            PropertyCalls.Add((name, value));
        }
        #endregion
    }
}
