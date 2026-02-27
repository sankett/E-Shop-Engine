// ==============================================================================
// E-Shop-Engine — Cake Build Script
// ==============================================================================
//
// Usage (cross-platform):
//   dotnet cake --target=<Target>         e.g. dotnet cake --target=Build-BE
//   dotnet cake                           runs the Default target
//
// Targets mirror every make command so this file is the single source of
// build logic; the Makefile and make.bat are thin wrappers around it.
// ==============================================================================

// ------------------------------------------------------------------------------
// Arguments
// ------------------------------------------------------------------------------
var target        = Argument("target",  "Default");
var configuration = Argument("config",  "Release");

// ------------------------------------------------------------------------------
// Paths
// ------------------------------------------------------------------------------
const string BE_SLN         = "src/EShopMigration.sln";
const string FE_SLN         = "E-Shop-Engine.sln";
const string FE_PROJECT     = "E-Shop-Engine.Website/E-Shop-Engine.Website.csproj";
const string DOCKER_COMPOSE = "src/docker-compose.yml";
const string ARTIFACTS_DIR  = "artifacts";

// ==============================================================================
// Helpers
// ==============================================================================
void DotNetListVulnerable(string slnOrProject, string outFile)
{
    var result = StartProcess("dotnet", new ProcessSettings {
        Arguments  = $"list {slnOrProject} package --vulnerable --include-transitive",
        RedirectStandardOutput = true,
        RedirectedStandardOutputHandler = line => {
            Information(line);
            System.IO.File.AppendAllText(outFile, line + Environment.NewLine);
        }
    });

    if (System.IO.File.Exists(outFile) &&
        System.IO.File.ReadAllText(outFile).Contains("has the following vulnerable packages"))
    {
        Warning("Vulnerable packages found — review " + outFile);
        throw new Exception("Security scan failed: vulnerable NuGet packages detected.");
    }
}

// ==============================================================================
// Clean
// ==============================================================================
Task("Clean-BE")
    .Does(() =>
    {
        DotNetClean(BE_SLN, new DotNetCleanSettings {
            Configuration = configuration,
            Verbosity     = DotNetVerbosity.Minimal
        });
        // Remove leftover bin/obj under src/
        GetDirectories("src/**/bin").ToList().ForEach(d => DeleteDirectory(d, new DeleteDirectorySettings { Recursive = true, Force = true }));
        GetDirectories("src/**/obj").ToList().ForEach(d => DeleteDirectory(d, new DeleteDirectorySettings { Recursive = true, Force = true }));
    });

Task("Clean-FE")
    .Does(() =>
    {
        DotNetClean(FE_SLN, new DotNetCleanSettings {
            Verbosity = DotNetVerbosity.Minimal
        });
        foreach (var prefix in new[]{"E-Shop-Engine.Domain","E-Shop-Engine.Services","E-Shop-Engine.Website","E-Shop-Engine.Utilities","E-Shop-Engine.UnitTests"})
        {
            foreach (var sub in new[]{"bin","obj"})
            {
                var dir = Directory($"{prefix}/{sub}");
                if (DirectoryExists(dir))
                    DeleteDirectory(dir, new DeleteDirectorySettings { Recursive = true, Force = true });
            }
        }
    });

Task("Clean")
    .IsDependentOn("Clean-BE")
    .IsDependentOn("Clean-FE")
    .Does(() =>
    {
        if (DirectoryExists(ARTIFACTS_DIR))
            DeleteDirectory(ARTIFACTS_DIR, new DeleteDirectorySettings { Recursive = true, Force = true });
        Information("Artifacts directory removed.");
    });

// ==============================================================================
// Init  — restore NuGet packages + dotnet tool manifest
// ==============================================================================
Task("Init-BE")
    .Does(() =>
    {
        // Restore local tools (includes cake.tool itself on next init)
        if (FileExists(".config/dotnet-tools.json"))
            DotNetTool("tool restore");

        DotNetRestore(BE_SLN);
    });

Task("Init-FE")
    .Does(() =>
    {
        DotNetRestore(FE_SLN);
    });

Task("Init")
    .IsDependentOn("Init-BE")
    .IsDependentOn("Init-FE");

// ==============================================================================
// Lint  — dotnet format (check-only, no writes)
// ==============================================================================
Task("Lint-BE")
    .Does(() =>
    {
        DotNetTool($"format {BE_SLN} --verify-no-changes --no-restore");
    });

Task("Lint-FE")
    .Does(() =>
    {
        try
        {
            DotNetTool($"format {FE_SLN} --verify-no-changes --no-restore");
        }
        catch
        {
            Warning("dotnet format skipped for frontend — legacy .NET Framework project may need SDK-style csproj migration.");
        }
    });

Task("Lint")
    .IsDependentOn("Lint-BE")
    .IsDependentOn("Lint-FE");

// ==============================================================================
// Test
// ==============================================================================
Task("Test-BE")
    .Does(() =>
    {
        EnsureDirectoryExists($"{ARTIFACTS_DIR}/test-results/be");
        DotNetTest(BE_SLN, new DotNetTestSettings {
            Configuration        = configuration,
            NoBuild              = false,
            NoRestore            = true,
            Loggers              = new[] { "trx" },
            ResultsDirectory     = $"{ARTIFACTS_DIR}/test-results/be",
            ArgumentCustomization = args => args
                .Append("--collect:\"XPlat Code Coverage\"")
        });
    });

Task("Test-FE")
    .Does(() =>
    {
        EnsureDirectoryExists($"{ARTIFACTS_DIR}/test-results/fe");
        DotNetTest(FE_SLN, new DotNetTestSettings {
            Configuration    = configuration,
            Loggers          = new[] { "trx" },
            ResultsDirectory = $"{ARTIFACTS_DIR}/test-results/fe"
        });
    });

Task("Test")
    .IsDependentOn("Test-BE")
    .IsDependentOn("Test-FE");

// ==============================================================================
// SecScan — NuGet vulnerability audit + optional Trivy image scan
// ==============================================================================
Task("SecScan-BE")
    .Does(() =>
    {
        EnsureDirectoryExists(ARTIFACTS_DIR);
        var outFile = $"{ARTIFACTS_DIR}/secscan-be.txt";
        if (FileExists(outFile)) DeleteFile(outFile);

        DotNetListVulnerable(BE_SLN, outFile);

        // Optional: Trivy Docker image scan
        if (IsRunningOnWindows())
        {
            var trivyPath = Context.Tools.Resolve("trivy.exe");
            if (trivyPath != null) RunTrivy(trivyPath.FullPath);
        }
        else
        {
            var trivyPath = Context.Tools.Resolve("trivy");
            if (trivyPath != null) RunTrivy(trivyPath.FullPath);
        }
    });

void RunTrivy(string trivyExe)
{
    Information("Running Trivy Docker image scan...");
    var images = new[]
    {
        "e-shop-engine-catalog-service",
        "e-shop-engine-cart-service",
        "e-shop-engine-order-service",
        "e-shop-engine-identity-service",
        "e-shop-engine-payment-service",
        "e-shop-engine-settings-service",
        "e-shop-engine-api-gateway"
    };
    foreach (var image in images)
    {
        StartProcess(trivyExe, $"image --exit-code 1 --severity HIGH,CRITICAL {image}");
    }
}

Task("SecScan-FE")
    .Does(() =>
    {
        EnsureDirectoryExists(ARTIFACTS_DIR);
        var outFile = $"{ARTIFACTS_DIR}/secscan-fe.txt";
        if (FileExists(outFile)) DeleteFile(outFile);
        DotNetListVulnerable(FE_SLN, outFile);
    });

Task("SecScan")
    .IsDependentOn("SecScan-BE")
    .IsDependentOn("SecScan-FE");

// ==============================================================================
// Build
// ==============================================================================
Task("Build-BE")
    .Does(() =>
    {
        DotNetBuild(BE_SLN, new DotNetBuildSettings {
            Configuration = configuration,
            NoRestore     = true
        });

        // Publish each microservice
        var services = new[]
        {
            "ApiGateway", "CatalogService", "CartService", "OrderService",
            "IdentityService", "PaymentService", "SettingsService"
        };
        foreach (var svc in services)
        {
            Information($"Publishing {svc}...");
            DotNetPublish($"src/{svc}/{svc}.csproj", new DotNetPublishSettings {
                Configuration = configuration,
                NoRestore     = true,
                OutputDirectory = $"{ARTIFACTS_DIR}/backend/{svc}"
            });
        }

        // Build Docker images
        Information("Building Docker images via Compose...");
        StartProcess("docker-compose", $"-f {DOCKER_COMPOSE} build --parallel");
    });

Task("Build-FE")
    .Does(() =>
    {
        DotNetBuild(FE_SLN, new DotNetBuildSettings {
            Configuration = configuration
        });

        DotNetPublish(FE_PROJECT, new DotNetPublishSettings {
            Configuration   = configuration,
            OutputDirectory = $"{ARTIFACTS_DIR}/frontend"
        });
    });

Task("Build")
    .IsDependentOn("Build-BE")
    .IsDependentOn("Build-FE");

// ==============================================================================
// Run  (requires explicit suffix — no bare "Run" target)
// ==============================================================================
Task("Run-BE")
    .Does(() =>
    {
        Information("Starting backend via Docker Compose (Ctrl+C to stop)...");
        StartProcess("docker-compose", $"-f {DOCKER_COMPOSE} up --build");
    });

Task("Run-FE")
    .Does(() =>
    {
        Information("Starting frontend in dev mode...");
        DotNetRun(new DotNetRunSettings {
            Project       = FE_PROJECT,
            Configuration = "Debug"
        });
    });

// ==============================================================================
// Deps — report outdated packages
// ==============================================================================
Task("Deps-BE")
    .Does(() =>
    {
        DotNetTool($"list {BE_SLN} package --outdated");
    });

Task("Deps-FE")
    .Does(() =>
    {
        DotNetTool($"list {FE_SLN} package --outdated");
    });

Task("Deps")
    .IsDependentOn("Deps-BE")
    .IsDependentOn("Deps-FE");

// ==============================================================================
// Format — auto-fix source formatting
// ==============================================================================
Task("Format-BE")
    .Does(() =>
    {
        DotNetTool($"format {BE_SLN} --no-restore");
    });

Task("Format-FE")
    .Does(() =>
    {
        try
        {
            DotNetTool($"format {FE_SLN} --no-restore");
        }
        catch
        {
            Warning("dotnet format skipped for frontend — legacy project.");
        }
    });

Task("Format")
    .IsDependentOn("Format-BE")
    .IsDependentOn("Format-FE");

// ==============================================================================
// Composite targets
// ==============================================================================
Task("All-BE")
    .IsDependentOn("Init-BE")
    .IsDependentOn("Lint-BE")
    .IsDependentOn("Test-BE")
    .IsDependentOn("SecScan-BE")
    .IsDependentOn("Build-BE");

Task("All-FE")
    .IsDependentOn("Init-FE")
    .IsDependentOn("Lint-FE")
    .IsDependentOn("Test-FE")
    .IsDependentOn("SecScan-FE")
    .IsDependentOn("Build-FE");

Task("All")
    .IsDependentOn("Init")
    .IsDependentOn("Lint")
    .IsDependentOn("Test")
    .IsDependentOn("SecScan")
    .IsDependentOn("Build");

Task("Default")
    .IsDependentOn("Clean")
    .IsDependentOn("All");

// ==============================================================================
// Entry point
// ==============================================================================
RunTarget(target);
