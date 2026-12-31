using G4.Models;
using G4.Plugins;
using G4.Plugins.Engine;
using G4.Plugins.Ui.Actions;
using G4.Plugins.Ui.Actions.User32;
using G4.UnitTests.Framework;
using G4.WebDriver.Exceptions;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace G4.UnitTests.Plugins.Ui;

[TestClass]
[TestCategory("SendUser32KeyboardKey")]
[TestCategory("UnitTest")]
public class User32KeyboardInputTests
{
    [TestMethod(DisplayName = "Verify that the SendKeyboardKey action sends one key for its WebDriver and its " +
        "User32 name.")]
    public void SendKeyboardKeySpellingTest()
    {
        // Arrange: one server for each spelling of the Page Down key.
        var webDriver = new FakeUiaServer();
        var user32 = new FakeUiaServer();

        // Act: press the key by both names.
        webDriver.Invoke<SendKeyboardKey>(argument: "PageDown", onElement: "//Edit");
        user32.Invoke<SendKeyboardKey>(argument: "PgDn", onElement: "//Edit");

        // Assert: the element gets the same W3C key token both times.
        var expected = webDriver.Requests.Single();
        Assert.Contains(
            substring: @"\uE00F",
            value: expected.Body,
            StringComparison.OrdinalIgnoreCase
        );
        Assert.AreEqual(expected, actual: user32.Requests.Single());
    }

    [TestMethod(DisplayName = "Verify that the SendUser32KeyboardKey action sends the keys and options of a rule.")]
    #region *** Data Set ***
    [DataRow(
        "{{$ --Key:Ctrl --Key:C --Sticky --Delay:0}}",
        """{"options":{"delay":0,"keyboardLayout":"en-US","stickyKeys":true},"scanCodes":["Ctrl","C"]}"""
    )]
    [DataRow(
        "Num Enter",
        """{"options":{"delay":100,"keyboardLayout":"en-US","stickyKeys":false},"scanCodes":["Num Enter"]}"""
    )]
    [DataRow(
        "{{$ --Key:Right Alt --Key:num 5 --Delay:00:00:01 --KeyboardLayout:he-IL}}",
        """{"options":{"delay":1000,"keyboardLayout":"he-IL","stickyKeys":false},"scanCodes":["RAlt","Num 5"]}"""
    )]
    #endregion
    public void SendUser32KeyboardKeyPayloadTest(string argument, string expected)
    {
        // Arrange: a server that accepts every request.
        var server = new FakeUiaServer();

        // Act: run the rule on a UIA driver.
        server.Invoke<SendUser32KeyboardKey>(argument, onElement: null);

        // Assert: one request, and no focus request because the rule names no element.
        var (route, body) = server.Requests.Single();
        Assert.AreEqual(expected: "inputs", actual: route);
        Assert.AreEqual(expected, actual: body);
    }

    [TestMethod(DisplayName = "Verify that the SendUser32KeyboardKey action focuses the element before the keys.")]
    public void SendUser32KeyboardKeyFocusTest()
    {
        // Arrange: a server that accepts every request.
        var server = new FakeUiaServer();

        // Act: run a rule that names an element.
        server.Invoke<SendUser32KeyboardKey>(argument: "Enter", onElement: "//Edit");

        // Assert: the focus moves first.
        var routes = string.Join(", ", server.Requests.Select(request => request.Route));
        Assert.AreEqual(expected: "element/field/focus, inputs", actual: routes);
    }

    [TestMethod(DisplayName = "Verify that the SendUser32KeyboardKey action rejects unusable keys and delays.")]
    #region *** Data Set ***
    [DataRow("[]", "No key")]
    [DataRow("{{$ --Key:}}", "No key")]
    [DataRow("[null]", "No key")]
    [DataRow("[\"a\",null]", "The key ''")]
    [DataRow("[1]", "not a list of key names")]
    [DataRow("Entr", "The key 'Entr'")]
    [DataRow("{{$ --Key:Enter --Delay:-1}}", "The delay '-1'")]
    [DataRow("{{$ --Key:Enter --Delay:60001}}", "The delay '60001'")]
    [DataRow("{{$ --Key:Enter --Delay:soon}}", "The delay 'soon'")]
    #endregion
    public void SendUser32KeyboardKeyInvalidTest(string argument, string expected)
    {
        // Arrange: a server that accepts every request.
        var server = new FakeUiaServer();

        // Act: run the rule on a UIA driver, with an element that must not get the focus.
        var error = Assert.ThrowsExactly<InvalidArgumentException>(
            () => server.Invoke<SendUser32KeyboardKey>(argument, onElement: "//Edit")
        );

        // Assert: the message names the value, and the server got no request.
        Assert.Contains(substring: expected, value: error.Message);
        Assert.IsEmpty(server.Requests);
    }

    [TestMethod(DisplayName = "Verify that a keyboard action names the element that it did not find.")]
    public void SendUser32KeyboardKeyMissingElementTest()
    {
        // Arrange: a server that finds no element. The driver searches for ten seconds before it gives up.
        var server = new FakeUiaServer { IsElementMissing = true };

        // Act: press a key in the element.
        var error = Assert.ThrowsExactly<NoSuchElementException>(
            () => server.Invoke<SendUser32KeyboardKey>(argument: "a", onElement: "//Edit")
        );

        // Assert: the message names the element, and no key went to another control.
        Assert.Contains(substring: "//Edit", value: error.Message);
        Assert.IsEmpty(server.Requests);
    }

    [TestMethod(DisplayName = "Verify that both keyboard actions report the server's own error.")]
    public void SendUser32KeyboardKeyServerErrorTest()
    {
        // Arrange: a server that refuses the input.
        var server = new FakeUiaServer { Error = "The key is not in this layout." };

        // Act: press a key and type text.
        var keyError = Assert.ThrowsExactly<InvalidArgumentException>(
            () => server.Invoke<SendUser32KeyboardKey>(argument: "a", onElement: null)
        );
        var textError = Assert.ThrowsExactly<InvalidArgumentException>(
            () => server.Invoke<SendUser32Keys>(argument: "a", onElement: null)
        );

        // Assert: the reason reaches the report of the run.
        Assert.AreEqual(expected: server.Error, actual: keyError.Message);
        Assert.AreEqual(expected: server.Error, actual: textError.Message);
    }

    [TestMethod(DisplayName = "Verify that the SendUser32KeyboardKey action fails in time when the server hangs.")]
    public void SendUser32KeyboardKeyTimeoutTest()
    {
        // Arrange: a server that never answers, behind a driver with a limit of two seconds.
        var server = new FakeUiaServer { IsHanging = true };
        var stopwatch = Stopwatch.StartNew();

        // Act: press a key.
        Assert.ThrowsExactly<WebDriverTimeoutException>(
            () => server.Invoke<SendUser32KeyboardKey>(argument: "a", onElement: null)
        );

        // Assert: the limit of the driver ended the wait.
        Assert.IsLessThan(upperBound: TimeSpan.FromSeconds(20), value: stopwatch.Elapsed);
    }

    [TestMethod(DisplayName = "Verify that the SendUser32Keys action focuses the element and sends the text.")]
    public void SendUser32KeysPayloadTest()
    {
        // Arrange: a server that accepts every request.
        var server = new FakeUiaServer();

        // Act: type into an element.
        server.Invoke<SendUser32Keys>(
            argument: "{{$ --Keys:Hello User32 --Delay:5}}",
            onElement: "//Edit"
        );

        // Assert: the text goes to the text route after the focus.
        const string expected =
            """{"options":{"delay":5,"keyboardLayout":"en-US","stickyKeys":false},"text":"Hello User32"}""";
        var requests = server.Requests.ToArray();
        Assert.AreEqual(expected: "element/field/focus", actual: requests[0].Route);
        Assert.AreEqual(expected: "value", actual: requests[1].Route);
        Assert.AreEqual(expected, actual: requests[1].Body);
    }

    [TestMethod(DisplayName = "Verify that the SwitchKeyboardLayout action sends the layout and reports an error.")]
    public void SwitchKeyboardLayoutTest()
    {
        // Arrange: a server that accepts the layout, and one that does not.
        var server = new FakeUiaServer();
        var failing = new FakeUiaServer { Error = "The layout is not supported." };

        // Act: switch the layout on both.
        server.Invoke<SwitchKeyboardLayout>(argument: "he-IL", onElement: null);
        var error = Assert.ThrowsExactly<InvalidArgumentException>(
            () => failing.Invoke<SwitchKeyboardLayout>(argument: "xx", onElement: null)
        );

        // Assert: the server gets the layout, and its reason reaches the report of the run.
        var (route, body) = server.Requests.Single();
        Assert.AreEqual(expected: "layouts", actual: route);
        Assert.AreEqual(expected: """{"layout":"he-IL"}""", actual: body);
        Assert.AreEqual(expected: failing.Error, actual: error.Message);
    }

    [TestMethod(DisplayName = "Verify that every User32 action fails without a UIA driver.")]
    #region *** Data Set ***
    [DataRow(typeof(InvokeUser32Click))]
    [DataRow(typeof(InvokeUser32ContextClick))]
    [DataRow(typeof(InvokeUser32DoubleClick))]
    [DataRow(typeof(InvokeUser32MiddleClick))]
    [DataRow(typeof(MoveUser32Mouse))]
    [DataRow(typeof(SendUser32KeyboardKey))]
    [DataRow(typeof(SendUser32Keys))]
    [DataRow(typeof(SetUser32Focus))]
    [DataRow(typeof(SwitchKeyboardLayout))]
    #endregion
    public void User32ActionNoUiaDriverTest(Type action)
    {
        // Arrange: a session without any driver.
        var setup = new G4PluginSetupModel
        {
            Automation = new G4AutomationModel(),
            Context = new G4Environment(),
            Invoker = DispatchProxy.Create<IAutomationInvoker, FakeUiaServer.EmptyInvoker>()
        };
        var rule = new ActionRuleModel
        {
            Argument = "a",
            OnElement = "//Edit",
            PluginName = action.Name
        };
        var plugin = (PluginBase)Activator.CreateInstance(action, setup);

        // Act: run the rule.
        var error = Assert.ThrowsExactly<NotSupportedException>(
            () => plugin.Send(new PluginDataModel { Rule = rule })
        );

        // Assert: the message names the action and what it needs.
        var expected = $"'{action.Name}' needs a UIA driver session";
        Assert.Contains(substring: expected, value: error.Message);
    }
}
