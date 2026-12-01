using G4.Models;
using G4.Plugins.Ui.Actions.Sap;
using G4.UnitTests.Framework;
using G4.WebDriver.Exceptions;
using G4.WebDriver.Extensions;
using G4.WebDriver.Models;
using G4.WebDriver.Simulator;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Linq;

namespace G4.UnitTests.Plugins.Ui
{
    [TestClass]
    [TestCategory("SendSapVirtualKey")]
    [TestCategory("UnitTest")]
    public class SendSapVirtualKeyTests : TestBase
    {
        // The locator of the SAP main window, in the form the recorder writes it.
        private const string WindowLocator = "//GuiMainWindow[@id='/app/con[0]/ses[0]/wnd[0]']";

        // The locator of a button inside a SAP popup window, which belongs to the window wnd[1].
        private const string PopupControlLocator = "//GuiButton[@id='/app/con[0]/ses[0]/wnd[1]/usr/btnOK']";

        // The locator of a SAP session node, whose identifier holds no window segment.
        private const string SessionLocator = "//GuiSession[@id='/app/con[0]/ses[0]']";

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey ignores an inherited context element and sends " +
            "the key to the current window when the rule has no OnElement.")]
        public void SendSapVirtualKeyContextElementTest()
        {
            // Arrange: a rule without OnElement that runs with a context element, as inside a loop.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Key:0}}", onElement: string.Empty);

            // Act: run the plugin with an inherited element.
            var plugin = Invoke<SendSapVirtualKey>(
                driver,
                rule,
                By.Custom.Positive()
            ).Plugin;

            // Assert: the key went to the current window, not to a window derived from the inherited element.
            var (virtualKey, window, isCurrentWindow) = driver.VirtualKeyCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: 0, actual: virtualKey);
            Assert.IsNull(window);
            Assert.IsTrue(isCurrentWindow);
        }

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey sends the key to the window that owns the " +
            "located control.")]
        public void SendSapVirtualKeyControlWindowTest()
        {
            // Arrange: a rule that targets a button inside the popup window wnd[1].
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Key:0}}", onElement: PopupControlLocator);

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<SendSapVirtualKey>(driver, rule).Plugin;

            // Assert: the key went to the popup window by its name.
            var (virtualKey, window, isCurrentWindow) = driver.VirtualKeyCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: 0, actual: virtualKey);
            Assert.AreEqual(expected: "wnd[1]", actual: window);
            Assert.IsFalse(isCurrentWindow);
        }

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey sends the key to the current window when the " +
            "rule has no OnElement.")]
        public void SendSapVirtualKeyCurrentWindowTest()
        {
            // Arrange: the Back key without a window, as a hand-written rule sends it.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Key:3}}", onElement: string.Empty);

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<SendSapVirtualKey>(driver, rule).Plugin;

            // Assert: key 3 was sent once, without a window name.
            var (virtualKey, window, isCurrentWindow) = driver.VirtualKeyCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: 3, actual: virtualKey);
            Assert.IsNull(window);
            Assert.IsTrue(isCurrentWindow);
        }

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey waits for the window and fails without sending " +
            "a key when the window is not found.")]
        public void SendSapVirtualKeyElementNotFoundTest()
        {
            // Arrange: a window locator the simulated SAP session does not know.
            var driver = NewDriver();
            var rule = NewRule(
                argument: "{{$ --Key:0}}",
                onElement: "//GuiMainWindow[@id='missing']"
            );

            // Act and Assert: the lookup fails with the driver's timeout.
            Assert.Throws<WebDriverTimeoutException>(() => Invoke<SendSapVirtualKey>(driver, rule));

            // Assert: no key was sent.
            Assert.IsEmpty(driver.VirtualKeyCalls);
        }

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey reports a Key that is not a whole number and " +
            "sends nothing.")]
        #region *** Data Set ***
        [DataRow("Enter")]
        [DataRow("1.5")]
        #endregion
        public void SendSapVirtualKeyInvalidKeyTest(string key)
        {
            // Arrange: a key name or a fraction where the SAP virtual key number belongs.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Key:" + key + "}}", onElement: WindowLocator);

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<SendSapVirtualKey>(driver, rule).Plugin;

            // Assert: the failure names the plugin and the parameter, and no key was sent.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<FormatException>(exception);
            Assert.Contains(substring: nameof(SendSapVirtualKey), value: exception.Message);
            Assert.Contains(substring: "Key", value: exception.Message);
            Assert.IsEmpty(driver.VirtualKeyCalls);
        }

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey reports a driver that is not the SAP driver and " +
            "sends nothing.")]
        public void SendSapVirtualKeyNotSapDriverTest()
        {
            // Arrange: a valid rule on the plain simulator driver, which is not a SAP driver.
            var rule = NewRule(argument: "{{$ --Key:0}}", onElement: string.Empty);

            // Act: run the plugin on the plain simulator.
            var plugin = Invoke<SendSapVirtualKey>(rule).Plugin;

            // Assert: exactly one failure names the plugin, the required driver and the driver in use.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<NotSupportedException>(exception);
            Assert.Contains(substring: nameof(SendSapVirtualKey), value: exception.Message);
            Assert.Contains(substring: "SapDriver", value: exception.Message);
            Assert.Contains(substring: nameof(SimulatorDriver), value: exception.Message);
        }

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey reports an element that belongs to no SAP window " +
            "and sends nothing.")]
        public void SendSapVirtualKeyNoWindowTest()
        {
            // Arrange: a rule that targets the SAP session node, which is above every window.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Key:0}}", onElement: SessionLocator);

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<SendSapVirtualKey>(driver, rule).Plugin;

            // Assert: the failure names the plugin, and the key did not fall back to the current window.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<NoSuchWindowException>(exception);
            Assert.Contains(substring: nameof(SendSapVirtualKey), value: exception.Message);
            Assert.IsEmpty(driver.VirtualKeyCalls);
        }

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey sends the key to the window the rule locates.")]
        public void SendSapVirtualKeyWindowTest()
        {
            // Arrange: the rule the recorder writes for Enter on the main window.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Key:0}}", onElement: WindowLocator);

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<SendSapVirtualKey>(driver, rule).Plugin;

            // Assert: key 0 was sent once, to the main window by its name.
            var (virtualKey, window, isCurrentWindow) = driver.VirtualKeyCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: 0, actual: virtualKey);
            Assert.AreEqual(expected: "wnd[0]", actual: window);
            Assert.IsFalse(isCurrentWindow);
        }

        [TestMethod(DisplayName = "Verify that SendSapVirtualKey reports a rule without a Key and sends nothing.")]
        public void SendSapVirtualKeyWithoutKeyTest()
        {
            // Arrange: a rule that names a window but no key.
            var driver = NewDriver();
            var rule = NewRule(argument: string.Empty, onElement: WindowLocator);

            // Act: run the plugin without a key.
            var plugin = Invoke<SendSapVirtualKey>(driver, rule).Plugin;

            // Assert: a failure is reported and no key was sent.
            Assert.IsNotEmpty(plugin.Exceptions);
            Assert.IsEmpty(driver.VirtualKeyCalls);
        }

        [TestMethod(DisplayName = "Verify that the SendSapVirtualKey plugin manifest complies with the expected " +
            "structure and content.")]
        public override void ManifestComplianceTest()
        {
            // Assert: the embedded manifest resolves through the SAP resource namespace and satisfies G4 validation.
            AssertManifest<SendSapVirtualKey>();
        }

        [TestMethod(DisplayName = "Verify that the SendSapVirtualKey plugin is registered and can be created.")]
        public override void NewPluginTest()
        {
            // Assert: plugin discovery can instantiate the action from its setup-model constructor.
            AssertPlugin<SendSapVirtualKey>();
        }

        // Creates a simulated SAP session that finds the main window, a button of a popup window, and the session
        // node. Every test gets its own driver, so recorded keys never leak between tests.
        private static SapSimulatorDriver NewDriver()
        {
            // Register each element under the locator a rule uses, with the SAP identifier the locator names.
            const string sessionId = "/app/con[0]/ses[0]";
            var driver = new SapSimulatorDriver();
            driver.Elements[WindowLocator] = new SapSimulatorElement(
                parent: driver,
                sapId: sessionId + "/wnd[0]"
            );
            driver.Elements[PopupControlLocator] = new SapSimulatorElement(
                parent: driver,
                sapId: sessionId + "/wnd[1]/usr/btnOK"
            );
            driver.Elements[SessionLocator] = new SapSimulatorElement(
                parent: driver,
                sapId: sessionId
            );

            return driver;
        }

        // Creates a SendSapVirtualKey rule with the given argument and window locator; an empty locator targets
        // the current window.
        private static ActionRuleModel NewRule(string argument, string onElement)
        {
            return new ActionRuleModel
            {
                Argument = argument,
                OnElement = onElement,
                PluginName = nameof(SendSapVirtualKey)
            };
        }
    }
}
