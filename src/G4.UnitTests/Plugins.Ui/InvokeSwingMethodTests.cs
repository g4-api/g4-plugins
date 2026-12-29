using G4.Models;
using G4.Plugins.Ui.Actions.Swing;
using G4.UnitTests.Framework;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Linq;

namespace G4.UnitTests.Plugins.Ui;

[TestClass]
[TestCategory("InvokeSwingMethod")]
[TestCategory("UnitTest")]
public class InvokeSwingMethodTests : TestBase
{
    [TestMethod(DisplayName = "Verify that InvokeSwingMethod passes the arguments in order with their JSON types.")]
    public void InvokeSwingMethodArgumentsTest()
    {
        // Arrange: create a call with a number and a flag.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument: "{{$ --Method:changeSelection --Arguments:[2,true]}}");

        // Act: run the plugin.
        Invoke<InvokeSwingMethod>(driver, rule);

        // Assert: one call reached the control.
        object[] expected =
        [
            2,
            true
        ];
        var (command, arguments) = driver.Control.Calls.Single();
        Assert.AreEqual("InvokeMethod", command);
        Assert.AreEqual("changeSelection", arguments[0]);
        Assert.AreSequenceEqual(expected, (object[])arguments[1]);
    }

    [TestMethod(DisplayName = "Verify that InvokeSwingMethod calls a method without arguments.")]
    public void InvokeSwingMethodWithoutArgumentsTest()
    {
        // Arrange: create a call without the Arguments parameter.
        var driver = new SwingSimulatorDriver();

        // Act: run the plugin.
        Invoke<InvokeSwingMethod>(driver, NewRule(argument: "{{$ --Method:selectAll}}"));

        // Assert: the list of arguments is empty.
        var (_, arguments) = driver.Control.Calls.Single();
        Assert.AreEqual("selectAll", arguments[0]);
        Assert.IsEmpty((object[])arguments[1]);
    }

    [TestMethod(DisplayName = "Verify that InvokeSwingMethod refuses arguments that are not a JSON array of plain values and sends nothing.")]
    #region *** Data Set ***
    [DataRow("{{$ --Method:select --Arguments:[1,}}")]
    [DataRow("{{$ --Method:select --Arguments:1}}")]
    [DataRow("{{$ --Method:select --Arguments:[[1]]}}")]
    #endregion
    public void InvokeSwingMethodInvalidValueTest(string argument)
    {
        // Arrange: create the rule with the wrong value.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument);

        // Act: run the plugin.
        var exception = Assert.Throws<FormatException>(
            () => Invoke<InvokeSwingMethod>(driver, rule)
        );

        // Assert: the reported message names the parameter, and the control received nothing.
        Assert.StartsWith("The ", exception.Message);
        Assert.Contains(" parameter is not a ", exception.Message);
        Assert.IsEmpty(driver.Control.Calls);
    }

    [TestMethod(DisplayName = "Verify that InvokeSwingMethod refuses a session of another driver.")]
    public void InvokeSwingMethodOtherDriverTest()
    {
        // Arrange: create a valid rule.
        var rule = NewRule(argument: "{{$ --Method:selectAll}}");

        // Act: run it on the plain simulator.
        var exception = Assert.Throws<NotSupportedException>(() => Invoke<InvokeSwingMethod>(rule));

        // Assert: the message names the driver the rule needs.
        Assert.Contains("SwingDriver", exception.Message);
    }

    [TestMethod(DisplayName = "Verify that the InvokeSwingMethod plugin manifest complies with the expected structure and content.")]
    public override void ManifestComplianceTest()
    {
        // Assert: the embedded manifest is found and satisfies the G4 validation.
        AssertManifest<InvokeSwingMethod>();
    }

    [TestMethod(DisplayName = "Verify that the InvokeSwingMethod plugin is registered and can be created.")]
    public override void NewPluginTest()
    {
        // Assert: plugin discovery creates the action.
        AssertPlugin<InvokeSwingMethod>();
    }

    // Creates a rule on the control of the simulated driver.
    private static ActionRuleModel NewRule(string argument)
    {
        return new ActionRuleModel
        {
            Argument = argument,
            OnElement = SwingSimulatorDriver.ControlLocator,
            PluginName = nameof(InvokeSwingMethod)
        };
    }
}
