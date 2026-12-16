# MyPracticeHub — ASP.NET Core Full-Stack Practice Hub

A **single-project, modular monolithic** ASP.NET Core (`.NET 11.0`) application combining **ASP.NET Core MVC (Razor Views + Bootstrap 5 + jQuery)** and **ASP.NET Core Web API (REST + Swagger + JWT)** backed by **Entity Framework Core & SQL Server**.

Designed specifically as a **learning-oriented foundation** where you can practice real-world .NET architecture, build hands-on modules over time, and track every practice project, technology stack, and learning note.

---

## 1. Architecture & Folder Structure

Everything lives cleanly inside one ASP.NET Core project (`MyPracticeHub/`) with strict logical separation of concerns:

```text
CodeWithAnkit/
├── MyPracticeHub.slnx
├── README.md
└── MyPracticeHub/
    ├── Areas/Admin/                  # Role-restricted Admin Console (Admin role)
    ├── Controllers/
    │   ├── API/                      # REST endpoints (PracticeHub, EmployeeManagementSystem/, Ecommerce/)
    │   └── UI/                       # MVC Razor controllers (Home, Projects, Categories, Account, Employee, Ecommerce/)
    ├── Data/
    │   ├── ApplicationDbContext.cs   # IdentityDbContext<ApplicationUser>
    │   ├── Configurations/           # Fluent API IEntityTypeConfiguration<T> classes
    │   ├── Migrations/               # EF Core Code-First migrations
    │   └── Seed/DbSeeder.cs          # Roles, demo accounts, 18 categories, sample projects
    ├── Extensions/                   # Modular DI & pipeline configuration extensions
    ├── Filters/                      # ValidationFilter (FluentValidation -> ApiResponse 400)
    ├── Helpers/                      # AppConstants, JwtSettings, AppException hierarchy, SlugHelper
    ├── Mapping/                      # Explicit manual mapping extensions (Entity <-> DTO <-> ViewModel)
    ├── Middleware/                   # GlobalExceptionMiddleware & RequestLoggingMiddleware
    ├── Models/
    │   ├── DTOs/                     # Request/Response DTOs, ApiResponse<T>, PagedResult<T>
    │   ├── Entities/                 # EF Core domain entities
    │   ├── Enums/                    # DifficultyLevel, ProjectStatus, NoteType, ActivityType
    │   └── ViewModels/               # MVC ViewModels with DataAnnotations
    ├── Repositories/                 # IRepository<T>, ProjectRepository, CategoryRepository, ActivityRepository
    ├── Services/                     # Business logic layer (Project, Category, Dashboard, Auth, JWT, Admin)
    ├── Validators/                   # FluentValidation validators for API DTOs
    ├── Views/                        # Responsive Bootstrap 5 Razor Views (incl. Views/Ecommerce/ & Views/Employee/)
    └── wwwroot/                      # Static assets (Bootstrap 5, jQuery, site.css, site.js)
```

---

## 2. Quick Start & Database Setup

### Prerequisites
- **.NET 11.0 SDK** (or compatible SDK matching `TargetFramework`)
- **SQL Server / LocalDB** (`(localdb)\MSSQLLocalDB` by default)
- **EF Core CLI**: `dotnet tool install --global dotnet-ef`

### Step 1: Verify Connection String
Inspect `MyPracticeHub/appsettings.json`:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=MyPracticeHubDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True"
}
```
Update `Server=...` if you are using SQL Server Express (`.\SQLEXPRESS`) or a full SQL Server instance.

### Step 2: Apply Database Migrations
Migrations are included in `MyPracticeHub/Data/Migrations/`. You can apply them manually via CLI or let `DbSeeder.SeedAsync` apply them automatically at startup:

```powershell
# Ensure LocalDB is running
sqllocaldb start MSSQLLocalDB

# Apply migrations to SQL Server
dotnet ef database update --project MyPracticeHub/MyPracticeHub.csproj

# Adding a new migration later after changing entities:
dotnet ef migrations add <MigrationName> --project MyPracticeHub/MyPracticeHub.csproj --output-dir Data/Migrations
```

### Step 3: Run the Application
```powershell
dotnet run --project MyPracticeHub/MyPracticeHub.csproj
```
Then open:
- **MVC Web UI**: `https://localhost:<port>/` (or `http://localhost:<port>/`)
- **Swagger / OpenAPI**: `https://localhost:<port>/swagger`

### Seeded Demo Accounts
| Role | Email | Password |
| :--- | :--- | :--- |
| **Developer (`User`)** | `developer@practicehub.dev` | `User@123` |
| **Administrator (`Admin`)** | `admin@practicehub.dev` | `Admin@123` |

---

## 3. Key Architectural Concepts Explained

### Dependency Injection Configuration
Instead of cluttering `Program.cs`, service registrations are split into focused extension methods inside `Extensions/`:
- `AddDatabaseServices()` (`DatabaseServiceExtensions.cs`): Registers `ApplicationDbContext` with `UseSqlServer` and transient retry resiliency (`EnableRetryOnFailure`).
- `AddAuthenticationAndAuthorization()` (`AuthServiceExtensions.cs`): Registers ASP.NET Core Identity, Cookie settings, and JWT Bearer validation parameters.
- `AddApplicationServices()` (`ApplicationServiceExtensions.cs`): Registers Repositories and Services with **Scoped** lifetime (`AddScoped`) so all services in a single HTTP request share one `ApplicationDbContext` unit of work.
- `AddValidatorsFromAssemblyContaining<CreateProjectDtoValidator>()`: Discovers and registers all FluentValidation `IValidator<T>` implementations automatically.

### Entity Framework Core Relationships & SQL Server Cascade Design
Configured cleanly via `IEntityTypeConfiguration<T>` classes in `Data/Configurations/`:
- `ApplicationUser (1) ─── (*) PracticeProject`: `DeleteBehavior.Restrict`
- `ProjectCategory (1) ─── (*) PracticeProject`: `DeleteBehavior.Restrict` (prevents deleting a category that still has projects)
- `PracticeProject (1) ─── (*) ProjectTechnology`: `DeleteBehavior.Cascade` with unique index `(PracticeProjectId, Name)`
- `PracticeProject (1) ─── (*) ProjectNote`: `DeleteBehavior.Cascade`
- `PracticeProject (1) ─── (*) ProjectActivity`: `DeleteBehavior.SetNull` (preserves historical activity entries when a project is deleted)
- `ApplicationUser (1) ─── (*) ProjectActivity`: `DeleteBehavior.NoAction` — **Important SQL Server pattern:** avoids SQL Server *multiple cascade paths* errors alongside `PracticeProject -> ProjectActivity`.

### Dual Authentication (Cookies for UI + JWT for API)
In a single ASP.NET Core project hosting both Razor MVC and REST APIs:
1. **MVC Controllers** (`Controllers/UI/*`) use `[Authorize]` with ASP.NET Core Identity's default **Cookie scheme**, redirecting unauthenticated browsers to `/Account/Login`.
2. **API Controllers** inherit from `BaseApiController` (`[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]`), validating `Authorization: Bearer <token>` headers and returning `401 Unauthorized` JSON instead of HTML login redirects.

---

## 4. REST API Reference & Examples

All API endpoints return a standardized `ApiResponse<T>` envelope:
```json
{
  "success": true,
  "message": "Request completed successfully.",
  "data": { ... },
  "errors": [],
  "traceId": null,
  "timestamp": "2026-12-16T06:55:00Z"
}
```

### Authentication (`/api/auth`)

#### `POST /api/auth/login`
Request:
```json
{
  "email": "developer@practicehub.dev",
  "password": "User@123"
}
```
Response (`200 OK`):
```json
{
  "success": true,
  "message": "Authentication successful.",
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresAtUtc": "2026-12-16T08:55:00Z",
    "user": {
      "id": "...",
      "fullName": "Ankit Pal",
      "email": "developer@practicehub.dev",
      "jobTitle": "Full-Stack ASP.NET Core Developer",
      "roles": ["User"]
    }
  }
}
```

Other Auth Endpoints:
- `POST /api/auth/register` (`201 Created`)
- `GET /api/auth/me` (`200 OK`, requires Bearer token)
- `POST /api/auth/change-password` (`200 OK`, requires Bearer token)

### Practice Projects (`/api/projects`)

#### `GET /api/projects?search=ef&categoryId=4&difficulty=2&status=2&sortBy=UpdatedAt&sortDirection=desc&pageNumber=1&pageSize=10`
Response (`200 OK`):
```json
{
  "success": true,
  "message": "Practice projects retrieved.",
  "data": {
    "items": [
      {
        "id": 3,
        "name": "EF Core Fluent API & Shadow Properties Lab",
        "categoryName": "Entity Framework Core",
        "difficultyLevel": 2,
        "status": 2,
        "progressPercentage": 70,
        "technologies": ["EF Core", "LINQ", "SQL Server"]
      }
    ],
    "pageNumber": 1,
    "pageSize": 10,
    "totalCount": 1,
    "totalPages": 1,
    "hasPreviousPage": false,
    "hasNextPage": false
  }
}
```

#### `POST /api/projects`
Request:
```json
{
  "name": "Rate Limiting Middleware Lab",
  "description": "Implementing fixed window and sliding window rate limiting in ASP.NET Core.",
  "categoryId": 9,
  "difficultyLevel": 2,
  "status": 2,
  "progressPercentage": 30,
  "technologies": [
    { "name": "ASP.NET Core", "version": "11.0", "categoryTag": "Backend" }
  ]
}
```

Other Project Endpoints:
- `GET /api/projects/{id}`
- `PUT /api/projects/{id}`
- `PATCH /api/projects/{id}/status` (`{ "status": 3, "progressPercentage": 100 }`)
- `DELETE /api/projects/{id}`
- `POST /api/projects/{id}/technologies` & `DELETE /api/projects/{id}/technologies/{techId}`
- `POST /api/projects/{id}/notes` & `DELETE /api/projects/{id}/notes/{noteId}`

### Categories (`/api/categories`)
- `GET /api/categories?search=&isPredefined=`
- `GET /api/categories/{id}`
- `POST /api/categories` (creates custom category)
- `PUT /api/categories/{id}`
- `DELETE /api/categories/{id}`

### Dashboard (`/api/dashboard`)
- `GET /api/dashboard/summary` — Returns total, completed, in-progress, not-started, pending counts, completion rate, category mastery breakdown, difficulty stats, recent activities, and recent projects.

### Validation Error Example (`400 Bad Request`)
```json
{
  "success": false,
  "message": "Validation failed.",
  "data": null,
  "errors": [
    "The length of 'Name' must be at least 3 characters. You entered 1 characters.",
    "Please select a valid category."
  ],
  "traceId": "00-..."
}
```

---

## 5. Predefined Practice Categories (18 Core Tracks)
1. Basic CRUD Operations
2. ASP.NET Core MVC
3. Web API Development
4. Entity Framework Core
5. LINQ Practice
6. Authentication & Authorization
7. SQL Server
8. Design Patterns
9. Middleware
10. Dependency Injection
11. File Upload & Download
12. Background Services
13. SignalR
14. Caching
15. Performance Optimization
16. Unit Testing
17. Integration Testing
18. Real-World Projects

---

## 6. Future Learning Roadmap (Extensibility Guide)
This foundation is structured so you can practice and plug in advanced modules incrementally:
- **Unit & Integration Testing**: Add an `xUnit` test project referencing `MyPracticeHub` using `Moq`/`NSubstitute` for `ProjectService` and `WebApplicationFactory<Program>` for API integration tests.
- **Caching (Memory / Redis)**: Wrap `ICategoryService` or `IDashboardService` with a Decorator pattern using `IDistributedCache` (`StackExchange.Redis`).
- **CQRS & MediatR**: Refactor `ProjectService` commands/queries into MediatR `IRequest<T>` handlers inside a `Features/Projects/` folder.
- **SignalR Real-Time Notifications**: Add a `Hubs/ActivityHub.cs` and broadcast newly logged `ProjectActivity` events directly to the Dashboard timeline.
- **Background Jobs (Hangfire / `BackgroundService`)**: Add scheduled weekly progress digests or stale-project reminders.
- **File Management**: Add attachment upload/download endpoints for project architecture diagrams or notes.
- **Docker & CI/CD**: Add a `Dockerfile`, `docker-compose.yml` (with SQL Server container), and a GitHub Actions workflow running `dotnet test` and `dotnet publish`.

---

## 7. E-Commerce Order Management & Checkout Module

Integrated directly inside `MyPracticeHub` using the existing SQL Server database, Identity authentication (Cookie + JWT Bearer), FluentValidation, and Bootstrap 5 + jQuery AJAX UI.

### MVC Pages
- **Storefront & Product Details**: `/Shop`, `/Shop/Details/{id}`
- **Shopping Cart**: `/Cart`
- **5-Step Checkout & Confirmation**: `/Checkout`, `/Checkout/Confirmation?orderId={id}`
- **Customer Order History & Tracking**: `/Order`, `/Order/Details/{id}`
- **Admin E-Commerce Console** (`Admin` role): `/Admin/EcommerceAdmin`, `/Admin/EcommerceAdmin/Products`, `/Admin/EcommerceAdmin/Orders`

### E-Commerce REST API Endpoints
- **Products (`/api/products`)**:
  - `GET /api/products` (search, category, price min/max, in-stock, sorting, pagination)
  - `GET /api/products/categories`
  - `GET /api/products/{id}`
  - `POST /api/products`, `PUT /api/products/{id}`, `DELETE /api/products/{id}` (`Admin` only)
- **Shopping Cart (`/api/cart`)**:
  - `GET /api/cart` (server-calculated subtotal, discount, 8% tax, shipping free over \$100, grand total)
  - `POST /api/cart/items`, `PUT /api/cart/items/{id}`, `DELETE /api/cart/items/{id}`, `DELETE /api/cart`
- **Checkout (`/api/checkout`)**:
  - `POST /api/checkout` (transactional checkout with `IdempotencyKey`, optimistic `RowVersion` inventory checks, COD & Simulated Online Payment)
  - `GET /api/checkout/{orderId}/summary`
- **Orders (`/api/orders`)**:
  - `GET /api/orders` (scoped to customer; all orders for `Admin`)
  - `GET /api/orders/{id}`
  - `PUT /api/orders/{id}/status` (`Admin` only)
  - `POST /api/orders/{id}/cancel` (restores inventory & records refund if applicable)
  - `GET /api/orders/admin/dashboard` (`Admin` only)
- **Payments (`/api/payments`)**:
  - `POST /api/payments/initiate` (retry simulated online payment)
  - `GET /api/payments/{id}`, `GET /api/payments/order/{orderId}`

