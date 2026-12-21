// <copyright file="AppiumServerCheckTests.cs" company="Automate The Planet Ltd.">
// Copyright 2025 Automate The Planet Ltd.
// Licensed under the Apache License, Version 2.0 (the "License");
// You may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// </copyright>
// <author>Anton Angelov</author>
// <site>https://bellatrix.solutions/</site>
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Desktop.Tests;

// No Appium and no application: the "servers" are plain TCP listeners on a free loopback port that answer a canned HTTP response.
[TestClass]
[TestCategory(Categories.Unit)]
public class AppiumServerCheckTests
{
    private const string AppiumStatus = "{\"value\":{\"ready\":true,\"message\":\"The server is ready to accept new connections\",\"build\":{\"version\":\"3.9.1\"}}}";

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void ReturnsPortFree_When_NothingListens()
    {
        var port = GetFreePort();

        Assert.AreEqual("PortFree", Check(port));
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void ReturnsAppiumServer_When_StatusAnswersLikeAppium()
    {
        using var server = new FakeServer("200 OK", AppiumStatus);

        Assert.AreEqual("AppiumServer", Check(server.Port));
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void ReturnsPortInUse_When_StatusIsNotJson()
    {
        using var server = new FakeServer("200 OK", "<html>another web server</html>");

        Assert.AreEqual("PortInUse", Check(server.Port));
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void ReturnsPortInUse_When_StatusIsJsonButNotAppium()
    {
        using var server = new FakeServer("200 OK", "{\"status\":\"ok\"}");

        Assert.AreEqual("PortInUse", Check(server.Port));
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void ReturnsPortInUse_When_StatusIsNotFound()
    {
        using var server = new FakeServer("404 Not Found", AppiumStatus);

        Assert.AreEqual("PortInUse", Check(server.Port));
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void ReturnsPortInUse_When_NothingAnswers()
    {
        using var server = new FakeServer(null, null);

        Assert.AreEqual("PortInUse", Check(server.Port, 500));
    }

    private static string Check(int port, int timeoutMilliseconds = 5000)
    {
        var type = typeof(App).Assembly.GetType("Bellatrix.Desktop.AppiumServerCheck", true);
        var method = type.GetMethod("Check");
        return method.Invoke(null, new object[] { new Uri($"http://127.0.0.1:{port}"), timeoutMilliseconds }).ToString();
    }

    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private sealed class FakeServer : IDisposable
    {
        private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly Thread _thread;
        private volatile bool _stopped;

        // status null: accept the connection and never answer.
        public FakeServer(string status, string body)
        {
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _thread = new Thread(() => Serve(status, body)) { IsBackground = true };
            _thread.Start();
        }

        public int Port { get; }

        public void Dispose()
        {
            _stopped = true;
            _listener.Stop();
            _thread.Join(2000);
        }

        private void Serve(string status, string body)
        {
            while (!_stopped)
            {
                try
                {
                    using var client = _listener.AcceptTcpClient();
                    var stream = client.GetStream();
                    var buffer = new byte[4096];
                    stream.ReadAtLeast(buffer, 1, false);
                    if (status == null)
                    {
                        while (!_stopped)
                        {
                            Thread.Sleep(50);
                        }

                        return;
                    }

                    var bytes = Encoding.UTF8.GetBytes(body);
                    var head = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Type: application/json\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
                    stream.Write(head, 0, head.Length);
                    stream.Write(bytes, 0, bytes.Length);
                }
                catch (Exception)
                {
                    // the listener was stopped, or the client went away
                }
            }
        }
    }
}
