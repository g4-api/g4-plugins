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
using System.Net.Http;
using System.Threading;

using Assert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace G4.UnitTests.Plugins.Common;

[TestClass]
[TestCategory("LocalOnly")]
[TestCategory("SapDriver")]
[TestCategory("RegisterParameterSapLive")]
[DoNotParallelize]
public class RegisterParameterSapLiveTests : TestBase
{
    // Reads the registered parameter inside a rule.
    private const string ParameterValue = "{{$Get-Parameter --Name:Target --Scope:Session}}";

    // The user field on the logon screen of the SAP GUI simulator.
    private const string UserField = "//GuiTextField[@name='RSYST-BNAME']";

    [TestMethod(DisplayName = "Verify on a live SAP driver that RegisterParameter reads its value from the " +
        "element a locator finds.")]
    #region *** Data Set ***
    [DataRow("Legacy")]
    [DataRow("Xpath3")]
    #endregion
    public void RegisterParameterFromElementLiveTest(string xpathEngine)
    {
        // Arrange: register the name of the user field, then click the field the parameter names; the click
        // fails the flow when the parameter does not hold the name of the element.
        var registerRule = NewRegisterRule(onElement: UserField);
        registerRule.OnAttribute = "name";
        var clickRule = new ActionRuleModel
        {
            OnElement = $"//GuiTextField[@name='{ParameterValue}']",
            PluginName = nameof(InvokeClick)
        };

        // Act and Assert: the flow runs on its own simulator and session without an error.
        AssertLiveFlow([registerRule, clickRule], xpathEngine);
    }

    [TestMethod(DisplayName = "Verify on a live SAP driver that RegisterParameter keeps text that is not valid " +
        "XPath on the Xpath3 engine.")]
    public void RegisterParameterInvalidXpathLiveTest()
    {
        // Arrange: register a sentence, type the parameter into the user field, then click the field that
        // holds the sentence; the click fails the flow when the parameter holds anything else.
        const string Sentence = "Hi, world!";
        var typeRule = new ActionRuleModel
        {
            Argument = ParameterValue,
            OnElement = UserField,
            PluginName = nameof(SendKeys)
        };
        var clickRule = new ActionRuleModel
        {
            OnElement = $"//GuiTextField[@text='{Sentence}']",
            PluginName = nameof(InvokeClick)
        };

        // Act and Assert: the driver answers "no such element" and the plugin keeps the sentence.
        AssertLiveFlow(
            rules: [NewRegisterRule(onElement: Sentence), typeRule, clickRule],
            xpathEngine: "Xpath3"
        );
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

    // Runs rules on the live SAP driver against the SAP GUI simulator, with the XPath engine of the session
    // set, and asserts that no rule failed. The driver server address and the simulator path come from the run
    // settings (Sap.DriverServer and Sap.Simulator). Without them the test reports Inconclusive.
    private void AssertLiveFlow(G4RuleModelBase[] rules, string xpathEngine)
    {
        // Arrange: read the live environment; without it the test cannot run and says so.
        var server = $"{TestContext.Properties["Sap.DriverServer"]}";
        var simulator = $"{TestContext.Properties["Sap.Simulator"]}";

        if (string.IsNullOrEmpty(server) || string.IsNullOrEmpty(simulator))
        {
            Assert.Inconclusive("Set Sap.DriverServer and Sap.Simulator in the run settings.");
        }

        // Arrange: start the simulator and wait until the driver can reach its session.
        using var process = StartSimulator(path: simulator);

        try
        {
            WaitForSapSession(server);

            // Act: run the flow and collect the failed rules.
            var automation = NewAutomation(rules, server, xpathEngine);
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
            // Cleanup: close the simulator and wait until it is gone, because only one SAP GUI can register
            // itself for scripting and the next live test starts its own.
            if (!process.HasExited)
            {
                process.Kill();
                process.WaitForExit(milliseconds: 10000);
            }
        }
    }

    // Wraps the rules in a one-stage, one-job automation that attaches to the simulated SAP system and selects
    // the XPath engine of the session.
    private G4AutomationModel NewAutomation(
        G4RuleModelBase[] rules,
        string server,
        string xpathEngine
    )
    {
        // Select the simulator by its system name, so the flow never attaches to a real SAP system.
        var options = new Dictionary<string, object>
        {
            ["systemName"] = "SIM",
            ["xpathEngine"] = xpathEngine
        };
        var capabilities = new Dictionary<string, object>
        {
            ["browserName"] = "Sap",
            ["sap:options"] = options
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
            ["Driver"] = "SapDriver",
            ["DriverBinaries"] = server
        };

        return new G4AutomationModel
        {
            Authentication = authentication,
            DriverParameters = driverParameters,
            Stages = [stage]
        }.Initialize();
    }

    // Creates the rule that registers the session parameter "Target" from an element or from plain text.
    private static ActionRuleModel NewRegisterRule(string onElement)
    {
        return new ActionRuleModel
        {
            Argument = "{{$ --Name:Target --Scope:Session}}",
            OnElement = onElement,
            PluginName = nameof(RegisterParameter)
        };
    }

    // Starts the simulator without message boxes, so a failure never waits for input.
    private static Process StartSimulator(string path)
    {
        var startInfo = new ProcessStartInfo(path)
        {
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("--quiet");

        // Drop the 64-bit runtime location of the test host; the 32-bit simulator finds its own runtime.
        startInfo.Environment.Remove("DOTNET_ROOT");

        return Process.Start(startInfo);
    }

    // Waits up to thirty seconds until the driver finds the simulator, because the simulator registers itself
    // for scripting only after its window is ready.
    private static void WaitForSapSession(string server)
    {
        // Poll the discovery route, which lists the system of every open session.
        using var client = new HttpClient();
        var address = $"{server.TrimEnd('/')}/sap/sessions";
        var deadline = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < deadline)
        {
            // An unreachable SAP GUI answers with an error, whose body does not name the system.
            using var response = client.GetAsync(address).GetAwaiter().GetResult();
            var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

            if (body.Contains("\"SIM\""))
            {
                return;
            }

            Thread.Sleep(millisecondsTimeout: 200);
        }

        // Fail with a clear message rather than letting the flow report a missing session.
        Assert.Fail("The driver server did not find the SAP GUI simulator within thirty seconds.");
    }
}
