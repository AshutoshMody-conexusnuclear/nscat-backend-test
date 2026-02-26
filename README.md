# SCAT Backend API

Safety Culture Assessment Tool - ASP.NET Core Web API for managing safety culture assessments at nuclear power utilities.

## Overview

SCAT is a multi-tenant web application that helps nuclear power utilities conduct, manage, and analyze safety culture assessments. This repository contains the backend API; the frontend client application is located in the parent directory.

### Key Features

- **Multi-tenant Architecture**: Separate data and access per utility organization
- **Assessment Management**: Create and manage activities (assessments) with team-based access control
- **Survey Tools**: Create surveys from question pools, distribute online or via printable forms, collect responses
- **Interview Management**: Conduct structured interviews or focus groups with team members
- **Observations & Recommendations**: Track field observations and generate findings
- **Hard Copy Processing**: Generate printable survey forms and extract responses from scanned PDFs using OCR
- **Reporting**: Multiple report types including real-time results, trending analysis, and data exports
- **Theme Tagging**: Categorize and analyze responses using custom themes
- **ISF Integration**: Map questions to the International Safety Framework hierarchy

## Technology Stack

- **.NET 5.0** - ASP.NET Core Web API
- **Entity Framework Core 5.0** - ORM with SQL Server
- **ASP.NET Identity** - User authentication and management
- **JWT Bearer Authentication** - Stateless token-based auth
- **AutoMapper** - Object mapping
- **Swagger/OpenAPI** - API documentation (development only)
- **LEADTOOLS 21** - OCR and document processing (commercial license required)
- **DocX** - Word document generation

## Prerequisites

- .NET 5.0 SDK
- SQL Server (2016 or later)
- Visual Studio 2019+ or VS Code with C# extension
- LEADTOOLS 21 license files (for hard copy survey processing)

## Getting Started

### 1. Clone and Open

```bash
cd nscat-backend
code .
```

### 2. Configure Database

Edit [SCAT.API/appsettings.json](SCAT.API/appsettings.json):

```json
{
  "ConnectionStrings": {
    "ScatDbConnection": "Server=YOUR_SERVER;Database=SCAT_Dev;Integrated Security=true;MultipleActiveResultSets=true"
  }
}
```

### 3. Create Database

```bash
# Create database and apply migrations
dotnet ef database update --project SCAT.Data --startup-project SCAT.API
```

This will create all tables and seed initial data including:
- Utility organizations
- ISF framework hierarchy
- Standard question answer templates

### 4. Configure Root User

Edit [SCAT.API/appsettings.json](SCAT.API/appsettings.json):

```json
{
  "MasterUserEmail": "admin@yourdomain.com",
  "MasterUserPassword": "YourSecurePassword123!",
  "JwtSecurityKey": "YourRandomSecretKeyThatIsAtLeast32CharactersLong"
}
```

The root user (COG Admin) is automatically created on first run.

### 5. Run the API

```bash
dotnet run --project SCAT.API
```

The API will start at `https://localhost:5001` (HTTPS) and `http://localhost:5000` (HTTP).

In development mode, Swagger UI is available at `https://localhost:5001/swagger`.

### 6. Test Authentication

**Login Request**:
```http
POST /api/Account/Login
Content-Type: application/json

{
  "email": "admin@yourdomain.com",
  "password": "YourSecurePassword123!"
}
```

**Response**:
```json
{
  "email": "admin@yourdomain.com",
  "isAuthenticated": true,
  "bearerToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "validTo": "2026-01-22T10:00:00Z",
  "isCogAdmin": true,
  "isUtilityAdmin": false
}
```

Use the `bearerToken` in subsequent requests:
```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

## Solution Structure

```
SCAT.sln
├── SCAT.Domain/           # Domain entities and business logic
│   ├── Assessment/        # Assessment (Activity) entities
│   ├── Survey/           # Survey and response entities
│   ├── Interview/        # Interview entities
│   ├── ISF/              # International Safety Framework
│   ├── QuestionPool/     # Question templates
│   ├── Observation/      # Observation entities
│   ├── Recommendation/   # Findings and action items
│   ├── LessonsLearned/   # Lessons learned
│   ├── Themes/           # Theme tagging system
│   ├── Training/         # Training session tracking
│   ├── UserAccount.cs    # User entity
│   ├── Utility.cs        # Organization entity
│   └── ClaimStore.cs     # Authorization claims
│
├── SCAT.Data/             # Data access layer
│   ├── ScatDbContext.cs   # EF Core DbContext
│   └── SeedData.cs        # Database seed data
│
├── SCAT.API/              # Web API layer
│   ├── Controllers/       # API endpoints
│   ├── Repositories/      # Data access repositories
│   ├── Services/          # Business logic services
│   │   ├── Reports/       # Report generation
│   │   └── SurveyHardCopy/ # Hard copy processing
│   ├── ViewModels/        # DTOs and AutoMapper profiles
│   ├── Program.cs         # Application entry point
│   ├── Startup.cs         # Service configuration
│   └── appsettings.json   # Configuration
│
└── SCAT.SurveyPdfReader/  # OCR utility for scanned forms
    └── Program.cs         # Standalone console app
```

## Domain Model

### Core Entities

**Assessment** (also called "Activity") - Root aggregate containing:
- Title, date, and owning utility
- Team leaders and team members with granular permissions
- Survey, interviews, observations, recommendations
- Lock status (locked activities are read-only archives)

**Utility** - Organization/company
- Owner of assessments and users
- Custom rating labels (Positive/Neutral/Negative)

**UserAccount** - User with authentication and authorization
- Email-based username
- Assigned to one utility
- Can have COG Admin and/or Utility Admin claims
- Can be team member on multiple assessments

**Survey** - Questionnaire
- Composed of questions from QuestionPool
- Can be distributed online or printed
- Responses stored as SurveyResponse

**Interview** - Structured interview
- Can run as focus group (multiple interviewees)
- Team members record responses
- Responses stored as InterviewResponse

**QuestionPool** - Reusable question template
- Multiple question types (multiple choice, Likert, text, yes/no)
- Mapped to ISF framework
- Can be added to surveys or interviews

**ISF** - International Safety Framework (3-level hierarchy)
- Used to categorize questions and analyze results
- IsfLevel1 -> IsfLevel2 structure

**Theme** - Tag for categorizing content
- Applied to observations, recommendations, lessons learned
- Used for thematic analysis in reports

**Observation** - Field observation during assessment

**Recommendation** - Finding or action item from assessment

**LessonLearned** - Captured lesson from assessment

### Security Model

**Roles**:
- **COG Admin**: Super administrator (can access all utilities, unlock locked activities)
- **Utility Admin**: Admin within their utility (can create activities, manage users, lock activities)
- **Team Member**: Assigned to specific activities with granular permissions

**Activity Permissions** (for team members):
- Survey: Read, Write
- Interview: Read, Write
- Focus Group: Read, Write
- Observation: Read, Write
- Lessons Learned: Read, Write
- Report: Read
- Survey Comments: Read, Write
- Survey Ratings: Read, Write
- Recommendation: Read, Write

## API Endpoints

### Authentication
- `POST /api/Account/Login` - Login and get JWT token
- `POST /api/Account/Logout` - Logout
- `POST /api/Account/Register` - Register new user (Admin only)
- `PUT /api/Account/UpdateUser` - Update user (Admin only)
- `PUT /api/Account/ChangeOwnPassword` - Change own password
- `GET /api/Account/GetCurrent` - Get current user info
- `GET /api/Account/GetAll` - Get all enabled users
- `GET /api/Account/GetForAdmin` - Get users for admin (Admin only)

### Activities
- `GET /api/Activity/GetTitles` - Get all accessible activities
- `GET /api/Activity/Get/{id}` - Get activity details
- `POST /api/Activity/CreateNew` - Create new activity (Admin only)
- `PUT /api/Activity/SetProperties` - Update activity properties
- `POST /api/Activity/SaveTeamMember` - Add/update team member
- `DELETE /api/Activity/RemoveTeamMember` - Remove team member
- `PUT /api/Activity/SetLock/{id}` - Lock/unlock activity

### Surveys
- `GET /api/SurveyComposer/GetAll` - Get surveys for activity
- `POST /api/SurveyComposer/CreateNew` - Create new survey
- `PUT /api/SurveyComposer/Update` - Update survey
- `DELETE /api/SurveyComposer/Delete/{id}` - Delete survey
- `GET /api/SurveyResponse/GetAll/{surveyId}` - Get all responses
- `POST /api/SurveyResponse/Save` - Save/update response

### Interviews
- `GET /api/InterviewComposer/GetAll` - Get interviews for activity
- `POST /api/InterviewComposer/CreateNew` - Create new interview
- `PUT /api/InterviewComposer/Update` - Update interview
- `DELETE /api/InterviewComposer/Delete/{id}` - Delete interview
- `GET /api/InterviewResponse/Get/{interviewId}` - Get interview response
- `POST /api/InterviewResponse/Save` - Save/update response

### Reports
- `GET /api/Report/SurveyResponseExport/{activityId}` - Export survey responses (CSV)
- `GET /api/Report/InterviewResponseExport/{activityId}` - Export interview responses (CSV)
- `GET /api/Report/ObservationsExport/{activityId}` - Export observations (CSV)
- `GET /api/Report/RealtimeSurveyDownload/{surveyId}/{low}/{high}` - Survey results report (CSV)
- `GET /api/Report/RealtimeInterview/{activityId}` - Interview results (JSON)
- `GET /api/Report/RealtimeInterviewDownload/{activityId}` - Interview results (CSV)
- `GET /api/Report/Themes/{activityId}` - Themes report (JSON)
- `GET /api/Report/ThemesDownload/{activityId}` - Themes report (CSV)
- `GET /api/Report/Trending?activityIDs=1,2,3` - Trending analysis (JSON)
- `GET /api/Report/SurveyInterviewComparison/{activityId}` - Comparison report (JSON)
- `GET /api/Report/CulturalPatternRankOrder` - Cultural pattern analysis (Admin only)

### Other
- `GET /api/QuestionPool/*` - Question pool management
- `GET /api/Isf/*` - ISF framework queries
- `GET /api/Observation/*` - Observation CRUD
- `GET /api/Recommendation/*` - Recommendation CRUD
- `GET /api/LessonLearned/*` - Lesson learned CRUD
- `GET /api/Theme/*` - Theme management
- `GET /api/Utility/*` - Utility management (Admin only)

## Configuration Reference

### Required Settings

| Setting | Description |
|---------|-------------|
| `ConnectionStrings:ScatDbConnection` | SQL Server connection string |
| `ScatDbTimeoutSeconds` | Command timeout (default: 120) |
| `MasterUserEmail` | Root COG admin email |
| `MasterUserPassword` | Root COG admin password |
| `JwtSecurityKey` | Secret key for JWT signing (min 32 chars) |
| `JwtIssuer` | JWT issuer claim |
| `JwtAudience` | JWT audience claim |
| `JwtExpiryInDays` | Token expiration (default: 1) |

### Optional Settings

| Setting | Description | Default |
|---------|-------------|---------|
| `ScatStorage` | File storage root path | (empty) |
| `UploadSurveyRecorder` | Path to SurveyPdfReader.exe | (empty) |
| `LeadToolLicFile` | LEADTOOLS license file path | (empty) |
| `LeadToolKeyFile` | LEADTOOLS key file path | (empty) |
| `LeadToolOcrRuntimePath` | LEADTOOLS OCR runtime path | (empty) |
| `XceedLicense` | Xceed DocX license key | (empty) |
| `RTSR_ConfidentialityThreshold` | Min responses to show dept in reports | 5 |

## Development

### Database Migrations

```bash
# Add new migration
dotnet ef migrations add MigrationName --project SCAT.Data --startup-project SCAT.API

# Update database
dotnet ef database update --project SCAT.Data --startup-project SCAT.API

# Rollback to specific migration
dotnet ef database update PreviousMigrationName --project SCAT.Data --startup-project SCAT.API

# Generate SQL script
dotnet ef migrations script --project SCAT.Data --startup-project SCAT.API -o migration.sql
```

### Adding a New Feature

1. **Domain Entity**: Add entity class to `SCAT.Domain`
2. **DbContext**: Add `DbSet<T>` to `ScatDbContext.cs`
3. **Migration**: `dotnet ef migrations add AddFeatureName`
4. **Repository**: Create interface and implementation in `SCAT.API/Repositories`
5. **Service** (optional): Create business logic service in `SCAT.API/Services`
6. **ViewModels**: Create request/response DTOs in `SCAT.API/ViewModels`
7. **AutoMapper**: Add mapping profile in `MappingProfile.cs`
8. **Controller**: Add API endpoints in `SCAT.API/Controllers`
9. **DI Registration**: Register services in `Startup.ConfigureServices`

### Debugging

#### Enable EF Core Query Logging

In [Startup.cs](SCAT.API/Startup.cs):
```csharp
services.AddDbContext<ScatDbContext>(opt =>
    opt.UseSqlServer(...)
    .EnableSensitiveDataLogging()  // Uncomment this line
    .LogTo(Console.WriteLine)      // Uncomment this line
);
```

#### Enable Developer Exception Page

In [Startup.cs](SCAT.API/Startup.cs):
```csharp
if (env.IsDevelopment())
{
    app.UseDeveloperExceptionPage();  // Change #if false to enable
    // ...
}
```

## Hard Copy Survey Processing

### Generate Printable Form

1. Create survey using Survey Composer
2. Call `POST /api/SurveyHardCopy/CreateBlankForm/{surveyId}`
3. System generates Word document with QR code and fields
4. Print and distribute forms

### Extract Responses from Scanned PDFs

1. Scan completed forms to PDF
2. Upload PDF to configured `ScatStorage` path
3. Run `SurveyPdfReader.exe <surveyId> <pdfPath>`
4. Utility uses LEADTOOLS OCR to extract responses
5. Responses are written to database

### Requirements
- LEADTOOLS 21 license files must be present
- OCR runtime files must be accessible
- Scanned forms must have readable QR/barcode

## Deployment

See [SCAT Release Note for Code conv.md](../SCAT%20Release%20Note%20for%20Code%20conv.md) in parent directory for full deployment instructions.

### Quick Deployment Checklist

1. Build release: `dotnet publish -c Release`
2. Configure production `appsettings.json`:
   - Database connection string
   - JWT security key (generate secure random key)
   - Master user credentials
   - File storage paths
   - LEADTOOLS paths and licenses
3. Create/update database using SQL scripts
4. Configure IIS or hosting environment
5. Set up HTTPS with valid certificate
6. Test root user login
7. Clean up test data if migrating from UAT

## License & Legal

This project uses commercial third-party components:
- **LEADTOOLS 21**: Commercial OCR SDK (license required)
- Check [LEADTOOLS License Agreement](https://www.leadtools.com/downloads/evaluation/license-agreement) for terms

## Support

For issues, questions, or contributions, contact the development team.

---

**Note for Developers**: For detailed architectural documentation and Claude Code specific guidance, see [CLAUDE.md](CLAUDE.md).
