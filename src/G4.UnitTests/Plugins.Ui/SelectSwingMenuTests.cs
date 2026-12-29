using G4.Models;
using G4.Plugins.Ui.Actions.Swing;
using G4.UnitTests.Framework;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Linq;

namespace G4.UnitTests.Plugins.Ui;

[TestClass]
[TestCategory("SelectSwingMenu")]
[TestCategory("UnitTest")]
public class SelectSwingMenuTests : TestBase
{
    [TestMethod(DisplayName = "Verify that SelectSwingMenu without a control uses the menu bar of the window.")]
    public void SelectSwingMenuWindowTest()
    {
        // Arrange: create a rule without a control.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument: "{{$ --Path:[\"File\",\"Export\",\"PDF\"]}}");
        rule.OnElement = null;

        // Act: run the plugin.
        Invoke<SelectSwingMenu>(driver, rule);

        // Assert: the window received the path with the standard time, and the control nothing.
        var (path, timeout) = driver.MenuCalls.Single();
        Assert.AreEqual("File|Export|PDF", string.Join('|', path));
        Assert.AreEqual(TimeSpan.FromSeconds(3), timeout);
        Assert.IsEmpty(driver.Control.Calls);
    }

    [TestMethod(DisplayName = "Verify that SelectSwingMenu uses the menu or the context menu of a control.")]
    #region *** Data Set ***
    [DataRow("{{$ --Path:Paste}}", "InvokeMenu", 3)]
    [DataRow("{{$ --Path:Paste --Timeout:00:00:09}}", "InvokeMenu", 9)]
    [DataRow("{{$ --Path:Paste --ContextMenu}}", "InvokeContextMenu", 3)]
    #endregion
    public void SelectSwingMenuControlTest(string argument, string expected, int seconds)
    {
        // Arrange: create a rule on the control.
        var driver = new SwingSimulatorDriver();

        // Act: run the plugin.
        Invoke<SelectSwingMenu>(driver, NewRule(argument));

        // Assert: one command reached the control, and none the window.
        var (command, arguments) = driver.Control.Calls.Single();
        Assert.AreEqual(expected, command);
        Assert.AreEqual("Paste", ((string[])arguments[0]).Single());
        Assert.AreEqual(TimeSpan.FromSeconds(seconds), arguments[1]);
        Assert.IsEmpty(driver.MenuCalls);
    }

    [TestMethod(DisplayName = "Verify that SelectSwingMenu refuses a context menu without a control.")]
    public void SelectSwingMenuContextWithoutControlTest()
    {
        // Arrange: create a context menu rule without a control.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument: "{{$ --Path:Paste --ContextMenu}}");
        rule.OnElement = null;

        // Act and Assert: the step fails, and the window received nothing.
        Assert.Throws<ArgumentException>(() => Invoke<SelectSwingMenu>(driver, rule));
        Assert.IsEmpty(driver.MenuCalls);
    }

    [TestMethod(DisplayName = "Verify that SelectSwingMenu refuses a broken JSON array and sends nothing.")]
    #region *** Data Set ***
    [DataRow("{{$ --Path:[\"File\",}}")]
    #endregion
    public void SelectSwingMenuInvalidValueTest(string argument)
    {
        // Arrange: create the rule with the wrong value.
        var driver = new SwingSimulatorDriver();
        var rule = NewRule(argument);

        // Act: run the plugin.
        var exception = Assert.Throws<FormatException>(
            () => Invoke<SelectSwingMenu>(driver, rule)
        );

        // Assert: the reported message names the parameter, and the control received nothing.
        Assert.StartsWith("The ", exception.Message);
        Assert.Contains(" parameter is not a ", exception.Message);
        Assert.IsEmpty(driver.Control.Calls);
    }

    [TestMethod(DisplayName = "Verify that SelectSwingMenu refuses a session of another driver.")]
    public void SelectSwingMenuOtherDriverTest()
    {
        // Arrange: create a valid rule.
        var rule = NewRule(argument: "{{$ --Path:Paste}}");

        // Act: run it on the plain simulator.
        var exception = Assert.Throws<NotSupportedException>(() => Invoke<SelectSwingMenu>(rule));

        // Assert: the message names the driver the rule needs.
        Assert.Contains("SwingDriver", exception.Message);
    }

    [TestMethod(DisplayName = "Verify that the SelectSwingMenu plugin manifest complies with the expected structure and content.")]
    public override void ManifestComplianceTest()
    {
        // Assert: the embedded manifest is found and satisfies the G4 validation.
        AssertManifest<SelectSwingMenu>();
    }

    [TestMethod(DisplayName = "Verify that the SelectSwingMenu plugin is registered and can be created.")]
    public override void NewPluginTest()
    {
        // Assert: plugin discovery creates the action.
        AssertPlugin<SelectSwingMenu>();
    }

    // Creates a rule on the control of the simulated driver.
    private static ActionRuleModel NewRule(string argument)
    {
        return new ActionRuleModel
        {
            Argument = argument,
            OnElement = SwingSimulatorDriver.ControlLocator,
            PluginName = nameof(SelectSwingMenu)
        };
    }
}
