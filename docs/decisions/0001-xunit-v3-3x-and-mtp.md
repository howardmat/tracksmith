# xunit.v3 stays on 3.x; tests run on Microsoft.Testing.Platform

Avalonia.Headless.XUnit 12.2.1 is built against xunit.v3 3.2.2. With xunit.v3 4.0.4
its `[AvaloniaFact]` fails at discovery (MissingMethodException), so xunit.v3 is pinned
to 3.2.2 in Directory.Packages.props and Dependabot ignores major bumps.
Revisit when Avalonia.Headless.XUnit targets xunit.v3 4.x.

On the .NET 10+ SDK `dotnet test` needs the Microsoft.Testing.Platform runner, set in
global.json; the VSTest packages (Microsoft.NET.Test.Sdk, xunit.runner.visualstudio) are not used.

FluentAvaloniaUI 3.1.0 targets net10.0 and works on net11.0 with Avalonia 12.2.1.
