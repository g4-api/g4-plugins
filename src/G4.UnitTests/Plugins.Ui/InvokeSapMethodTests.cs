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
    [TestCategory("InvokeSapMethod")]
    [TestCategory("UnitTest")]
    public class InvokeSapMethodTests : TestBase
    {
        // The locator of the SAP grid control the tests call methods on, in the form the recorder writes it.
        private const string ControlLocator =
            "//GuiShell[@id='/app/con[0]/ses[0]/wnd[0]/usr/cntlGRID/shellcont/shell']";

        // The SAP GUI Scripting identifier of the grid control behind ControlLocator.
        private const string ControlId = "/app/con[0]/ses[0]/wnd[0]/usr/cntlGRID/shellcont/shell";

        // The locator of an element that exists but is not a SAP control.
        private const string PlainLocator = "//plain";

        [TestMethod(DisplayName = "Verify that InvokeSapMethod calls the method with the JSON arguments in order, " +
            "keeping the number a number and the text a text.")]
        public void InvokeSapMethodArgumentsTest()
        {
            // Arrange: the rule the recorder writes for a grid cell selection.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:setCurrentCell --Arguments:[1,\"MATNR\"]}}");

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: one call reached the control, with the whole number first and the text second.
            var (method, arguments) = GetControl(driver).MethodCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "setCurrentCell", actual: method);
            Assert.HasCount(expected: 2, collection: arguments);
            Assert.AreEqual(expected: 1, actual: arguments[0]);
            Assert.AreEqual(expected: "MATNR", actual: arguments[1]);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod decodes Base64 arguments before reading them, " +
            "including text that holds whitespace followed by two dashes.")]
        public void InvokeSapMethodBase64ArgumentsTest()
        {
            // Arrange: arguments the rule argument cannot carry as plain text, encoded as the recorder encodes them.
            const string json = "[1,\"keep --Force:this\",true]";
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:setText --Arguments:" + json.ConvertToBase64() + " --Base64}}");

            // Act: run the plugin with the Base64 switch.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: the decoded values arrive in order with their JSON types.
            var (method, arguments) = GetControl(driver).MethodCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "setText", actual: method);
            Assert.HasCount(expected: 3, collection: arguments);
            Assert.AreEqual(expected: 1, actual: arguments[0]);
            Assert.AreEqual(expected: "keep --Force:this", actual: arguments[1]);
            Assert.IsInstanceOfType<bool>(arguments[2]);
            Assert.IsTrue((bool)arguments[2]);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod resolves the macros of Base64 arguments after " +
            "decoding them.")]
        public void InvokeSapMethodBase64MacroTest()
        {
            // Arrange: an encoded argument whose macro the engine cannot see while it is encoded.
            const string json = "[\"{{$Convert-Number --Number:255 --To:Hex --Case:Upper}}\"]";
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:setText --Arguments:" + json.ConvertToBase64() + " --Base64}}");

            // Act: run the plugin with the Base64 switch.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: the control received the macro result as text.
            var (_, arguments) = GetControl(driver).MethodCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "FF", actual: arguments.Single());
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod with the Base64 switch and no arguments calls the " +
            "method without arguments.")]
        public void InvokeSapMethodBase64WithoutArgumentsTest()
        {
            // Arrange: a method without arguments, with a Base64 switch that has nothing to decode.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:clearSelection --Base64}}");

            // Act: run the plugin with the Base64 switch.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: the method was called once with no arguments.
            var (method, arguments) = GetControl(driver).MethodCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "clearSelection", actual: method);
            Assert.IsEmpty(arguments);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod waits for the SAP control and fails without " +
            "calling a method when the control is not found.")]
        public void InvokeSapMethodElementNotFoundTest()
        {
            // Arrange: a locator the simulated SAP session does not know.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:clearSelection}}");
            rule.OnElement = "//GuiShell[@id='missing']";

            // Act and Assert: the lookup fails with the driver's timeout.
            Assert.Throws<WebDriverTimeoutException>(() => Invoke<InvokeSapMethod>(driver, rule));

            // Assert: no method reached any control.
            Assert.IsEmpty(GetControl(driver).MethodCalls);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod reports invalid Base64 and calls nothing.")]
        #region *** Data Set ***
        [DataRow("not-base64!")]
        [DataRow("WzEsIk1BVE5SIg==")]
        #endregion
        public void InvokeSapMethodInvalidBase64Test(string encoded)
        {
            // Arrange: text that is not Base64, or Base64 of JSON that is cut short.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:setCurrentCell --Arguments:" + encoded + " --Base64}}");

            // Act: run the plugin with the Base64 switch.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: the failure names the plugin and the parameter, and no method reached the control.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<FormatException>(exception);
            Assert.Contains(substring: nameof(InvokeSapMethod), value: exception.Message);
            Assert.Contains(substring: "Arguments", value: exception.Message);
            Assert.IsEmpty(GetControl(driver).MethodCalls);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod reports arguments that are not a JSON array of " +
            "plain values and calls nothing.")]
        #region *** Data Set ***
        [DataRow("[1,")]
        [DataRow("MATNR")]
        [DataRow("\"MATNR\"")]
        [DataRow("{\"row\":1}")]
        [DataRow("[[1]]")]
        [DataRow("[{\"row\":1}]")]
        #endregion
        public void InvokeSapMethodInvalidJsonTest(string json)
        {
            // Arrange: an Arguments value that is broken JSON, not an array, or an array of nested values.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:setCurrentCell --Arguments:" + json + "}}");

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: the failure names the plugin and the parameter, and no method reached the control.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<FormatException>(exception);
            Assert.Contains(substring: nameof(InvokeSapMethod), value: exception.Message);
            Assert.Contains(substring: "Arguments", value: exception.Message);
            Assert.IsEmpty(GetControl(driver).MethodCalls);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod reports a driver that is not the SAP driver and " +
            "calls nothing.")]
        public void InvokeSapMethodNotSapDriverTest()
        {
            // Arrange: a valid rule on the plain simulator driver, which is not a SAP driver.
            var rule = NewRule(argument: "{{$ --Method:setCurrentCell --Arguments:[1,\"MATNR\"]}}");

            // Act: run the plugin on the plain simulator.
            var plugin = Invoke<InvokeSapMethod>(rule).Plugin;

            // Assert: exactly one failure names the plugin, the required driver and the driver in use.
            var exception = plugin.Exceptions.Single().Exception;
            Assert.IsInstanceOfType<NotSupportedException>(exception);
            Assert.Contains(substring: nameof(InvokeSapMethod), value: exception.Message);
            Assert.Contains(substring: "SapDriver", value: exception.Message);
            Assert.Contains(substring: nameof(SimulatorDriver), value: exception.Message);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod addresses a plain element of a SAP session through " +
            "the SAP method command.")]
        public void InvokeSapMethodPlainElementTest()
        {
            // Arrange: a SAP session that finds a plain element, the way the engine finds elements on the real driver.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:clearSelection}}");
            rule.OnElement = PlainLocator;

            // Act: run the plugin on the plain element. The simulator knows no SAP commands, so the command the
            // plugin sends surfaces by name.
            var exception = Assert.Throws<NotSupportedException>(
                () => Invoke<InvokeSapMethod>(driver, rule)
            );

            // Assert: the plugin sent the SAP method command for the plain element and left the other control alone.
            Assert.Contains(substring: "InvokeSapElementMethod", value: exception.Message);
            Assert.IsEmpty(GetControl(driver).MethodCalls);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod keeps the JSON type of every argument.")]
        public void InvokeSapMethodTypedArgumentsTest()
        {
            // Arrange: one argument of every plain JSON type, including a whole number too large for 32 bits.
            const string json = "[1,1.5,true,false,null,\"0\",3000000000,\"***\"]";
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:setValues --Arguments:" + json + "}}");

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: whole numbers stay whole numbers, a fraction is a double, and text stays text.
            object[] expected = [1, 1.5D, true, false, null, "0", 3000000000L, "***"];
            var (_, arguments) = GetControl(driver).MethodCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreSequenceEqual(expected, actual: arguments);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod calls the method without arguments when the rule " +
            "has no Arguments parameter.")]
        public void InvokeSapMethodWithoutArgumentsTest()
        {
            // Arrange: the rule the recorder writes for a method that takes no arguments.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:clearSelection}}");

            // Act: run the plugin on the simulated SAP session.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: the method was called once with no arguments.
            var (method, arguments) = GetControl(driver).MethodCalls.Single();
            Assert.IsEmpty(plugin.Exceptions);
            Assert.AreEqual(expected: "clearSelection", actual: method);
            Assert.IsEmpty(arguments);
        }

        [TestMethod(DisplayName = "Verify that InvokeSapMethod reports a rule without OnElement and calls nothing.")]
        public void InvokeSapMethodWithoutElementTest()
        {
            // Arrange: a rule that names a method but no SAP control.
            var driver = NewDriver();
            var rule = NewRule(argument: "{{$ --Method:clearSelection}}");
            rule.OnElement = string.Empty;

            // Act: run the plugin without a target.
            var plugin = Invoke<InvokeSapMethod>(driver, rule).Plugin;

            // Assert: a failure is reported and no method reached the control.
            Assert.IsNotEmpty(plugin.Exceptions);
            Assert.IsEmpty(GetControl(driver).MethodCalls);
        }

        [TestMethod(DisplayName = "Verify that the InvokeSapMethod plugin manifest complies with the expected " +
            "structure and content.")]
        public override void ManifestComplianceTest()
        {
            // Assert: the embedded manifest resolves through the SAP resource namespace and satisfies G4 validation.
            AssertManifest<InvokeSapMethod>();
        }

        [TestMethod(DisplayName = "Verify that the InvokeSapMethod plugin is registered and can be created.")]
        public override void NewPluginTest()
        {
            // Assert: plugin discovery can instantiate the action from its setup-model constructor.
            AssertPlugin<InvokeSapMethod>();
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

        // Creates an InvokeSapMethod rule on the grid control with the given argument.
        private static ActionRuleModel NewRule(string argument)
        {
            return new ActionRuleModel
            {
                Argument = argument,
                OnElement = ControlLocator,
                PluginName = nameof(InvokeSapMethod)
            };
        }
    }
}
