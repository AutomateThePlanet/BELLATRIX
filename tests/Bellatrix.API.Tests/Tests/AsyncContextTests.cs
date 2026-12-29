// <copyright file="AsyncContextTests.cs" company="Automate The Planet Ltd.">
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
using System.Threading.Tasks;
using Bellatrix.Api;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.API.Tests;

// An intermediate base class: its override is declared here, not on the test class.
public abstract class AsyncContextTestBase : MSTest.APITest
{
    protected ServicesCollection ContainerSeenInTestInitAfterAwait { get; private set; }

    public override void TestInit()
    {
        ContainerSeenInTestInitAfterAwait = CurrentAfterAwaitAsync().GetAwaiter().GetResult();
    }

    protected static async Task<ServicesCollection> CurrentAfterAwaitAsync()
    {
        // Suspends for real, so the code after it has no test-class frame on its stack.
        await Task.Delay(50).ConfigureAwait(false);
        await Task.Yield();
        return ServicesCollection.Current;
    }
}

[TestClass]
[TestCategory(Categories.CI)]
public class AsyncContextTests : AsyncContextTestBase
{
    [TestMethod]
    public async Task ServiceResolvedAfterAwait_ComesFromTestClassContainer()
    {
        await CurrentAfterAwaitAsync().ConfigureAwait(false);

        var client = App.GetApiClientService();

        Assert.AreSame(ServicesCollection.Main.FindCollection(GetType().FullName).Resolve<ApiClientService>(), client);
        Assert.IsFalse(ServicesCollection.Main.IsRegistered<ApiClientService>(), "ApiClientService leaked into ServicesCollection.Main");
    }

    [TestMethod]
    public void OverrideOnIntermediateBase_ResolvesDerivedClassContainer_AfterAwait()
    {
        Assert.AreSame(ServicesCollection.Main.FindCollection(GetType().FullName), ContainerSeenInTestInitAfterAwait);
    }
}
