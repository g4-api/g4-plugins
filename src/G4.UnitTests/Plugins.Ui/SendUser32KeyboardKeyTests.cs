using G4.Plugins.Ui.Actions.User32;
using G4.UnitTests.Framework;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;

namespace G4.UnitTests.Plugins.Ui
{
    [TestClass]
    [TestCategory("SendUser32KeyboardKey")]
    [TestCategory("UnitTest")]
    public class SendUser32KeyboardKeyTests : TestBase
    {
        [TestMethod(DisplayName = "Verify that the SendUser32KeyboardKey plugin manifest complies " +
            "with the expected structure and content.")]
        public override void ManifestComplianceTest()
        {
            // Assert: the embedded manifest resolves through the User32 resource namespace and satisfies G4 validation.
            AssertManifest<SendUser32KeyboardKey>();
        }

        [TestMethod(DisplayName = "Verify that the SendUser32KeyboardKey plugin is registered " +
            "and can be created.")]
        public override void NewPluginTest()
        {
            // Assert: plugin discovery can instantiate the action from its approved setup-model constructor.
            AssertPlugin<SendUser32KeyboardKey>();
        }

        [TestMethod(DisplayName = "Verify that the SendUser32KeyboardKey action fails visibly without a UIA driver.")]
        public void SendUser32KeyboardKeyWithoutUser32DriverTest()
        {
            // Arrange: request the test framework's null-driver mode to represent an unsupported automation session.
            var capabilities = new Dictionary<string, object>
            {
                ["NullDriver"] = true
            };
            const string ruleJson = """{"argument":"{{$ --Key:Enter}}"}""";

            // Act: invoke the action without a driver.
            var error = Assert.ThrowsExactly<NotSupportedException>(
                () => Invoke<SendUser32KeyboardKey>(ruleJson, capabilities)
            );

            // Assert: the message says which session the action needs.
            Assert.Contains(substring: "needs a UIA driver session", value: error.Message);
        }

        [TestMethod(DisplayName = "Verify that the keyboard actions run on the simulator without an error.")]
        public void SendUser32KeyboardKeySimulatorTest()
        {
            // Act: run both actions on the simulator, which performs no action.
            var keyResponse = Invoke<SendUser32KeyboardKey>("""{"argument":"Enter"}""").Response;
            var textResponse = Invoke<SendUser32Keys>("""{"argument":"text"}""").Response;

            // Assert: a dry run of a flow stays free of errors.
            Assert.IsEmpty(keyResponse.Exceptions);
            Assert.IsEmpty(textResponse.Exceptions);
        }
    }
}
