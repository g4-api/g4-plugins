using G4.Models;
using G4.Plugins.Ui.Actions.Swing;
using G4.UnitTests.Framework;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;
using System.Linq;

namespace G4.UnitTests.Plugins.Ui;

[TestClass]
[TestCategory("SetSwingCell")]
[TestCategory("UnitTest")]
public class SetSwingCellTests : TestBase
{
    [TestMethod(DisplayName = "Verify that SetSwingCell finds the cell by its position and replaces its text.")]
    public void SetSwingCellRowTest()
    {
        // Arrange: create a rule with a row position.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument: "{{$ --Row:55 --Column:Quantity --Value:12}}");

        // Act: run the plugin.
        Invoke<SetSwingCell>(driver, rule);

        // Assert: the old text goes before the new one comes.
        string[] expected =
        [
            "FindCell",
            "Clear",
            "SendKeys"
        ];
        var calls = driver.Control.Calls;
        Assert.AreSequenceEqual(expected, calls.Select(i => i.Command));
        Assert.AreEqual(55, calls[0].Arguments[0]);
        Assert.AreEqual("Quantity", calls[0].Arguments[1]);
        Assert.AreEqual("12", calls[2].Arguments[0]);
    }

    [TestMethod(DisplayName = "Verify that SetSwingCell finds the row by its texts, plain or as Base64.")]
    #region *** Data Set ***
    [DataRow("{{$ --Where:{\"Order\":\"1003\"} --Column:Customer --Value:Ann}}", "Ann")]
    [DataRow(
        "{{$ --Where:eyJPcmRlciI6IjEwMDMifQ== --Column:Customer --Value:QW5uIC0tQm9i --Base64}}",
        "Ann --Bob"
    )]
    #endregion
    public void SetSwingCellWhereTest(string argument, string value)
    {
        // Arrange: create the driver.
        var driver = new SwingSimulatorDriver();

        // Act: run the plugin.
        Invoke<SetSwingCell>(driver, NewRule(argument));

        // Assert: the driver searches with the texts, and the value arrives whole.
        var calls = driver.Control.Calls;
        var where = (IDictionary<string, string>)calls[0].Arguments[0];
        Assert.AreEqual("1003", where["Order"]);
        Assert.AreEqual(value, calls[2].Arguments[0]);
    }

    [TestMethod(DisplayName = "Verify that SetSwingCell requires exactly one way to find the row.")]
    #region *** Data Set ***
    [DataRow("{{$ --Column:Paid --Value:yes}}")]
    [DataRow("{{$ --Row:1 --Where:{\"Order\":\"1003\"} --Column:Paid --Value:yes}}")]
    #endregion
    public void SetSwingCellAmbiguousRowTest(string argument)
    {
        // Arrange: create the driver.
        var driver = new SwingSimulatorDriver();

        // Act and Assert: the step fails, and no cell changed.
        Assert.Throws<ArgumentException>(() => Invoke<SetSwingCell>(driver, NewRule(argument)));
        Assert.IsEmpty(driver.Control.Calls);
    }

    [TestMethod(DisplayName = "Verify that SetSwingCell refuses a wrong row or broken texts and sends nothing.")]
    #region *** Data Set ***
    [DataRow("{{$ --Row:first --Column:Paid --Value:yes}}")]
    [DataRow("{{$ --Row:-1 --Column:Paid --Value:yes}}")]
    [DataRow("{{$ --Row:1 --Column:Paid --Value:yes! --Base64}}")]
    [DataRow("{{$ --Where:{\"Order\" --Column:Paid --Value:yes}}")]
    #endregion
    public void SetSwingCellInvalidValueTest(string argument)
    {
        // Arrange: create the rule with the wrong value.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument);

        // Act: run the plugin.
        var exception = Assert.Throws<FormatException>(
            () => Invoke<SetSwingCell>(driver, rule)
        );

        // Assert: the reported message names the parameter, and the control received nothing.
        Assert.StartsWith("The ", exception.Message);
        Assert.Contains(" parameter is not a ", exception.Message);
        Assert.IsEmpty(driver.Control.Calls);
    }

    [TestMethod(DisplayName = "Verify that SetSwingCell refuses a session of another driver.")]
    public void SetSwingCellOtherDriverTest()
    {
        // Arrange: create a valid rule.
        var rule = NewRule(argument: "{{$ --Row:0 --Column:Paid --Value:yes}}");

        // Act: run it on the plain simulator.
        var exception = Assert.Throws<NotSupportedException>(() => Invoke<SetSwingCell>(rule));

        // Assert: the message names the driver the rule needs.
        Assert.Contains("SwingDriver", exception.Message);
    }

    [TestMethod(DisplayName = "Verify that the SetSwingCell plugin manifest complies with the expected structure and content.")]
    public override void ManifestComplianceTest()
    {
        // Assert: the embedded manifest is found and satisfies the G4 validation.
        AssertManifest<SetSwingCell>();
    }

    [TestMethod(DisplayName = "Verify that the SetSwingCell plugin is registered and can be created.")]
    public override void NewPluginTest()
    {
        // Assert: plugin discovery creates the action.
        AssertPlugin<SetSwingCell>();
    }

    // Creates a rule on the control of the simulated driver.
    private static ActionRuleModel NewRule(string argument)
    {
        return new ActionRuleModel
        {
            Argument = argument,
            OnElement = SwingSimulatorDriver.ControlLocator,
            PluginName = nameof(SetSwingCell)
        };
    }
}
