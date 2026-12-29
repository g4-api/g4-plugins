using G4.Models;
using G4.Plugins.Ui.Actions.Swing;
using G4.UnitTests.Framework;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Linq;

namespace G4.UnitTests.Plugins.Ui;

[TestClass]
[TestCategory("SelectSwingFiles")]
[TestCategory("UnitTest")]
public class SelectSwingFilesTests : TestBase
{
    [TestMethod(DisplayName = "Verify that SelectSwingFiles takes one plain path or a JSON array of paths.")]
    #region *** Data Set ***
    [DataRow(@"C:\data\a.csv", @"C:\data\a.csv")]
    [DataRow(@"[""C:\\data\\a.csv"",""b.csv""]", @"C:\data\a.csv|b.csv")]
    #endregion
    public void SelectSwingFilesPathsTest(string paths, string expected)
    {
        // Arrange: create a rule with the paths.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument: "{{$ --Paths:" + paths + "}}");

        // Act: run the plugin.
        Invoke<SelectSwingFiles>(driver, rule);

        // Assert: the chooser received the paths unchanged.
        var (command, arguments) = driver.Control.Calls.Single();
        Assert.AreEqual("SetFiles", command);
        Assert.AreEqual(expected, string.Join('|', (string[])arguments[0]));
    }

    [TestMethod(DisplayName = "Verify that SelectSwingFiles refuses a broken JSON array and sends nothing.")]
    #region *** Data Set ***
    [DataRow("{{$ --Paths:[\"a.csv\",}}")]
    [DataRow("{{$ --Paths:[1]}}")]
    #endregion
    public void SelectSwingFilesInvalidValueTest(string argument)
    {
        // Arrange: create the rule with the wrong value.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument);

        // Act: run the plugin.
        var exception = Assert.Throws<FormatException>(
            () => Invoke<SelectSwingFiles>(driver, rule)
        );

        // Assert: the reported message names the parameter, and the control received nothing.
        Assert.StartsWith("The ", exception.Message);
        Assert.Contains(" parameter is not a ", exception.Message);
        Assert.IsEmpty(driver.Control.Calls);
    }

    [TestMethod(DisplayName = "Verify that SelectSwingFiles refuses a session of another driver.")]
    public void SelectSwingFilesOtherDriverTest()
    {
        // Arrange: create a valid rule.
        var rule = NewRule(argument: "{{$ --Paths:a.csv}}");

        // Act: run it on the plain simulator.
        var exception = Assert.Throws<NotSupportedException>(() => Invoke<SelectSwingFiles>(rule));

        // Assert: the message names the driver the rule needs.
        Assert.Contains("SwingDriver", exception.Message);
    }

    [TestMethod(DisplayName = "Verify that the SelectSwingFiles plugin manifest complies with the expected structure and content.")]
    public override void ManifestComplianceTest()
    {
        // Assert: the embedded manifest is found and satisfies the G4 validation.
        AssertManifest<SelectSwingFiles>();
    }

    [TestMethod(DisplayName = "Verify that the SelectSwingFiles plugin is registered and can be created.")]
    public override void NewPluginTest()
    {
        // Assert: plugin discovery creates the action.
        AssertPlugin<SelectSwingFiles>();
    }

    // Creates a rule on the control of the simulated driver.
    private static ActionRuleModel NewRule(string argument)
    {
        return new ActionRuleModel
        {
            Argument = argument,
            OnElement = SwingSimulatorDriver.ControlLocator,
            PluginName = nameof(SelectSwingFiles)
        };
    }
}
