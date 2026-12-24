using G4.Api;
using G4.Extensions;
using G4.Models;
using G4.Plugins.Common.Actions;
using G4.Plugins.Ui.Actions;
using G4.UnitTests.Framework;
using G4.WebDriver.Models;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

using Assert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace G4.UnitTests.Plugins.Common;

[TestClass]
[TestCategory("LocalOnly")]
[TestCategory("UiaDriver")]
[TestCategory("RegisterParameterUiaLive")]
[DoNotParallelize]
public class RegisterParameterUiaLiveTests : TestBase
{
    // The UIA name of the button in the click lab application. The tests register it as a parameter value.
    private const string TargetName = "Click Target";

    // A locator that reads the registered parameter. It finds the button only when the parameter holds its name.
    private const string TargetByParameter =
        "//Button[@Name='{{$Get-Parameter --Name:Target --Scope:Session}}']";

    [TestMethod(DisplayName = "Verify on a live UIA driver that RegisterParameter keeps the typed text when " +
        "the text finds no element.")]
    #region *** Data Set ***
    [DataRow("Legacy")]
    [DataRow("Xpath3")]
    #endregion
    public void RegisterParameterFallbackLiveTest(string xpathEngine)
    {
        // Arrange: register plain text, which no engine resolves to an element, then focus the button the
        // parameter names; the focus rule fails the flow when the parameter holds anything but the typed text.
        var rules = new[]
        {
            NewLiveRule(pluginName: nameof(RegisterParameter), onElement: TargetName),
            NewLiveRule(pluginName: "SetUser32Focus", onElement: TargetByParameter)
        };

        // Act and Assert: the flow runs on its own application instance and session without an error.
        AssertLiveFlow(rules, xpathEngine);
    }

    [TestMethod(DisplayName = "Verify on a live UIA driver that RegisterParameter reads its value from the " +
        "element a locator finds.")]
    #region *** Data Set ***
    [DataRow("Legacy")]
    [DataRow("Xpath3")]
    #endregion
    public void RegisterParameterFromElementLiveTest(string xpathEngine)
    {
        // Arrange: register the name of the button through a locator, then focus the button the parameter
        // names; the focus rule fails the flow when the parameter does not hold the name of the element.
        var registerRule = NewLiveRule(
            pluginName: nameof(RegisterParameter),
            onElement: $"//Button[@Name='{TargetName}']"
        );
        registerRule.OnAttribute = "Name";
        var rules = new[]
        {
            registerRule,
            NewLiveRule(pluginName: "SetUser32Focus", onElement: TargetByParameter)
        };

        // Act and Assert: the flow runs on its own application instance and session without an error.
        AssertLiveFlow(rules, xpathEngine);
    }

    [TestMethod(DisplayName = "Verify that the live RegisterParameter tests have a plugin to run.")]
    public override void NewPluginTest()
    {
        // Assert: the plugin the live tests drive is registered and created by the factory.
        AssertPlugin<RegisterParameter>();
    }

    [TestMethod(DisplayName = "Verify that the manifest of the live-tested plugin complies with the expected " +
        "structure and content.")]
    public override void ManifestComplianceTest()
    {
        // Assert: the embedded manifest resolves and satisfies G4 validation.
        AssertManifest<RegisterParameter>();
    }

    // Runs rules on the live UIA driver against the click lab application, with the XPath engine of the
    // session set, and asserts that no rule failed. The driver server address and the application path come
    // from the run settings (Uia.DriverServer and Uia.ClickApplication), so the test states what it needs and
    // reports Inconclusive without them.
    private void AssertLiveFlow(G4RuleModelBase[] rules, string xpathEngine)
    {
        // Arrange: read the live environment; without it the test cannot run and says so.
        var server = $"{TestContext.Properties["Uia.DriverServer"]}";
        var application = $"{TestContext.Properties["Uia.ClickApplication"]}";

        if (string.IsNullOrEmpty(server) || string.IsNullOrEmpty(application))
        {
            Assert.Inconclusive("Set Uia.DriverServer and Uia.ClickApplication in the run settings.");
        }

        // Arrange: start the application and wait until its main window exists.
        using var process = Process.Start(fileName: application);

        try
        {
            WaitForMainWindow(process);

            // Act: run the flow on the live desktop and collect the failed rules.
            var automation = NewAutomation(
                rules,
                server,
                processName: process.ProcessName,
                xpathEngine
            );
            var response = new G4Client().Automation.Invoke(automation);
            var exceptions = response
                .SelectMany(automationResponse => automationResponse.Value.Sessions.Values)
                .SelectMany(session => session.ResponseData.Exceptions ?? [])
                .Select(exception => $"{exception.PluginName}: {exception.Exception?.Message}")
                .ToArray();

            // Assert: no rule failed; the messages name the rule that did.
            Assert.IsEmpty(exceptions, string.Join(Environment.NewLine, exceptions));
        }
        finally
        {
            // Cleanup: close the application and wait until it is gone, because the next live test mounts the
            // application by process name and must find only its own instance.
            if (!process.HasExited)
            {
                process.Kill();
                process.WaitForExit(milliseconds: 10000);
            }
        }
    }

    // Wraps the rules in a one-stage, one-job automation that mounts the running application on the live UIA
    // driver server and selects the XPath engine of the session.
    private G4AutomationModel NewAutomation(
        G4RuleModelBase[] rules,
        string server,
        string processName,
        string xpathEngine
    )
    {
        // Mount the running process by its name; the driver matches a process whose name the value contains.
        var options = new Dictionary<string, object>
        {
            ["app"] = processName,
            ["mount"] = true,
            ["xpathEngine"] = xpathEngine
        };
        var capabilities = new Dictionary<string, object>
        {
            ["browserName"] = "Uia",
            ["uia:options"] = options
        };

        // End the flow with CloseBrowser so the engine deletes the driver session, also after a failed rule.
        var closeRule = new ActionRuleModel
        {
            PluginName = nameof(CloseBrowser)
        };
        var job = new G4JobModel
        {
            Rules = [.. rules, closeRule]
        };
        var stage = new G4StageModel
        {
            Jobs = [job]
        };
        var authentication = new AuthenticationModel
        {
            Username = $"{TestContext.Properties["G4.Username"]}"
        };
        var driverParameters = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["Capabilities"] = new CapabilitiesModel
            {
                AlwaysMatch = capabilities
            },
            ["Driver"] = "UiaDriver",
            ["DriverBinaries"] = server
        };

        return new G4AutomationModel
        {
            Authentication = authentication,
            DriverParameters = driverParameters,
            Stages = [stage]
        }.Initialize();
    }

    // Creates one rule of a live flow. A RegisterParameter rule registers the session parameter "Target".
    private static ActionRuleModel NewLiveRule(string pluginName, string onElement)
    {
        // Name the parameter only for the plugin that registers it; the focus rule takes no argument.
        var argument = pluginName == nameof(RegisterParameter)
            ? "{{$ --Name:Target --Scope:Session}}"
            : string.Empty;

        return new ActionRuleModel
        {
            Argument = argument,
            OnElement = onElement,
            PluginName = pluginName
        };
    }

    // Waits up to thirty seconds for the main window of a started process, because the window handle stays
    // zero until the window is created.
    private static void WaitForMainWindow(Process process)
    {
        // Poll the process until the window exists or the deadline passes.
        var deadline = DateTime.UtcNow.AddSeconds(30);

        while (process.MainWindowHandle == IntPtr.Zero && DateTime.UtcNow < deadline)
        {
            Thread.Sleep(millisecondsTimeout: 100);
            process.Refresh();
        }

        // Fail with a clear message rather than letting the driver report a missing root element.
        if (process.MainWindowHandle == IntPtr.Zero)
        {
            Assert.Fail("The click lab application did not show its main window within thirty seconds.");
        }
    }
}
