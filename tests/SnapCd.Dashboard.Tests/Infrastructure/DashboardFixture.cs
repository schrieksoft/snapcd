// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.Playwright;

namespace SnapCd.Dashboard.Tests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class DashboardCollection : ICollectionFixture<DashboardFixture>
{
    public const string Name = "Dashboard";
}

/// <summary>
/// One Server, one browser and one signed-in session for every test in the collection.
/// </summary>
public sealed class DashboardFixture : IAsyncLifetime
{
    private readonly DashboardServer _server = new();
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private string _signedInState = "";
    private readonly object _browserLogLock = new();

    public string ArtifactsDirectory { get; } = Paths.NewArtifactsDirectory();
    public string BaseUrl => _server.BaseUrl;
    public DashboardData Data { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _server.StartAsync(ArtifactsDirectory);
        Data = new DashboardData(_server.ConnectionString);
        await Data.SupplySeededRunnerToAllModules();

        // A save takes about two seconds, and the first one after the Server starts close to seven.
        Assertions.SetDefaultExpectTimeout(15_000);

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = Environment.GetEnvironmentVariable("DASHBOARD_TESTS_HEADED") != "1",
            // Unset means the Chromium build that Playwright installs; "chrome" means the Chrome already on the machine.
            Channel = Environment.GetEnvironmentVariable("DASHBOARD_TESTS_BROWSER_CHANNEL")
        });

        _signedInState = Path.Combine(ArtifactsDirectory, "signed-in.json");
        await SignInAsync();
    }

    private async Task SignInAsync()
    {
        await using var context = await _browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = BaseUrl });
        var page = await context.NewPageAsync();
        RecordBrowserLog(page, "sign-in");

        try
        {
            // No return address: the default landing page is what selects the organization.
            await page.GotoAsync("/Account/Login");
            await FillSignInFormAsync(page, DashboardServer.AdminEmail, _server.AdminPassword);
            await page.WaitForURLAsync("**/Dashboard");
            await page.GotoAsync("/Tree");
            await page.GetByTestId("tree").WaitForAsync();
        }
        catch (Exception e)
        {
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ArtifactsDirectory, "sign-in.png"), FullPage = true });
            await File.WriteAllTextAsync(Path.Combine(ArtifactsDirectory, "sign-in.html"), await page.ContentAsync());
            throw new InvalidOperationException($"Sign-in did not reach the tree. The browser is at {page.Url}. See {ArtifactsDirectory}.", e);
        }

        await context.StorageStateAsync(new BrowserContextStorageStateOptions { Path = _signedInState });
    }

    private static async Task FillSignInFormAsync(IPage page, string email, string password)
    {
        await page.Locator("input[name='Input.Email']").FillAsync(email);
        await page.Locator("input[name='Input.Password']").FillAsync(password);
        await page.GetByTestId("sign-in").ClickAsync();
    }

    /// <summary>Runs a test as another user, signed in through the form in a browser context of their own.</summary>
    public Task RunAsAsync(string name, string email, string password, Func<IPage, Task> test) =>
        RunInContextAsync(name, storageState: null, async page =>
        {
            await page.GotoAsync("/Account/Login");
            await FillSignInFormAsync(page, email, password);
            await page.WaitForURLAsync("**/Dashboard");
            await test(page);
        });

    /// <summary>Runs a test in a browser that has never signed in, from the moment the administrator submits the sign-in form.</summary>
    public Task RunFromSignInAsync(string name, string returnUrl, Func<IPage, Task> test) =>
        RunInContextAsync(name, storageState: null, async page =>
        {
            await page.GotoAsync($"/Account/Login?ReturnUrl={Uri.EscapeDataString(returnUrl)}");
            await FillSignInFormAsync(page, DashboardServer.AdminEmail, _server.AdminPassword);
            await test(page);
        });

    /// <summary>Runs a test in its own signed-in browser context, keeping a trace and a screenshot when it fails.</summary>
    public Task RunAsync(string name, Func<IPage, Task> test) => RunInContextAsync(name, _signedInState, test);

    private async Task RunInContextAsync(string name, string? storageState, Func<IPage, Task> test)
    {
        await using var context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = BaseUrl,
            StorageStatePath = storageState,
            ViewportSize = new ViewportSize { Width = 1600, Height = 1000 }
        });
        await context.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true });
        var page = await context.NewPageAsync();
        RecordBrowserLog(page, name);

        try
        {
            await test(page);
            await context.Tracing.StopAsync();
        }
        catch (Exception failure)
        {
            await File.WriteAllTextAsync(Path.Combine(ArtifactsDirectory, $"{name}.txt"), $"At {page.Url}{Environment.NewLine}{failure}");
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(ArtifactsDirectory, $"{name}.png"), FullPage = true });
            await context.Tracing.StopAsync(new TracingStopOptions { Path = Path.Combine(ArtifactsDirectory, $"{name}.trace.zip") });
            throw;
        }
    }

    /// <summary>Console errors, page errors and failed requests, appended to one file for the whole run.</summary>
    private void RecordBrowserLog(IPage page, string name)
    {
        var file = Path.Combine(ArtifactsDirectory, "browser.log");

        void Write(string line)
        {
            lock (_browserLogLock) File.AppendAllText(file, $"{DateTime.UtcNow:HH:mm:ss.fff} [{name}] {line}{Environment.NewLine}");
        }

        page.Console += (_, message) =>
        {
            if (message.Type is "error" or "warning") Write($"console {message.Type}: {message.Text}");
        };
        page.PageError += (_, error) => Write($"page error: {error}");
        page.RequestFailed += (_, request) => Write($"request failed: {request.Method} {request.Url} {request.Failure}");
        page.Response += (_, response) =>
        {
            if (response.Status >= 400) Write($"HTTP {response.Status}: {response.Request.Method} {response.Url}");
        };
    }

    public async Task DisposeAsync()
    {
        if (_browser != null) await _browser.DisposeAsync();
        _playwright?.Dispose();
        await _server.DisposeAsync();
    }
}
