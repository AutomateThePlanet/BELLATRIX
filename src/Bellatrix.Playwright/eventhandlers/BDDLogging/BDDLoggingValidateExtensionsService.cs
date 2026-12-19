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
// <author>Miriam Kyoseva</author>
// <site>https://bellatrix.solutions/</site>

using Bellatrix.Playwright.Events;

namespace Bellatrix.Playwright.Extensions.Controls.Controls.EventHandlers;

public class BDDLoggingValidateExtensionsService : ValidateExtensionsEventHandlers
{
    protected override void ValidatedExceptionThrownEventHandler(object sender, ElementNotFulfillingValidateConditionEventArgs arg) => Logger.LogInformation("{0}", arg.Exception.Message);

    protected override void ValidatedAltIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} alt is NULL", arg.Element.ComponentName);

    protected override void ValidatedAltIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} alt is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedWrapIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} wrap is NULL", arg.Element.ComponentName);

    protected override void ValidatedWrapIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} wrap is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedWidthIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} width is null", arg.Element.ComponentName);

    protected override void ValidatedWidthIsNotNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} width is not NULL", arg.Element.ComponentName);

    protected override void ValidatedWeekIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} week is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsVisibleEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is visible", arg.Element.ComponentName);

    protected override void ValidatedIsNotVisibleEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is NOT visible", arg.Element.ComponentName);

    protected override void ValidatedValueIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} value is NULL", arg.Element.ComponentName);

    protected override void ValidatedValueIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} value is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedUrlIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} url is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedTitleIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} title is NULL", arg.Element.ComponentName);

    protected override void ValidatedTitleIsNotNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} title is not NULL", arg.Element.ComponentName);

    protected override void ValidatedTitleIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} title is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedTimeIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} time is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedTextIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} text is NULL", arg.Element.ComponentName);

    protected override void ValidatedTextIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} text is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedTextContainsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} text contains '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedTextNotContainsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} text doesn't contain '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedTargetIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} target is NULL", arg.Element.ComponentName);

    protected override void ValidatedTargetIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} target is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedTabIndexIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} tabindex is NULL", arg.Element.ComponentName);

    protected override void ValidatedTabIndexIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} tabindex is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedStyleIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} style is NULL", arg.Element.ComponentName);

    protected override void ValidatedStyleIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} style is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedStyleContainsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} style contains '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedStyleNotContainsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} style doesn't contain '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedStepIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} step is NULL", arg.Element.ComponentName);

    protected override void ValidatedStepIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} step is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedSrcSetIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} srcset is NULL", arg.Element.ComponentName);

    protected override void ValidatedSrcSetIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} srcset is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedSrcIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} src is NULL", arg.Element.ComponentName);

    protected override void ValidatedSrcIsNotNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} src is not NULL", arg.Element.ComponentName);

    protected override void ValidatedSrcIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} src is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedSpellCheckIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} spellcheck is NULL", arg.Element.ComponentName);

    protected override void ValidatedSpellCheckIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} spellcheck is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedSizesIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} sizes is NULL", arg.Element.ComponentName);

    protected override void ValidatedSizesIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} sizes is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedSizeIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} size is NULL", arg.Element.ComponentName);

    protected override void ValidatedSizeIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} size is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsSelectedEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is selected", arg.Element.ComponentName);

    protected override void ValidatedIsNotSelectedEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is NOT selected", arg.Element.ComponentName);

    protected override void ValidatedSearchIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} search is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedColsIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} cols is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsRequiredEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is required", arg.Element.ComponentName);

    protected override void ValidatedIsNotRequiredEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is NOT required", arg.Element.ComponentName);

    protected override void ValidatedRelIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} rel is NULL", arg.Element.ComponentName);

    protected override void ValidatedRelIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} rel is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsReadonlyEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is readonly", arg.Element.ComponentName);

    protected override void ValidatedIsNotReadonlyEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is NOT readonly", arg.Element.ComponentName);

    protected override void ValidatedRangeIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} range is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedPlaceholderIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} placeholder is NULL", arg.Element.ComponentName);

    protected override void ValidatedPlaceholderIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} placeholder is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedPhoneIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} phone is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedPasswordIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} password is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedNumberIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} number is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsMultipleEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is multiple", arg.Element.ComponentName);

    protected override void ValidatedIsNotMultipleEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is NOT multiple", arg.Element.ComponentName);

    protected override void ValidatedMonthIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} month is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedMinTextIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} min is NULL", arg.Element.ComponentName);

    protected override void ValidatedMinTextIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} min is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedMinLengthIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} minlength is NULL", arg.Element.ComponentName);

    protected override void ValidatedMinLengthIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} minlength is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedMinIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} min is NULL", arg.Element.ComponentName);

    protected override void ValidatedMinIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} min is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedMaxTextIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} max is NULL", arg.Element.ComponentName);

    protected override void ValidatedMaxTextIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} max is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedMaxLengthIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} maxlength is NULL", arg.Element.ComponentName);

    protected override void ValidatedMaxLengthIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} maxlength is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedMaxIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} max is NULL", arg.Element.ComponentName);

    protected override void ValidatedMaxIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} max is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedLongDescIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} longdesc is NULL", arg.Element.ComponentName);

    protected override void ValidatedLongDescIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} longdesc is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedListIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} list is NULL", arg.Element.ComponentName);

    protected override void ValidatedListIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} list is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedLangIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} lang is NULL", arg.Element.ComponentName);

    protected override void ValidatedLangIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} lang is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedInnerTextIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} inner text is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedInnerHtmlIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} inner HTML is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedInnerHtmlContainsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} inner HTML contains '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedHrefIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} href is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedHrefIsSetEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} href is not empty'", arg.Element.ComponentName);

    protected override void ValidatedHeightIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} height is NULL", arg.Element.ComponentName);

    protected override void ValidatedHeightIsNotNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} height is NOT NULL", arg.Element.ComponentName);

    protected override void ValidatedForIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} for is NULL", arg.Element.ComponentName);

    protected override void ValidatedForIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} for is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedEmailIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} email is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsDisabledEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is disabled", arg.Element.ComponentName);

    protected override void ValidatedIsNotDisabledEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is NOT disabled", arg.Element.ComponentName);

    protected override void ValidatedDirIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} dir is NULL", arg.Element.ComponentName);

    protected override void ValidatedDirIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} dir is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedDateIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} date is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedCssClassIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} CSS class is NULL", arg.Element.ComponentName);

    protected override void ValidatedCssClassIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} CSS class is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedRowsIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} rows is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedColorIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} color is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedIsCheckedEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is checked", arg.Element.ComponentName);

    protected override void ValidatedIsNotCheckedEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} is NOT checked", arg.Element.ComponentName);

    protected override void ValidatedAutoCompleteOnEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} autocomplete is ON", arg.Element.ComponentName);

    protected override void ValidatedAutoCompleteOffEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} autocomplete is OFF", arg.Element.ComponentName);

    protected override void ValidatedAccessKeyIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} accesskey is NULL", arg.Element.ComponentName);

    protected override void ValidatedAccessKeyIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} accesskey is '{1}'", arg.Element.ComponentName, arg.ActionValue);

    protected override void ValidatedAcceptIsNullEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} accept is NULL", arg.Element.ComponentName);

    protected override void ValidatedValidateAcceptIsEventHandler(object sender, ComponentActionEventArgs arg) => Logger.LogInformation("Validate {0} accept is '{1}'", arg.Element.ComponentName, arg.ActionValue);
}