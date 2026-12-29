using G4.Models;
using G4.Plugins.Ui.Actions.Swing;
using G4.UnitTests.Framework;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Linq;

namespace G4.UnitTests.Plugins.Ui;

[TestClass]
[TestCategory("SetSwingProperty")]
[TestCategory("UnitTest")]
public class SetSwingPropertyTests : TestBase
{
    [TestMethod(DisplayName = "Verify that SetSwingProperty writes a number and a flag with their JSON type.")]
    #region *** Data Set ***
    [DataRow("70", 70)]
    [DataRow("true", true)]
    #endregion
    public void SetSwingPropertyValueTest(string json, object expected)
    {
        // Arrange: create a rule for one property.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument: "{{$ --Name:value --Value:" + json + "}}");

        // Act: run the plugin.
        Invoke<SetSwingProperty>(driver, rule);

        // Assert: one write reached the control.
        var (command, arguments) = driver.Control.Calls.Single();
        Assert.AreEqual("SetProperty", command);
        Assert.AreEqual("value", arguments[0]);
        Assert.AreEqual(expected, arguments[1]);
    }

    [TestMethod(DisplayName = "Verify that SetSwingProperty refuses a value that is not one plain JSON value and sends nothing.")]
    #region *** Data Set ***
    [DataRow("{{$ --Name:value --Value:seventy}}")]
    [DataRow("{{$ --Name:value --Value:[70]}}")]
    #endregion
    public void SetSwingPropertyInvalidValueTest(string argument)
    {
        // Arrange: create the rule with the wrong value.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument);

        // Act: run the plugin.
        var exception = Assert.Throws<FormatException>(
            () => Invoke<SetSwingProperty>(driver, rule)
        );

        // Assert: the reported message names the parameter, and the control received nothing.
        Assert.StartsWith("The ", exception.Message);
        Assert.Contains(" parameter is not a ", exception.Message);
        Assert.IsEmpty(driver.Control.Calls);
    }

    [TestMethod(DisplayName = "Verify that SetSwingProperty refuses a session of another driver.")]
    public void SetSwingPropertyOtherDriverTest()
    {
        // Arrange: create a valid rule.
        var rule = NewRule(argument: "{{$ --Name:value --Value:70}}");

        // Act: run it on the plain simulator.
        var exception = Assert.Throws<NotSupportedException>(() => Invoke<SetSwingProperty>(rule));

        // Assert: the message names the driver the rule needs.
        Assert.Contains("SwingDriver", exception.Message);
    }

    [TestMethod(DisplayName = "Verify that the SetSwingProperty plugin manifest complies with the expected structure and content.")]
    public override void ManifestComplianceTest()
    {
        // Assert: the embedded manifest is found and satisfies the G4 validation.
        AssertManifest<SetSwingProperty>();
    }

    [TestMethod(DisplayName = "Verify that the SetSwingProperty plugin is registered and can be created.")]
    public override void NewPluginTest()
    {
        // Assert: plugin discovery creates the action.
        AssertPlugin<SetSwingProperty>();
    }

    // Creates a rule on the control of the simulated driver.
    private static ActionRuleModel NewRule(string argument)
    {
        return new ActionRuleModel
        {
            Argument = argument,
            OnElement = SwingSimulatorDriver.ControlLocator,
            PluginName = nameof(SetSwingProperty)
        };
    }
}
