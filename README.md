# Auth API - Logic Workflow & Architecture Guide

## Overview

This is an **ASP.NET Core Authentication API** built with two separate databases:
1. **Identity Database** - Manages authentication credentials (passwords, roles, logins)
2. **Application Database** - Stores user profile information

The application uses **Entity Framework Core** with **PostgreSQL** as the database.

---

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                     HTTP Request                             │
├─────────────────────────────────────────────────────────────┤
│                                                               │
│  ┌────────────────┐          ┌────────────────┐             │
│  │   AuthController│          │   UserController│            │
│  │   POST /register│          │   GET /users/{id}│           │
│  └────────┬────────┘          └────────┬────────┘            │
│           │                           │                      │
│           │ RegisterUserDto           │ Fetch User           │
│           │                           │                      │
│  ┌────────▼────────────────┐  ┌────────▼──────────────┐     │
│  │ UserManager (Identity)   │  │ ApplicationDbContext  │     │
│  │ - Creates IdentityUser   │  │ - Query Users         │     │
│  │ - Manages credentials    │  │ - ProjectToDto()      │     │
│  └────────┬────────────────┘  └────────┬──────────────┘     │
│           │                           │                      │
│  ┌────────▼──────────────────────────▼──────┐               │
│  │     Database Transaction                  │               │
│  │  (Synchronize both databases)             │               │
│  └────────┬──────────────────────────────────┘              │
│           │                                                  │
│  ┌────────▼─────────────┬──────────────────────────┐        │
│  │ Identity DB Schema    │ Application DB Schema    │        │
│  │ (identity)            │ (auth_user)              │        │
│  │                       │                          │        │
│  │ - asp_net_users       │ - users                  │        │
│  │ - asp_net_roles       │ - timestamps             │        │
│  │ - asp_net_user_*      │ - user profiles          │        │
│  └───────────────────────┴──────────────────────────┘        │
│                                                               │
└─────────────────────────────────────────────────────────────┘
```

---

## Models & DTOs

### 1. **User Model** (Database Entity)
**Location:** `Models/User.cs`

```csharp
public sealed class User
{
    public required string Id { get; set; }           // Unique identifier (format: u_<guid>)
    public required string Email { get; set; }        // Email (Primary Key)
    public required string Name { get; set; }         // User's full name
    public required DateTime CreatedAtUtc { get; set; }   // Account creation timestamp
    public DateTime? UpdatedAtUtc { get; set; }       // Last updated timestamp (optional)
}
```

**Why do you need the User Model?**
- **Core domain model** representing your application user
- Stores **profile information** (name, email, timestamps)
- Separate from authentication credentials (handled by `IdentityUser`)
- Maps to `users` table in the `auth_user` schema

---

### 2. **RegisterUserDto** (Request DTO)
**Location:** `DTOs/Auth/RegisterUserDto.cs`

Used when users register via `POST /api/auth/register`

```csharp
{
  "email": "user@example.com",
  "name": "John Doe",
  "password": "SecurePassword123!",
  "confirmPassword": "SecurePassword123!"
}
```

---

### 3. **UserDto** (Response DTO)
**Location:** `DTOs/Users/UserDto.cs`

Returned when fetching user data via `GET /api/users/{id}`

```json
{
  "id": "u_550e8400-e29b-41d4-a716-446655440000",
  "email": "user@example.com",
  "name": "John Doe",
  "createdAtUtc": "2026-03-02T10:30:00Z",
  "updatedAtUtc": null
}
```

---

## Database Schema

### Two Separate Databases

#### **1. Identity Database** (`Schemas.Identity = "identity"`)
Managed by ASP.NET Core Identity Framework

```
Schema: identity
├── asp_net_users          (Authentication: email, password hash, etc.)
├── asp_net_roles          (Role definitions)
├── asp_net_user_roles     (User-role relationships)
├── asp_net_role_claims    (Role permissions)
├── asp_net_user_claims    (User permissions)
├── asp_net_user_logins    (External login providers)
└── asp_net_user_tokens    (Token management)
```

#### **2. Application Database** (`Schemas.Application = "auth_user"`)
Custom application data

```
Schema: auth_user
└── users (User profile data)
    ├── id (String, generated as u_<uuid>)
    ├── email (String, 300 chars, PRIMARY KEY)
    ├── name (String, 100 chars)
    ├── created_at_utc (DateTime)
    └── updated_at_utc (DateTime, nullable)
```

**User Configuration Details:** `Database/Configurations/UserConfiguration.cs`
- **Primary Key:** Email (unique identifier for lookups)
- **Constraints:** Email is unique and indexed
- **Naming:** Uses snake_case (EFCore.NamingConventions)

---

## Logic Workflow - Request/Response Cycle

### **Scenario 1: User Registration**

#### **Request:**
```
POST /api/auth/register
{
  "email": "john@example.com",
  "name": "John Doe",
  "password": "SecurePass123!",
  "confirmPassword": "SecurePass123!"
}
```

#### **Processing Flow (in AuthController.cs):**

1. **Start Transaction**
   ```
   Begin database transaction (ensures atomicity)
   Sync both database connections to same transaction
   ```

2. **Create Identity User** (Identity DB)
   ```
   → UserManager.CreateAsync(IdentityUser, password)
   → Creates record in asp_net_users table
   → Password is hashed and stored securely
   → Returns IdentityUser with auto-generated Id
   ```

3. **Error Handling**
   ```
   If Identity creation fails:
   → Return 400 Bad Request with error details
   → Transaction rolls back (no data saved)
   → Example errors: "Invalid password", "Email already exists"
   ```

4. **Create Application User** (Application DB)
   ```
   → Convert RegisterUserDto to User entity
   → Generate unique Id: u_{Guid.CreateVersion7()}
   → Map: Email, Name, CreatedAtUtc
   → Add to Users DbSet
   → Save to database
   ```

5. **Commit Transaction**
   ```
   Both databases updated successfully
   Return the User Id to client
   ```

#### **Response (Success - 200 OK):**
```json
"u_550e8400-e29b-41d4-a716-446655440000"
```

#### **Response (Failure - 400 Bad Request):**
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "Unable to register user, please try again",
  "extensions": {
    "errors": {
      "InvalidUserName": "Email is already taken.",
      "PasswordTooShort": "Passwords must be at least 6 characters."
    }
  }
}
```

---

### **Scenario 2: Fetch User Profile**

#### **Request:**
```
GET /api/users/john@example.com
```

#### **Processing Flow (in UserController.cs):**

1. **Query Application Database**
   ```
   → Find user by Email (primary key)
   → Use LINQ projection: UserQueries.ProjectToDto()
   → Maps User entity → UserDto
   ```

2. **UserQueries.ProjectToDto()**
   ```csharp
   Expression<Func<User, UserDto>> that maps:
   User.Id → UserDto.Id
   User.Email → UserDto.Email
   User.Name → UserDto.Name
   User.CreatedAtUtc → UserDto.CreatedAtUtc
   User.UpdatedAtUtc → UserDto.UpdatedAtUtc
   ```

3. **Null Check**
   ```
   If user not found:
   → Return 404 Not Found
   If user found:
   → Return 200 OK with UserDto
   ```

#### **Response (Success - 200 OK):**
```json
{
  "id": "u_550e8400-e29b-41d4-a716-446655440000",
  "email": "john@example.com",
  "name": "John Doe",
  "createdAtUtc": "2026-03-02T10:30:00Z",
  "updatedAtUtc": null
}
```

#### **Response (Not Found - 404):**
```
Not Found
```

---

## Key Components Explained

### **Program.cs - Dependency Injection & Configuration**

1. **Add Controllers & Swagger**
   ```csharp
   builder.Services.AddControllers();      // Enable API endpoints
   builder.Services.AddSwaggerGen();       // API documentation
   ```

2. **Database Context Configuration**
   ```csharp
   ApplicationIdentityDbContext
   - Uses PostgreSQL connection
   - Uses Identity schema
   - Uses snake_case naming convention
   ```

3. **ASP.NET Core Identity Setup**
   ```csharp
   builder.Services.AddIdentity<IdentityUser, IdentityRole>()
       .AddEntityFrameworkStores<ApplicationIdentityDbContext>();
   // Registers UserManager, RoleManager, SignInManager
   ```

4. **Auto-Migrations**
   ```csharp
   if (app.Environment.IsDevelopment())
       await app.ApplyMigrationsAsync(); // Auto-apply pending migrations
   ```

---

### **Mapping & Projection Flow**

```
Input Flow (Registration):
RegisterUserDto → UserMappings.ToEntity() → User Entity

Output Flow (Fetch):
User Entity → UserQueries.ProjectToDto() → UserDto
```

**Why use DTOs?**
- **Security:** Don't expose internal implementation details
- **Flexibility:** Can return different data shapes for different endpoints
- **Decoupling:** API contract independent of domain model
- **Validation:** Can validate input before mapping to entity

---

## Database Transaction Strategy

```csharp
// Both databases synchronized in one transaction
await using var transaction = await identityDbContext.Database.BeginTransactionAsync();
applicationDbContext.Database.SetDbConnection(identityDbContext.Database.GetDbConnection());
await applicationDbContext.Database.UseTransactionAsync(transaction.GetDbTransaction());

// Both operations must succeed together
await userManager.CreateAsync(identityUser, password);  // Identity DB
await applicationDbContext.SaveChangesAsync();          // Application DB

// Both commit together
await transaction.CommitAsync();
```

**Why two databases?**
- **Separation of Concerns:** Authentication logic isolated from business logic
- **Security:** Identity data protected by framework
- **Scalability:** Can scale independently
- **Standards:** Identity follows Microsoft conventions

---

## Summary Table

| Component | Purpose | Stores | Schema |
|-----------|---------|--------|--------|
| **User Model** | Domain entity for user data | Profile info (name, email, timestamps) | `auth_user` |
| **IdentityUser** | Authentication credentials | Password hash, security stamps | `identity` |
| **RegisterUserDto** | Request input | Unvalidated user registration data | N/A |
| **UserDto** | Response output | Safe user information for API | N/A |
| **AuthController** | Registration endpoint | Coordinates both DB operations | N/A |
| **UserController** | Query endpoint | Fetches user profiles | N/A |

---

## API Endpoints Quick Reference

| Method | Endpoint | Purpose | Input | Output |
|--------|----------|---------|-------|--------|
| POST | `/api/auth/register` | Register new user | `RegisterUserDto` | User ID |
| GET | `/api/users/{id}` | Get user profile | Email (URL) | `UserDto` |

---

## Deployment Architecture

```
Docker Container (Dockerfile)
├── ASP.NET Core 10.0 Runtime
└── Connects to PostgreSQL Database
    ├── Identity Schema (asp_net_users, etc.)
    └── auth_user Schema (users table)
```

Defined in `compose.yaml` for docker-compose orchestration.

---

## Important Notes

✅ **Yes, you need the User Model because:**
- ASP.NET Core Identity (`IdentityUser`) only handles **authentication**
- Your `User` model handles **application-specific data** (name, timestamps)
- They're linked by Email but stored separately

✅ **Two Databases because:**
- Identity is managed by ASP.NET Core framework
- Application data is your custom business logic
- Provides clear separation and security boundary

✅ **Why use transactions:**
- If password hashing fails, user profile isn't created
- If user profile save fails, identity user can be cleaned up
- Both succeed or both fail (atomic operation)

---

## Troubleshooting: Why POST /api/auth/refresh returns 401 Unauthorized

If you're able to register and login successfully but `POST /api/auth/refresh` returns `401 Unauthorized`, the most likely causes are:

1. Configuration key mismatch (most common)
   - The app binds JWT settings to `JwtAuthOptions` which expects `ExpirationInMinutes` and `RefreshTokenExpirationDays`.
   - If your `appsettings.*.json` uses keys like `ExpireMinutes` or `RefreshTokenExpireDays`, the bound values will be default (0), causing generated refresh tokens to have an immediate expiry and the refresh endpoint to return 401.

2. DTO/JSON shape mismatch
   - The `RefreshTokenDto` expects a JSON body with property `RefreshToken` (case-insensitive).
   - If client sends `token` or `refresh_token`, model binding will set `RefreshToken` to null and DB lookup will fail.

3. Database visibility or transaction issues
   - Refresh tokens are created in the identity DB (`identity` schema). If the DB row was not committed or a different connection/schema is used, the lookup will return null.

4. Token encoding/whitespace problems
   - Refresh tokens are Base64 strings. URL-encoding or trimming may change the token value when sent by the client.

Quick reproduction steps (PowerShell):

1. Run the API (development):

```powershell
Set-Location .\Auth.Api
dotnet run --urls "https://localhost:3001"
```

2. Register a user:

```powershell
$body = @{ Email = 'tester@example.com'; Name = 'Tester'; Password = 'P@ssw0rd!'; ConfirmPassword = 'P@ssw0rd!' } | ConvertTo-Json
Invoke-RestMethod -Uri 'https://localhost:3001/api/auth/register' -Method Post -Body $body -ContentType 'application/json'
```

3. Login and capture refresh token:

```powershell
$login = @{ Email = 'tester@example.com'; Password = 'P@ssw0rd!' } | ConvertTo-Json
$res = Invoke-RestMethod -Uri 'https://localhost:3001/api/auth/login' -Method Post -Body $login -ContentType 'application/json'
$refresh = $res.data.refreshToken
```

4. Call refresh (use the exact string returned by login):

```powershell
$body = @{ RefreshToken = $refresh } | ConvertTo-Json
Invoke-RestMethod -Uri 'https://localhost:3001/api/auth/refresh' -Method Post -Body $body -ContentType 'application/json'
```

If the last step returns 401:

- Check `appsettings.Development.json` (or production settings) and ensure the `Jwt` section contains `ExpirationInMinutes` and `RefreshTokenExpirationDays` with non-zero integers.
- Verify the refresh token stored in the DB (identity.RefreshTokens table) matches the value you sent.
- Add temporary logging in `AuthController.Refresh` to print the incoming DTO and DB lookup result.

Suggested immediate fixes:

- Fix config keys (already applied in this repo):
  - `ExpireMinutes` -> `ExpirationInMinutes`
  - `RefreshTokenExpireDays` -> `RefreshTokenExpirationDays`

- Ensure client sends the refresh token under property `RefreshToken` (or update `RefreshTokenDto` to accept alternate names).
