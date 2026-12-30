using G4.Models;
using G4.Plugins;
using G4.Plugins.Engine;
using G4.WebDriver.Models;
using G4.WebDriver.Remote;
using G4.WebDriver.Remote.Uia;

using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace G4.UnitTests.Framework;

/// <summary>
/// Stands in for the UIA driver server, so a test sees what a keyboard action sends without pressing a key.
/// </summary>
internal sealed class FakeUiaServer : HttpMessageHandler
{
    /// <summary>
    /// Gets the User32 requests in the order they arrived, as the route after the session and the body.
    /// </summary>
    public ConcurrentQueue<(string Route, string Body)> Requests { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether User32 requests never get an answer.
    /// </summary>
    public bool IsHanging { get; set; }

    /// <summary>
    /// Gets or sets the error message for User32 requests, or <c>null</c> to accept them.
    /// </summary>
    public string Error { get; set; }

    /// <summary>
    /// Runs a keyboard action on a UIA driver that is connected to this server.
    /// </summary>
    /// <typeparam name="T">The action to run.</typeparam>
    /// <param name="argument">The argument of the rule.</param>
    /// <param name="onElement">The XPath of the element, or <c>null</c> for the focused one.</param>
    /// <returns>The response of the action.</returns>
    public PluginResponseModel Invoke<T>(string argument, string onElement) where T : PluginBase
    {
        // Connect a driver whose session already exists. A short limit keeps the test of a hanging server fast.
        var invoker = new WebDriverCommandInvoker(
            serverAddress: new Uri("http://localhost:4444/wd/hub"),
            httpClient: new HttpClient(this),
            timeout: TimeSpan.FromSeconds(2),
            keepAlive: false
        );
        var driver = new UiaDriver(invoker, session: new SessionModel { StartNewSession = false })
        {
            Session = new SessionIdModel(opaqueKey: "id")
        };

        // Create the action the way the engine does, and run one rule.
        var setup = new G4PluginSetupModel
        {
            Automation = new G4AutomationModel(),
            Context = new G4Environment(),
            Invoker = DispatchProxy.Create<IAutomationInvoker, EmptyInvoker>(),
            WebDriver = driver
        };
        var plugin = (T)Activator.CreateInstance(typeof(T), setup);
        var rule = new ActionRuleModel
        {
            Argument = argument,
            Locator = "Xpath",
            OnElement = onElement,
            PluginName = typeof(T).Name
        };

        return plugin.Send(new PluginDataModel { Rule = rule });
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        // Keep User32 requests only. Every other request looks for the element, which always exists.
        var path = request.RequestUri.AbsolutePath;
        var isUser32 = path.Contains("/user32/", StringComparison.Ordinal);

        // Record the request before any answer, so a failed one counts too.
        if (isUser32)
        {
            var body = request.Content == null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            Requests.Enqueue((path.Replace("/wd/hub/session/id/user32/", string.Empty), body));
        }

        // Wait until the driver gives up.
        if (isUser32 && IsHanging)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
        }

        // Answer like the server: an element, an error with its reason, or an empty value.
        var isError = isUser32 && Error != null;
        const string element = """{"value":{"element-6066-11e4-a52e-4f735466cecf":"field"}}""";
        var error = $$$"""{"value":{"error":"invalid argument","message":"{{{Error}}}"}}""";
        var success = isUser32
            ? """{"value":null}"""
            : element;
        var content = isError
            ? error
            : success;
        var statusCode = isError
            ? HttpStatusCode.BadRequest
            : HttpStatusCode.OK;

        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(
                content,
                Encoding.UTF8,
                mediaType: "application/json"
            ),
            RequestMessage = request
        };
    }

    /// <summary>
    /// Stands in for the engine, which a real run creates with the credentials of a G4 user.
    /// </summary>
    /// <remarks>The type is public and not sealed, because the runtime derives the proxy from it.</remarks>
    [SuppressMessage(
        category: "Performance",
        checkId: "CA1852:Seal internal types",
        Justification = "The runtime derives the proxy from this type, so it cannot be sealed."
    )]
    public class EmptyInvoker : DispatchProxy
    {
        /// <inheritdoc />
        protected override object Invoke(MethodInfo targetMethod, object[] args)
        {
            // Give no context and no results. A keyboard action needs only an engine that exists.
            return null;
        }
    }
}
