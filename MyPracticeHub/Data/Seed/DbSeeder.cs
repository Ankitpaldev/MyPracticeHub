using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Data.Seed;

/// <summary>
/// Idempotent database initializer that applies migrations and seeds roles, demo accounts,
/// the 18 core ASP.NET Core practice categories, and sample projects.
/// </summary>
public static class DbSeeder
{
    private static readonly SemaphoreSlim SeedLock = new(1, 1);

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        await SeedLock.WaitAsync();
        try
        {
            using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await context.Database.MigrateAsync();

        // 1. Seed Roles
        foreach (var roleName in new[] { AppConstants.Roles.Admin, AppConstants.Roles.User })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. Seed Users
        var adminUser = await EnsureUserAsync(
            userManager,
            email: "admin@practicehub.dev",
            password: "Admin@123",
            fullName: "Hub Administrator",
            jobTitle: "Principal .NET Architect",
            bio: "Platform administrator overseeing practice curriculum and developer workspaces.",
            role: AppConstants.Roles.Admin);

        var demoUser = await EnsureUserAsync(
            userManager,
            email: "developer@practicehub.dev",
            password: "User@123",
            fullName: "Ankit Pal",
            jobTitle: "Full-Stack ASP.NET Core Developer",
            bio: "Building hands-on .NET 11, EF Core, Web API, and SQL Server practice projects.",
            role: AppConstants.Roles.User);

        // 3. Seed 18 Predefined Categories
        if (!await context.ProjectCategories.AnyAsync())
        {
            var predefinedCategories = GetPredefinedCategories();
            await context.ProjectCategories.AddRangeAsync(predefinedCategories);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} predefined practice categories.", predefinedCategories.Count);
        }

        // 4. Seed Sample Practice Projects for Demo Developer
        if (!await context.PracticeProjects.AnyAsync())
        {
            var categories = await context.ProjectCategories.ToDictionaryAsync(c => c.Slug, c => c.Id);
            var now = DateTime.UtcNow;

            var sampleProjects = new List<PracticeProject>
            {
                new()
                {
                    Name = "Customer Order CRUD Portal",
                    Description = "Full MVC + Razor CRUD application with server-side validation, Bootstrap 5 modals, and SQL Server persistence.",
                    CategoryId = categories["basic-crud-operations"],
                    UserId = demoUser.Id,
                    DifficultyLevel = DifficultyLevel.Beginner,
                    Status = ProjectStatus.Completed,
                    ProgressPercentage = 100,
                    StartDate = now.AddDays(-25).Date,
                    EndDate = now.AddDays(-18).Date,
                    LearningNotes = "Mastered ModelState validation, AntiForgeryToken protection, and clean PRG (Post-Redirect-Get) flow.",
                    RepositoryUrl = "https://github.com/example/order-crud-portal",
                    CreatedAt = now.AddDays(-25),
                    UpdatedAt = now.AddDays(-18),
                    Technologies =
                    {
                        new ProjectTechnology { Name = "ASP.NET Core MVC", Version = "11.0", CategoryTag = "Backend" },
                        new ProjectTechnology { Name = "Entity Framework Core", Version = "11.0", CategoryTag = "ORM" },
                        new ProjectTechnology { Name = "Bootstrap 5", Version = "5.3", CategoryTag = "Frontend" }
                    },
                    Notes =
                    {
                        new ProjectNote
                        {
                            Title = "Post-Redirect-Get Pattern",
                            Content = "Always redirect after a successful POST so browser refresh never duplicates database writes.",
                            NoteType = NoteType.KeyTakeaway,
                            CreatedAt = now.AddDays(-20)
                        }
                    }
                },
                new()
                {
                    Name = "Inventory REST API with Pagination & Filtering",
                    Description = "RESTful Web API supporting dynamic filtering, sorting, pagination metadata, and ProblemDetails/ApiResponse envelopes.",
                    CategoryId = categories["web-api-development"],
                    UserId = demoUser.Id,
                    DifficultyLevel = DifficultyLevel.Intermediate,
                    Status = ProjectStatus.Completed,
                    ProgressPercentage = 100,
                    StartDate = now.AddDays(-17).Date,
                    EndDate = now.AddDays(-10).Date,
                    LearningNotes = "Implemented DTO separation, FluentValidation action filters, and Swagger XML documentation.",
                    CreatedAt = now.AddDays(-17),
                    UpdatedAt = now.AddDays(-10),
                    Technologies =
                    {
                        new ProjectTechnology { Name = "ASP.NET Core Web API", Version = "11.0", CategoryTag = "API" },
                        new ProjectTechnology { Name = "FluentValidation", Version = "12.2", CategoryTag = "Validation" },
                        new ProjectTechnology { Name = "Swagger / OpenAPI", Version = "11.0", CategoryTag = "Docs" }
                    },
                    Notes =
                    {
                        new ProjectNote
                        {
                            Title = "AsNoTracking for Read Queries",
                            Content = "Using AsNoTracking() on paginated GET endpoints reduced EF Core change-tracker overhead noticeably.",
                            NoteType = NoteType.Architecture,
                            CreatedAt = now.AddDays(-12)
                        }
                    }
                },
                new()
                {
                    Name = "EF Core Fluent API & Shadow Properties Lab",
                    Description = "Deep dive into IEntityTypeConfiguration<T>, composite indexes, check constraints, and SQL Server cascade delete rules.",
                    CategoryId = categories["entity-framework-core"],
                    UserId = demoUser.Id,
                    DifficultyLevel = DifficultyLevel.Intermediate,
                    Status = ProjectStatus.InProgress,
                    ProgressPercentage = 70,
                    StartDate = now.AddDays(-8).Date,
                    LearningNotes = "Learned how to avoid SQL Server multiple cascade paths using DeleteBehavior.SetNull and DeleteBehavior.NoAction.",
                    CreatedAt = now.AddDays(-8),
                    UpdatedAt = now.AddDays(-2),
                    Technologies =
                    {
                        new ProjectTechnology { Name = "EF Core", Version = "11.0", CategoryTag = "ORM" },
                        new ProjectTechnology { Name = "SQL Server", Version = "LocalDB", CategoryTag = "Database" },
                        new ProjectTechnology { Name = "LINQ", CategoryTag = "Querying" }
                    }
                },
                new()
                {
                    Name = "Dual Cookie + JWT Auth Gateway",
                    Description = "Single ASP.NET Core host authenticating MVC Razor views via Identity Cookies and /api/* endpoints via JWT Bearer tokens.",
                    CategoryId = categories["authentication-and-authorization"],
                    UserId = demoUser.Id,
                    DifficultyLevel = DifficultyLevel.Advanced,
                    Status = ProjectStatus.InProgress,
                    ProgressPercentage = 55,
                    StartDate = now.AddDays(-5).Date,
                    LearningNotes = "Configured Cookie OnRedirectToLogin to return 401 on /api paths and enforced JwtBearerDefaults on BaseApiController.",
                    CreatedAt = now.AddDays(-5),
                    UpdatedAt = now.AddDays(-1),
                    Technologies =
                    {
                        new ProjectTechnology { Name = "ASP.NET Core Identity", Version = "11.0", CategoryTag = "Security" },
                        new ProjectTechnology { Name = "JWT Bearer", Version = "11.0", CategoryTag = "Security" }
                    }
                },
                new()
                {
                    Name = "Custom Exception & Correlation Middleware",
                    Description = "Middleware pipeline lab implementing global exception handling, trace IDs, and Serilog structured request timing.",
                    CategoryId = categories["middleware"],
                    UserId = demoUser.Id,
                    DifficultyLevel = DifficultyLevel.Intermediate,
                    Status = ProjectStatus.InProgress,
                    ProgressPercentage = 40,
                    StartDate = now.AddDays(-3).Date,
                    CreatedAt = now.AddDays(-3),
                    UpdatedAt = now.AddDays(-1),
                    Technologies =
                    {
                        new ProjectTechnology { Name = "Serilog", Version = "11.0", CategoryTag = "Logging" },
                        new ProjectTechnology { Name = "ASP.NET Core Middleware", CategoryTag = "Pipeline" }
                    }
                },
                new()
                {
                    Name = "Real-Time Notification Hub with SignalR",
                    Description = "Planned practice module to push live activity notifications to connected developer dashboards using SignalR.",
                    CategoryId = categories["signalr"],
                    UserId = demoUser.Id,
                    DifficultyLevel = DifficultyLevel.Advanced,
                    Status = ProjectStatus.NotStarted,
                    ProgressPercentage = 0,
                    CreatedAt = now.AddDays(-1),
                    UpdatedAt = now.AddDays(-1),
                    Technologies =
                    {
                        new ProjectTechnology { Name = "SignalR", CategoryTag = "Real-Time" },
                        new ProjectTechnology { Name = "jQuery", Version = "3.x", CategoryTag = "Frontend" }
                    }
                },
                new()
                {
                    Name = "Redis Output & Distributed Caching Benchmark",
                    Description = "Compare IMemoryCache vs Redis distributed caching with cache-aside invalidation patterns.",
                    CategoryId = categories["caching"],
                    UserId = adminUser.Id,
                    DifficultyLevel = DifficultyLevel.Expert,
                    Status = ProjectStatus.NotStarted,
                    ProgressPercentage = 10,
                    CreatedAt = now.AddDays(-2),
                    UpdatedAt = now.AddDays(-2),
                    Technologies =
                    {
                        new ProjectTechnology { Name = "Redis", CategoryTag = "Cache" },
                        new ProjectTechnology { Name = "BenchmarkDotNet", CategoryTag = "Performance" }
                    }
                }
            };

            await context.PracticeProjects.AddRangeAsync(sampleProjects);
            await context.SaveChangesAsync();

            var activities = new List<ProjectActivity>
            {
                new()
                {
                    PracticeProjectId = sampleProjects[0].Id,
                    UserId = demoUser.Id,
                    ActionType = ActivityType.StatusChanged,
                    Title = "Completed 'Customer Order CRUD Portal'",
                    Description = "Progress: 100%",
                    CreatedAt = now.AddDays(-18)
                },
                new()
                {
                    PracticeProjectId = sampleProjects[1].Id,
                    UserId = demoUser.Id,
                    ActionType = ActivityType.StatusChanged,
                    Title = "Completed 'Inventory REST API with Pagination & Filtering'",
                    Description = "Progress: 100%",
                    CreatedAt = now.AddDays(-10)
                },
                new()
                {
                    PracticeProjectId = sampleProjects[2].Id,
                    UserId = demoUser.Id,
                    ActionType = ActivityType.ProjectUpdated,
                    Title = "Updated 'EF Core Fluent API & Shadow Properties Lab'",
                    Description = "Progress: 70%",
                    CreatedAt = now.AddDays(-2)
                },
                new()
                {
                    PracticeProjectId = sampleProjects[3].Id,
                    UserId = demoUser.Id,
                    ActionType = ActivityType.ProjectUpdated,
                    Title = "Updated 'Dual Cookie + JWT Auth Gateway'",
                    Description = "Progress: 55%",
                    CreatedAt = now.AddDays(-1)
                },
                new()
                {
                    PracticeProjectId = sampleProjects[5].Id,
                    UserId = demoUser.Id,
                    ActionType = ActivityType.ProjectCreated,
                    Title = "Created 'Real-Time Notification Hub with SignalR'",
                    Description = "Added to SignalR (Advanced)",
                    CreatedAt = now.AddHours(-12)
                }
            };

            await context.ProjectActivities.AddRangeAsync(activities);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} sample practice projects.", sampleProjects.Count);
        }

        // 5. Seed Sample Employees
        if (!await context.Employees.AnyAsync())
        {
            var now = DateTime.UtcNow;
            var employees = new List<Employee>
            {
                new()
                {
                    FullName = "Aarav Sharma",
                    Email = "aarav.sharma@practicehub.dev",
                    PhoneNumber = "+91 98765-43210",
                    Department = "Engineering",
                    Designation = "Senior .NET Architect",
                    Salary = 145000m,
                    JoiningDate = now.AddYears(-3).Date,
                    Status = EmployeeStatus.Active,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new()
                {
                    FullName = "Priya Nair",
                    Email = "priya.nair@practicehub.dev",
                    PhoneNumber = "+91 98111-22334",
                    Department = "Engineering",
                    Designation = "Full-Stack ASP.NET Core Developer",
                    Salary = 112000m,
                    JoiningDate = now.AddYears(-2).Date,
                    Status = EmployeeStatus.Active,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new()
                {
                    FullName = "Rohan Verma",
                    Email = "rohan.verma@practicehub.dev",
                    PhoneNumber = "+91 97654-11223",
                    Department = "QA",
                    Designation = "Lead QA Automation Engineer",
                    Salary = 98000m,
                    JoiningDate = now.AddMonths(-18).Date,
                    Status = EmployeeStatus.Active,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new()
                {
                    FullName = "Meera Kulkarni",
                    Email = "meera.kulkarni@practicehub.dev",
                    PhoneNumber = "+91 99223-44556",
                    Department = "Product",
                    Designation = "Technical Product Manager",
                    Salary = 130000m,
                    JoiningDate = now.AddMonths(-14).Date,
                    Status = EmployeeStatus.OnLeave,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new()
                {
                    FullName = "Vikram Joshi",
                    Email = "vikram.joshi@practicehub.dev",
                    PhoneNumber = "+91 98989-77665",
                    Department = "DevOps",
                    Designation = "Cloud & Kubernetes Engineer",
                    Salary = 124000m,
                    JoiningDate = now.AddMonths(-11).Date,
                    Status = EmployeeStatus.Active,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new()
                {
                    FullName = "Neha Gupta",
                    Email = "neha.gupta@practicehub.dev",
                    PhoneNumber = "+91 98450-99887",
                    Department = "Human Resources",
                    Designation = "People Operations Specialist",
                    Salary = 78000m,
                    JoiningDate = now.AddMonths(-9).Date,
                    Status = EmployeeStatus.Active,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new()
                {
                    FullName = "Kabir Malhotra",
                    Email = "kabir.malhotra@practicehub.dev",
                    PhoneNumber = "+91 98332-55441",
                    Department = "Finance",
                    Designation = "Financial Systems Analyst",
                    Salary = 91000m,
                    JoiningDate = now.AddMonths(-6).Date,
                    Status = EmployeeStatus.Active,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new()
                {
                    FullName = "Sanya Kapoor",
                    Email = "sanya.kapoor@practicehub.dev",
                    PhoneNumber = "+91 97123-66778",
                    Department = "Engineering",
                    Designation = "Junior Backend Developer",
                    Salary = 68000m,
                    JoiningDate = now.AddMonths(-3).Date,
                    Status = EmployeeStatus.Inactive,
                    CreatedAt = now,
                    UpdatedAt = now
                }
            };

            await context.Employees.AddRangeAsync(employees);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} sample employees.", employees.Count);
        }

        // 6. Seed E-Commerce Product Categories & Sample Products
        if (!await context.ProductCategories.AnyAsync())
        {
            var prodCategories = new List<ProductCategory>
            {
                new() { Name = "Peripherals", Slug = "peripherals", Description = "Mechanical keyboards, precision mice, and studio audio.", IsActive = true, DisplayOrder = 1 },
                new() { Name = "Displays & Docks", Slug = "displays-and-docks", Description = "4K monitors, USB-C hubs, and 4K webcams.", IsActive = true, DisplayOrder = 2 },
                new() { Name = "Developer Books", Slug = "developer-books", Description = "Curated architecture and ASP.NET Core engineering books.", IsActive = true, DisplayOrder = 3 },
                new() { Name = "Workspace Gear", Slug = "workspace-gear", Description = "Ergonomic desk mats and workstation accessories.", IsActive = true, DisplayOrder = 4 }
            };

            await context.ProductCategories.AddRangeAsync(prodCategories);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} product categories.", prodCategories.Count);
        }

        if (!await context.Products.AnyAsync())
        {
            var catMap = await context.ProductCategories.ToDictionaryAsync(c => c.Slug, c => c.Id);
            var now = DateTime.UtcNow;

            var products = new List<Product>
            {
                new()
                {
                    ProductName = "Keychron Pro Mechanical Keyboard",
                    Description = "Hot-swappable wireless mechanical keyboard with tactile switches and RGB backlight built for long coding sessions.",
                    CategoryId = catMap["peripherals"],
                    SKU = "PER-KB-001",
                    Price = 149.99m,
                    DiscountPrice = 124.99m,
                    StockQuantity = 24,
                    ImageUrl = "/images/products/keyboard.svg",
                    IsActive = true,
                    CreatedDate = now.AddDays(-12),
                    UpdatedDate = now.AddDays(-12)
                },
                new()
                {
                    ProductName = "MX Master Ergonomic Pro Mouse",
                    Description = "Precision darkfield sensor wireless mouse with horizontal thumb wheel and multi-device pairing.",
                    CategoryId = catMap["peripherals"],
                    SKU = "PER-MS-002",
                    Price = 99.99m,
                    DiscountPrice = 84.99m,
                    StockQuantity = 32,
                    ImageUrl = "/images/products/mouse.svg",
                    IsActive = true,
                    CreatedDate = now.AddDays(-10),
                    UpdatedDate = now.AddDays(-10)
                },
                new()
                {
                    ProductName = "Studio ANC Developer Headphones",
                    Description = "Active noise-cancelling wireless headphones tuned for deep focus and crystal-clear team standups.",
                    CategoryId = catMap["peripherals"],
                    SKU = "PER-HD-003",
                    Price = 199.00m,
                    DiscountPrice = null,
                    StockQuantity = 4, // Low stock item for Admin Dashboard alert
                    ImageUrl = "/images/products/headphones.svg",
                    IsActive = true,
                    CreatedDate = now.AddDays(-9),
                    UpdatedDate = now.AddDays(-9)
                },
                new()
                {
                    ProductName = "UltraSharp 27\" 4K USB-C Monitor",
                    Description = "IPS 4K display with 90W USB-C power delivery, factory color calibration, and height-adjustable stand.",
                    CategoryId = catMap["displays-and-docks"],
                    SKU = "DSP-MN-004",
                    Price = 499.00m,
                    DiscountPrice = 449.00m,
                    StockQuantity = 10,
                    ImageUrl = "/images/products/monitor.svg",
                    IsActive = true,
                    CreatedDate = now.AddDays(-8),
                    UpdatedDate = now.AddDays(-8)
                },
                new()
                {
                    ProductName = "Thunderbolt 11-in-1 USB-C Dock",
                    Description = "Dual 4K HDMI, Gigabit Ethernet, 100W PD charging, SD/microSD reader, and 10Gbps USB-A ports.",
                    CategoryId = catMap["displays-and-docks"],
                    SKU = "DSP-DK-005",
                    Price = 89.99m,
                    DiscountPrice = 74.99m,
                    StockQuantity = 18,
                    ImageUrl = "/images/products/hub.svg",
                    IsActive = true,
                    CreatedDate = now.AddDays(-6),
                    UpdatedDate = now.AddDays(-6)
                },
                new()
                {
                    ProductName = "4K HDR Streaming Webcam",
                    Description = "Sony STARVIS sensor webcam with dual beamforming microphones and privacy shutter.",
                    CategoryId = catMap["displays-and-docks"],
                    SKU = "DSP-WC-006",
                    Price = 129.00m,
                    DiscountPrice = null,
                    StockQuantity = 3, // Low stock item
                    ImageUrl = "/images/products/webcam.svg",
                    IsActive = true,
                    CreatedDate = now.AddDays(-5),
                    UpdatedDate = now.AddDays(-5)
                },
                new()
                {
                    ProductName = "Clean ASP.NET Core Architecture Guide",
                    Description = "Comprehensive hardcover engineering handbook covering EF Core, CQRS, Modular Monoliths, and Testing.",
                    CategoryId = catMap["developer-books"],
                    SKU = "BOK-NET-007",
                    Price = 49.99m,
                    DiscountPrice = 39.99m,
                    StockQuantity = 45,
                    ImageUrl = "/images/products/book.svg",
                    IsActive = true,
                    CreatedDate = now.AddDays(-4),
                    UpdatedDate = now.AddDays(-4)
                },
                new()
                {
                    ProductName = "Extended Merino Wool Desk Mat",
                    Description = "900x400mm anti-slip wool felt desk mat designed for clean cable management and wrist comfort.",
                    CategoryId = catMap["workspace-gear"],
                    SKU = "WRK-DM-008",
                    Price = 39.99m,
                    DiscountPrice = null,
                    StockQuantity = 27,
                    ImageUrl = "/images/products/desk.svg",
                    IsActive = true,
                    CreatedDate = now.AddDays(-2),
                    UpdatedDate = now.AddDays(-2)
                }
            };

            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} sample e-commerce products.", products.Count);
        }
        }
        finally
        {
            SeedLock.Release();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string jobTitle,
        string bio,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                JobTitle = jobTitle,
                Bio = bio,
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed user '{email}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static List<ProjectCategory> GetPredefinedCategories()
    {
        var specs = new (string Name, string Desc, string Icon, string Color)[]
        {
            ("Basic CRUD Operations", "Create, Read, Update, Delete foundations with forms and REST endpoints.", "bi-table", "#2563eb"),
            ("ASP.NET Core MVC", "Razor Views, Tag Helpers, ViewModels, Partial Views, and Areas.", "bi-window-sidebar", "#4f46e5"),
            ("Web API Development", "RESTful controllers, DTOs, status codes, versioning, and OpenAPI.", "bi-braces", "#0284c7"),
            ("Entity Framework Core", "Code First migrations, Fluent API, change tracking, and relationships.", "bi-diagram-3", "#7c3aed"),
            ("LINQ Practice", "Deferred execution, projections, grouping, joins, and expression trees.", "bi-funnel", "#9333ea"),
            ("Authentication & Authorization", "ASP.NET Core Identity, Cookies, JWT Bearer tokens, and RBAC.", "bi-shield-lock", "#dc2626"),
            ("SQL Server", "T-SQL, indexing, execution plans, constraints, and stored procedures.", "bi-database", "#b91c1c"),
            ("Design Patterns", "Repository, Unit of Work, Strategy, Factory, Decorator, and CQRS.", "bi-boxes", "#d97706"),
            ("Middleware", "Request pipeline ordering, custom middleware, and global exception handling.", "bi-layers", "#ca8a04"),
            ("Dependency Injection", "Service lifetimes (Transient, Scoped, Singleton) and modular DI extensions.", "bi-plug", "#16a34a"),
            ("File Upload & Download", "Streaming, multipart forms, validation, and secure file storage.", "bi-cloud-arrow-up", "#059669"),
            ("Background Services", "IHostedService, BackgroundService, Channels, and Hangfire jobs.", "bi-cpu", "#0d9488"),
            ("SignalR", "Real-time bidirectional WebSockets hubs, groups, and notifications.", "bi-broadcast", "#0891b2"),
            ("Caching", "IMemoryCache, IDistributedCache, Redis, and Output Caching.", "bi-lightning-charge", "#ea580c"),
            ("Performance Optimization", "Profiling, async I/O, Span<T>, pooling, and SQL query tuning.", "bi-speedometer", "#e11d48"),
            ("Unit Testing", "xUnit, NUnit, Moq/NSubstitute, and testing services cleanly.", "bi-check2-square", "#65a30d"),
            ("Integration Testing", "WebApplicationFactory, Testcontainers, and end-to-end API testing.", "bi-puzzle", "#15803d"),
            ("Real-World Projects", "Complete production-grade end-to-end systems combining all skills.", "bi-rocket-takeoff", "#1d4ed8")
        };

        return specs.Select((s, index) => new ProjectCategory
        {
            Name = s.Name,
            Slug = SlugHelper.GenerateSlug(s.Name),
            Description = s.Desc,
            IconClass = s.Icon,
            ColorHex = s.Color,
            IsPredefined = true,
            DisplayOrder = index + 1,
            CreatedAt = DateTime.UtcNow
        }).ToList();
    }
}
