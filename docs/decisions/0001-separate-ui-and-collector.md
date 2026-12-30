# 0001 · Separate the desktop from acquisition

Accepted for Milestones 0–1. The simulator implements a cancellable snapshot stream in Core. Only the demo composition root constructs it. Contracts contain immutable, serialisable values with integer counters. The UI consumes bounded one-second history and has no access to hardware, credentials or storage.

The next composition will substitute a client for this source. An independent user-mode collector will own sampling. Later the same worker can run as a Windows Service at boot or optionally at sign-in with one writer per profile. Authenticated, bounded local IPC will cross the process boundary. No worker, service, IPC server, registration or installer exists yet.

Use a single .NET 10 solution. Keep Contracts, Core and Simulator platform independent. The x64 WPF and UI test targets specify Windows build 19041 because the unqualified Windows target picked the .NET Framework SkiaSharp.Views.WPF asset (NU1701). Restore now selects its modern Windows asset. Use the [MVVM Toolkit](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/) for commands and notifications and [ScottPlot.WPF](https://scottplot.net/quickstart/wpf/) for charts. WinForms is confined to the tray integration.

Direct package licences from the restored NuGet manifests are MIT for CommunityToolkit.Mvvm, ScottPlot.WPF and Microsoft.NET.Test.Sdk, and Apache-2.0 for xunit and xunit.runner.visualstudio. See Directory.Packages.props for exact pins and each packages.lock.json for the resolved graph. Check transitive notices and agree a project licence before distribution.
