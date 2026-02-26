# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

SCAT (Safety Culture Assessment Tool) Backend API - A .NET 5.0 ASP.NET Core Web API for managing safety culture assessments at nuclear power utilities. This is the server-side component; the client application is in the parent directory.

## Build and Run Commands

### Building
```bash
# Build the entire solution
dotnet build SCAT.sln

# Build specific project
dotnet build SCAT.API/SCAT.API.csproj

# Build for release
dotnet build SCAT.sln -c Release
```

### Running
```bash
# Run the API (Development mode with Swagger)
dotnet run --project SCAT.API/SCAT.API.csproj

# Run with specific environment
dotnet run --project SCAT.API/SCAT.API.csproj --environment Development
```

### Database Migrations
```bash
# Add a new migration
dotnet ef migrations add MigrationName --project SCAT.Data --startup-project SCAT.API

# Update database
dotnet ef database update --project SCAT.Data --startup-project SCAT.API

# Generate SQL script from migrations
dotnet ef migrations script --project SCAT.Data --startup-project SCAT.API
```

### Testing
Note: This solution does not currently have a test project.

## Solution Architecture

### Project Structure
- **SCAT.Domain**: Domain entities, business logic, and constants
- **SCAT.Data**: EF Core DbContext, migrations, and seed data
- **SCAT.API**: Controllers, repositories, services, and ViewModels (API layer)
- **SCAT.SurveyPdfReader**: Standalone utility for OCR extraction of scanned survey forms

### Domain Model Hierarchy

**Assessment (Activity)** is the root aggregate containing:
- Survey (questionnaire for participants)
- Interviews (structured interviews or focus groups)
- Observations
- Recommendations (findings/action items)
- Team Leaders and Team Members (with granular permissions)
- Related to a Utility (multi-tenant owner)

**ISF (International Safety Framework)** is a 3-level hierarchical classification system used to categorize questions and responses.

**QuestionPool** contains reusable questions that can be added to Surveys or Interviews. Question types include:
- Multiple choice (single/multi-select)
- Likert scale
- Free text
- Yes/No

### Key Architectural Patterns

1. **Repository Pattern**: Data access is abstracted through repository interfaces ([SCAT.API/Repositories](SCAT.API/Repositories))
2. **Service Layer**: Business logic in services ([SCAT.API/Services](SCAT.API/Services))
3. **ViewModels**: Request/response DTOs with AutoMapper for mapping ([SCAT.API/ViewModels](SCAT.API/ViewModels))
4. **Dependency Injection**: All services registered in [Startup.cs:41-63](SCAT.API/Startup.cs#L41-L63)

### Security Architecture

**Authentication**: JWT Bearer tokens issued on login, validated on each request

**Authorization Roles**:
- **COG Admin**: Super administrator from the COG organization (can unlock locked activities)
- **Utility Admin**: Administrator within their own utility (can create activities, manage users, lock activities)
- **Team Member**: Assigned to activities with granular permissions:
  - Survey (Read/Write)
  - Interview (Read/Write)
  - Focus Group (Read/Write)
  - Observation (Read/Write)
  - Lessons Learned (Read/Write)
  - Report (Read)
  - Survey Comments/Ratings (Read/Write)
  - Recommendation (Read/Write)

**Activity Locking**: Locked activities are read-only archives. Only Utility Admins can lock; only COG Admins can unlock.

**Access Control Logic**: Implemented in repositories (see [ActivityRepo.cs](SCAT.API/Repositories/ActivityRepo.cs) for example pattern)

### Report Generation

Multiple report types generate CSV exports:
- Survey Response Export (raw survey data)
- Interview Response Export (raw interview data)
- Observation Export
- Real-time Survey Results (aggregated statistics)
- Real-time Interview Results
- Cultural Pattern Rank Order (cross-utility analysis)
- Themes Report
- Trending Report (multi-activity comparison)
- Survey/Interview Comparison

Reports implement a common pattern: RunReport() builds data, then Results() or CsvResults() returns output.

### Hard Copy Survey Processing

The system can generate printable survey forms and later extract responses from scanned PDFs:

1. **Generation**: [SurveyHardCopy services](SCAT.API/Services/SurveyHardCopy) create Word documents with QR codes/barcodes
2. **Extraction**: [SCAT.SurveyPdfReader](SCAT.HardcopyReader) uses LEADTOOLS OCR to read scanned forms and extract responses
3. **Recording**: Extracted data is written back to the database

## Configuration

All configuration is in [appsettings.json](SCAT.API/appsettings.json):

**Critical Settings**:
- `ConnectionStrings:ScatDbConnection`: SQL Server connection string
- `ScatDbTimeoutSeconds`: Command timeout (120 seconds default)
- `MasterUserEmail` / `MasterUserPassword`: Root COG admin account credentials
- `JwtSecurityKey` / `JwtIssuer` / `JwtAudience` / `JwtExpiryInDays`: JWT configuration
- `ScatStorage`: File storage root path
- `UploadSurveyRecorder`: Path to SurveyPdfReader.exe
- `LeadToolLicFile` / `LeadToolKeyFile` / `LeadToolOcrRuntimePath`: LEADTOOLS licensing
- `RTSR_ConfidentialityThreshold`: Minimum responses before showing department in reports (default: 5)

## Development Notes

### Database Context
- All entities use NoTracking by default ([Startup.cs:100](SCAT.API/Startup.cs#L100))
- Use `.Attach()` when updating existing entities
- Seed data is applied via [SeedData.SeedStaticData()](SCAT.Data/SeedData.cs) during OnModelCreating

### User Authentication Flow
1. Client POSTs to `/api/Account/Login` with credentials
2. [ScatIdentityService](SCAT.API/Services/ScatIdentityService.cs) validates and generates JWT
3. JWT includes claims for COG Admin and/or Utility Admin roles
4. All subsequent requests include JWT in Authorization header
5. Controllers use `HttpContext.User.Identity.Name` to get user email

### Common Repository Pattern
```csharp
// Get user account from email in HTTP context
UserAccount user = dbContext.GetUserAccount(HttpContext.User.Identity.Name);

// Check permissions and query
var result = await dbContext.SomeEntity
    .Where(e => /* security filter based on user */)
    .Where(e => /* business logic filter */)
    .Select(e => /* projection to ViewModel */)
    .FirstOrDefaultAsync();

// Throw if not found or access denied
if (result == null)
{
    ScatException.Throw("Not found or access denied", ScatException.ErrorCode.NotFound);
}
```

### Error Handling
- Custom exceptions use [ScatException](SCAT.API/Services/ScatException.cs)
- Global exception handler configured in [Startup.cs](SCAT.API/Startup.cs) via ErrorController
- Standard error codes: BadRequest, NotFound, Conflict, MissingParameters, Unknown

### ViewModels and Mapping
- Separate ViewModels for requests (ReqVm) and responses (RspVm/Out)
- AutoMapper profiles in [MappingProfile.cs](SCAT.API/ViewModels/MappingProfiles/MappingProfile.cs)
- Complex mappings done manually in repositories/services

## External Dependencies

### LEADTOOLS 21
Commercial OCR and document processing SDK. License files must be configured in appsettings.json. Used for:
- Barcode reading (survey form identification)
- OCR text extraction (handwritten responses)
- PDF processing

### DocX
Open-source library for Word document generation. Used to create printable survey forms.

## Deployment Notes

From the release notes document:
1. Extract SCAT.zip to IIS Physical Path
2. Place SCAT_SurveyExtractor as peer to SCAT folder
3. Place LEADTOOLS21 folder as peer to SCAT folder
4. Update appsettings.json with production database and paths
5. Run SQL scripts to create/update database schema
6. Start IIS site and browse to trigger app initialization
7. Login with root user from appsettings.json
8. Disable test user accounts if migrating from UAT

## Common Development Scenarios

### Adding a New Controller Endpoint
1. Add route constant in controller
2. Add method with HttpGet/Post/Put/Delete and Route attributes
3. Extract claims if needed: `ClaimStore.InspectClaims(HttpContext.User.Claims)`
4. Call repository/service method
5. Return Ok() with result or throw ScatException

### Adding a New Domain Entity
1. Create entity class in appropriate [SCAT.Domain](SCAT.Domain) subfolder
2. Add DbSet to [ScatDbContext](SCAT.Data/ScatDbContext.cs)
3. Configure relationships in `OnModelCreating` if needed
4. Create migration: `dotnet ef migrations add AddEntityName`
5. Create repository interface and implementation
6. Register repository in [Startup.cs](SCAT.API/Startup.cs) ConfigureServices
7. Create ViewModels and AutoMapper profile

### Adding a New Report
1. Create report class in [Services/Reports](SCAT.API/Services/Reports)
2. Implement `RunReport()` method to build data
3. Implement `Results()` and/or `CsvResults()` methods
4. Add controller methods for preview and download in [ReportController](SCAT.API/Controllers/ReportController.cs)
5. Use security checks via `activitySecurity.TryReadReportByActivity()`

### Modifying Authorization
- Add new policies in [Startup.cs:155-160](SCAT.API/Startup.cs#L155-L160)
- Define new claims in [ClaimStore.cs](SCAT.Domain/ClaimStore.cs)
- Add claims to users during registration/update in ScatIdentityService
- Apply `[Authorize(Policy = "PolicyName")]` to controllers/actions
