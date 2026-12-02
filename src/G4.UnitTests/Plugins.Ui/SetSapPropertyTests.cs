using G4.Extensions;
using G4.Models;
using G4.Plugins.Ui.Actions.Sap;
using G4.UnitTests.Framework;
using G4.WebDriver.Exceptions;
using G4.WebDriver.Simulator;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Linq;

namespace G4.UnitTests.Plugins.Ui
{
    [TestClass]
    [TestCategory("SetSapProperty")]
    [TestCategory("UnitTest")]
    public class SetSapPropertyTests : TestBase
    {
        // The locator of the SAP grid control the tests set properties on, in the form the recorder writes it.
        private const string ControlLocator =
            "//GuiShell[@id='/app/con[0]/ses[0]/wnd[0]/usr/cntlGRID/shellcont/shell']";

        // The SAP GUI Scripting identifier of the grid control behind ControlLocator.
        private const string ControlId = "/app/con[0]/ses[0]/wnd[0]/usr/cntlGRID/shellcont/shell";

        // The locator of an element that exists but is not a SAP control.
        private const string PlainLocator = "//plain";

        [TestMethod(DisplayName = "Verify that SetSapProperty resolves the macros of a Base64 value after " +
            "decoding it.")]
        public void SetSapPropertyBase64MacroTest()
        {
            // Arrange: an encoded value whose macro the engine cannot see while it is encoded.
            const string json = "\"{{$Convert-Number --Number:255 --To:Hex --Case:Upper}}\"";
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:text --Value:" + json.ConvertToBase64() + " --Base64}}");

            // Act: run the plugin with the Base64 switch.
            var plugin = Invoke<SetSapProperty>(driver, rule).Plugin;

            // Assert: the property received the macro result as text.
            var (_, value) = GetControl(driver).PropertyCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "FF", actual: value);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty decodes a Base64 value before reading it and " +
            "keeps its JSON type.")]
        #region *** Data Set ***
        [DataRow("\"0\"", "0")]
        [DataRow("true", true)]
        [DataRow("7", 7)]
        [DataRow("\"keep --Force:this\"", "keep --Force:this")]
        #endregion
        public void SetSapPropertyBase64ValueTest(string json, object expected)
        {
            // Arrange: the JSON value encoded as the recorder encodes a value the rule argument cannot carry.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:selectedRows --Value:" + json.ConvertToBase64() + " --Base64}}");

            // Act: run the plugin with the Base64 switch.
            var plugin = Invoke<SetSapProperty>(driver, rule).Plugin;

            // Assert: the decoded value reached the property with the type its JSON had.
            var (name, value) = GetControl(driver).PropertyCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "selectedRows", actual: name);
            Assert.AreEqual(expected, actual: value);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty waits for the SAP control and fails without " +
            "setting a property when the control is not found.")]
        public void SetSapPropertyElementNotFoundTest()
        {
            // Arrange: a locator the simulated SAP session does not know.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:selectedRows --Value:\"0\"}}");
            rule.OnElement = "//GuiShell[@id='missing']";

            // Act and Assert: the lookup fails with the driver's timeout.
            Assert.Throws<WebDriverTimeoutException>(() => Invoke<SetSapProperty>(driver, rule));

            // Assert: no property was set on any control.
            Assert.IsEmpty(GetControl(driver).PropertyCalls);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty reports invalid Base64 and sets nothing.")]
        #region *** Data Set ***
        [DataRow("not-base64!")]
        [DataRow("IjA=")]
        #endregion
        public void SetSapPropertyInvalidBase64Test(string encoded)
        {
            // Arrange: text that is not Base64, or Base64 of JSON text that is cut short.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:selectedRows --Value:" + encoded + " --Base64}}");

            // Act: run the plugin with the Base64 switch.
            var plugin = Invoke<SetSapProperty>(driver, rule).Plugin;

            // Assert: the failure names the plugin and the parameter, and no property was set.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<FormatException>(exception);
            Assert.Contains(substring: nameof(SetSapProperty), value: exception.Message);
            Assert.Contains(substring: "Value", value: exception.Message);
            Assert.IsEmpty(GetControl(driver).PropertyCalls);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty reports a value that is not one plain JSON value " +
            "and sets nothing.")]
        #region *** Data Set ***
        [DataRow("\"0")]
        [DataRow("MATNR")]
        [DataRow("***")]
        [DataRow("[1]")]
        [DataRow("{\"row\":1}")]
        #endregion
        public void SetSapPropertyInvalidJsonTest(string json)
        {
            // Arrange: a Value that is broken JSON, unquoted text, an array, or an object.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:selectedRows --Value:" + json + "}}");

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<SetSapProperty>(driver, rule).Plugin;

            // Assert: the failure names the plugin and the parameter, and no property was set.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<FormatException>(exception);
            Assert.Contains(substring: nameof(SetSapProperty), value: exception.Message);
            Assert.Contains(substring: "Value", value: exception.Message);
            Assert.IsEmpty(GetControl(driver).PropertyCalls);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty reports a driver that is not the SAP driver and " +
            "sets nothing.")]
        public void SetSapPropertyNotSapDriverTest()
        {
            // Arrange: a valid rule on the plain simulator driver, which is not a SAP driver.
            var rule = NewRule(argument: "{{$ --Name:selectedRows --Value:\"0\"}}");

            // Act: run the plugin on the plain simulator.
            var plugin = Invoke<SetSapProperty>(rule).Plugin;

            // Assert: exactly one failure names the plugin, the required driver and the driver in use.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<NotSupportedException>(exception);
            Assert.Contains(substring: nameof(SetSapProperty), value: exception.Message);
            Assert.Contains(substring: "SapDriver", value: exception.Message);
            Assert.Contains(substring: nameof(SimulatorDriver), value: exception.Message);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty addresses a plain element of a SAP session through " +
            "the SAP property command.")]
        public void SetSapPropertyPlainElementTest()
        {
            // Arrange: a SAP session that finds a plain element, the way the engine finds elements on the real driver.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:selectedRows --Value:\"0\"}}");
            rule.OnElement = PlainLocator;

            // Act: run the plugin on the plain element. The simulator knows no SAP commands, so the command the
            // plugin sends surfaces by name.
            var exception = Assert.Throws<NotSupportedException>(
                () => Invoke<SetSapProperty>(driver, rule)
            );

            // Assert: the plugin sent the SAP property command for the plain element and left the other control alone.
            Assert.Contains(substring: "SetSapElementProperty", value: exception.Message);
            Assert.IsEmpty(GetControl(driver).PropertyCalls);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty assigns a JSON null as a null value.")]
        public void SetSapPropertyNullValueTest()
        {
            // Arrange: the rule the recorder writes when the assigned value is absent.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:key --Value:null}}");

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<SetSapProperty>(driver, rule).Plugin;

            // Assert: the property was set once, to null.
            var (name, value) = GetControl(driver).PropertyCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "key", actual: name);
            Assert.IsNull(value);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty assigns the JSON value with its JSON type: text " +
            "stays text, whole numbers stay whole numbers and Booleans stay Booleans.")]
        #region *** Data Set ***
        [DataRow("\"0\"", "0")]
        [DataRow("true", true)]
        [DataRow("false", false)]
        [DataRow("0", 0)]
        [DataRow("12.5", 12.5D)]
        [DataRow("3000000000", 3000000000L)]
        [DataRow("\"***\"", "***")]
        [DataRow("\"two words\"", "two words")]
        #endregion
        public void SetSapPropertyValueTest(string json, object expected)
        {
            // Arrange: the rule the recorder writes, with the value as one JSON literal.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:selectedRows --Value:" + json + "}}");

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<SetSapProperty>(driver, rule).Plugin;

            // Assert: one assignment reached the control; boxed equality also proves the .NET type.
            var (name, value) = GetControl(driver).PropertyCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "selectedRows", actual: name);
            Assert.AreEqual(expected, actual: value);
        }

        [TestMethod(DisplayName = "Verify that SetSapProperty reports a rule without OnElement and sets nothing.")]
        public void SetSapPropertyWithoutElementTest()
        {
            // Arrange: a rule that names a property but no SAP control.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Name:selectedRows --Value:\"0\"}}");
            rule.OnElement = string.Empty;

            // Act: run the plugin without a target.
            var plugin = Invoke<SetSapProperty>(driver, rule).Plugin;

            // Assert: a failure is reported and no property was set.
            Assert.IsNotEmpty(plugin.Exceptions);
            Assert.IsEmpty(GetControl(driver).PropertyCalls);
        }

        [TestMethod(DisplayName = "Verify that the SetSapProperty plugin manifest complies with the expected " +
            "structure and content.")]
        public override void ManifestComplianceTest()
        {
            // Assert: the embedded manifest resolves through the SAP resource namespace and satisfies G4 validation.
            AssertManifest<SetSapProperty>();
        }

        [TestMethod(DisplayName = "Verify that the SetSapProperty plugin is registered and can be created.")]
        public override void NewPluginTest()
        {
            // Assert: plugin discovery can instantiate the action from its setup-model constructor.
            AssertPlugin<SetSapProperty>();
        }

        // Gets the simulated SAP grid control of a driver created by NewDriver, whose recorded calls the tests read.
        private static SapSimulatorElement GetControl(SapSimulatorDriver driver)
        {
            return (SapSimulatorElement)driver.Elements[ControlLocator];
        }

        // Creates a simulated SAP session that finds the grid control and one plain element. Every test gets its
        // own driver, so recorded calls never leak between tests.
        private static SapSimulatorDriver NewDriver()
        {
            // Register the SAP control the rules target and an element that has no SAP members.
            var driver = new SapSimulatorDriver();
            driver.Elements[ControlLocator] = new SapSimulatorElement(
                parent: driver,
                sapId: ControlId
            );
            driver.Elements[PlainLocator] = new SimulatorElement(parent: driver);

            return driver;
        }

        // Creates a SetSapProperty rule on the grid control with the given argument.
        private static ActionRuleModel NewRule(string argument)
        {
            return new ActionRuleModel
            {
                Argument = argument,
                OnElement = ControlLocator,
                PluginName = nameof(SetSapProperty)
            };
        }
    }
}
