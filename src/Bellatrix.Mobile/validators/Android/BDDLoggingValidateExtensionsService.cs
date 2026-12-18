// <copyright file="BDDLoggingValidateExtensionsService.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.Mobile.Events;
using OpenQA.Selenium.Appium.Android;

namespace Bellatrix.Mobile.Android;

public class BDDLoggingValidateExtensionsService : ValidateExtensionsEventHandlers
{
    protected override void ValidatedIsVisibleEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is visible", arg.Element.ComponentName);

    protected override void ValidatedIsNotVisibleEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is NOT visible", arg.Element.ComponentName);

    protected override void ValidatedTimeIsEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} time is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedTextIsNotSetEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} text is NULL", arg.Element.ComponentName);

    protected override void ValidatedTextIsEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} text is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsSelectedEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is selected", arg.Element.ComponentName);

    protected override void ValidatedIsNotSelectedEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is NOT selected", arg.Element.ComponentName);

    protected override void ValidatedIsDisabledEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is disabled", arg.Element.ComponentName);

    protected override void ValidatedIsNotDisabledEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is NOT disabled", arg.Element.ComponentName);

    protected override void ValidatedDateIsEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} date is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsCheckedEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is checked", arg.Element.ComponentName);

    protected override void ValidatedIsNotCheckedEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is NOT checked", arg.Element.ComponentName);

    protected override void ValidatedIsOnEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is ON", arg.Element.ComponentName);

    protected override void ValidatedIsOffEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} is OFF", arg.Element.ComponentName);

    protected override void ValidatedNumberIsEventHandler(object sender, ComponentActionEventArgs<AppiumElement> arg) => Logger.LogInformation("Validate {0} number is '{1}'", arg.Element.ComponentName, arg.ActionValue);
}