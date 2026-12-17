// <copyright file="Dialog.cs" company="Automate The Planet Ltd.">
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

using System.Diagnostics;

namespace Bellatrix.Playwright.SyncPlaywright;

/// <summary>
/// Synchronous wrapper for Playwright IDialog
/// </summary>
public class Dialog
{
    public Dialog(IDialog dialog)
    {
        WrappedDialog = dialog;
    }

    public IDialog WrappedDialog { get; internal set; }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public string DefaultValue => WrappedDialog.DefaultValue;

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public string Message => WrappedDialog.Message;

    public BrowserPage Page => new BrowserPage(WrappedDialog.Page);

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public string Type => WrappedDialog.Type;

    public void Accept(string promptText = null)
    {
        WrappedDialog.AcceptAsync(promptText).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    public void Dismiss()
    {
        WrappedDialog.DismissAsync().ConfigureAwait(false).GetAwaiter().GetResult();
    }
}
