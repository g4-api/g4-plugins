using G4.Extensions;
using G4.Models;
using G4.Plugins.Common.Actions;
using G4.UnitTests.Extensions;
using G4.UnitTests.Framework;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System.Text.Json;

using Assert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace G4.UnitTests.Plugins.Common
{
    [TestClass]
    [TestCategory("StopAutomation")]
    [TestCategory("UnitTest")]
    public class StopAutomationTests : TestBase
    {
        // The value a marker parameter holds once its rule ran; the response returns values as Base64 text.
        private static readonly string MarkerValue = "1".ConvertToBase64();

        // The scope the marker parameters are registered in, so the response of the run returns them.
        private const string Scope = "Session";

        // The rule under test; it takes no argument.
        private const string StopRule = "{\"$type\":\"Action\",\"pluginName\":\"StopAutomation\"}";

        [TestMethod(DisplayName = "Verify that the StopAutomation plugin manifest complies with " +
            "the expected structure and content.")]
        public override void ManifestComplianceTest()
        {
            AssertManifest<StopAutomation>();
        }

        [TestMethod(DisplayName = "Verify that the StopAutomation plugin is correctly registered and operational.")]
        public override void NewPluginTest()
        {
            AssertPlugin<StopAutomation>();
        }

        [TestMethod(DisplayName = "Verify that the StopAutomation plugin ends the rules a loop repeats and the " +
            "rules after the loop, without any exceptions.")]
        public void StopAutomationInsideLoopTest()
        {
            // Arrange: a loop of three passes that marks each pass and then stops, and a marker after the loop.
            var loopJson =
                "{\"$type\":\"Action\",\"pluginName\":\"InvokeForLoop\",\"argument\":\"3\",\"rules\":[" +
                NewMarkerRule(name: "InLoop") + "," +
                StopRule +
                "]}";
            var rules = new[]
            {
                NewRule(ruleJson: loopJson),
                NewRule(ruleJson: NewMarkerRule(name: "AfterLoop"))
            };

            // Act: run the rules as one job of an automation.
            var testResult = Invoke(rules);

            // Read the markers the run left behind.
            var inLoop = testResult.GetParameterValue(parameterName: "InLoop", Scope);
            var afterLoop = testResult.GetParameterValue(parameterName: "AfterLoop", Scope);

            // Assert: the first pass ran, nothing after the stop ran, and the stop reported no exception.
            Assert.AreEqual(expected: MarkerValue, actual: inLoop);
            Assert.AreEqual(expected: string.Empty, actual: afterLoop);
            Assert.IsEmpty(testResult.GetExceptions());
        }

        [TestMethod(DisplayName = "Verify that the StopAutomation plugin leaves the rules after it untouched " +
            "and executes without any exceptions.")]
        public void StopAutomationTest()
        {
            // Arrange: a marker before the stop, the stop, and a marker after it.
            var rules = new[]
            {
                NewRule(ruleJson: NewMarkerRule(name: "Before")),
                NewRule(ruleJson: StopRule),
                NewRule(ruleJson: NewMarkerRule(name: "After"))
            };

            // Act: run the rules as one job of an automation.
            var testResult = Invoke(rules);

            // Read the markers the run left behind.
            var before = testResult.GetParameterValue(parameterName: "Before", Scope);
            var after = testResult.GetParameterValue(parameterName: "After", Scope);

            // Assert: the rule before the stop ran, the rule after it did not, and no exception was reported.
            Assert.AreEqual(expected: MarkerValue, actual: before);
            Assert.AreEqual(expected: string.Empty, actual: after);
            Assert.IsEmpty(testResult.GetExceptions());
        }

        // Builds the JSON of a rule that registers a session parameter with the given name and the value 1,
        // which is how a test learns whether the rule ran.
        private static string NewMarkerRule(string name)
        {
            var argument = "{{$ --Name:" + name + " --Value:1 --Scope:" + Scope + "}}";

            return "{\"$type\":\"Action\",\"pluginName\":\"RegisterParameter\",\"argument\":\"" + argument + "\"}";
        }

        // Reads a rule model from its JSON with the serializer settings the test base uses.
        private static G4RuleModelBase NewRule(string ruleJson)
        {
            return JsonSerializer.Deserialize<G4RuleModelBase>(ruleJson, JsonOptions);
        }
    }
}
