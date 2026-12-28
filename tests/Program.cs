using CutReady.Tests;

PeakWindowTests.Run();
CollectionWindowTests.Run();
MemoryAllowanceTests.Run();

foreach (var archive in args) ReleaseTests.Run(archive);
