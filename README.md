# ASP.NET Core Identity + JWT Authentication API

A simple ASP.NET Core Minimal API project demonstrating:

- ASP.NET Core Identity
- JWT Authentication
- Role-based Authorization
- Claim-based Authorization
- PostgreSQL + Entity Framework Core

---

# Features

- User Registration
- JWT Token Generation
- Identity-based Login
- Role & Claim Authorization
- Policy-based Protection

---

# Technologies

- ASP.NET Core Minimal API
- ASP.NET Core Identity
- Entity Framework Core
- PostgreSQL
- JWT Bearer Authentication

---

# Setup

## Install Packages

```bash
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add package Microsoft.EntityFrameworkCore
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
```

## Run Migration

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Run Project

```bash
dotnet run
```

---

# Database Connection

```csharp
Host=localhost;
Port=6022;
Database=authorization;
Username=postgres;
Password=12345
```

---

# JWT Configuration

```csharp
Issuer  = "learning-identity-framework"
Audience = "learning-identity-framework"
```

---

# API Endpoints

## Register

```http
POST /register?email=test@ait.com&password=123
```

---

## Login

```http
GET /login-from-database?email=alamin@ait.com&password=123
```

Response:

```json
{
  "token": "your-jwt-token"
}
```

---

# Protected Routes

| Route | Requirement |
|---|---|
| `/ait-resources` | org = ait |
| `/ait-resources-admin` | org = ait + role = admin |
| `/optimizely-resources` | org = optimizely |
| `/fieldnation-resources` | org = fieldnation |

---

# Authorization Header

```http
Authorization: Bearer your-token
```

---

# Example Users

## Admin

```txt
alamin@ait.com
```

## Normal User

```txt
user@ait.com
```

---

# Security Note

Weak password settings are used for educational purposes only.

Do NOT use these settings in production.