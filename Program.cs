using Microsoft.EntityFrameworkCore;
using SitIn.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()
    ));

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Index");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    // Add new columns to existing DB if they don't exist
    try
    {
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('SitInRecords') AND name = 'Room')
                ALTER TABLE SitInRecords ADD Room NVARCHAR(MAX) NULL;
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('SitInRecords') AND name = 'HasFeedback')
                ALTER TABLE SitInRecords ADD HasFeedback BIT NOT NULL DEFAULT 0;
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('SitInRecords') AND name = 'PcNumber')
                ALTER TABLE SitInRecords ADD PcNumber NVARCHAR(MAX) NULL;
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Announcements')
                CREATE TABLE Announcements (Id INT IDENTITY(1,1) PRIMARY KEY, Content NVARCHAR(MAX) NOT NULL, PostedBy NVARCHAR(MAX) NOT NULL, PostedDate DATETIME2 NOT NULL);
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'LabRules')
            BEGIN
                CREATE TABLE LabRules (Id INT IDENTITY(1,1) PRIMARY KEY, RuleText NVARCHAR(MAX) NOT NULL, [Order] INT NOT NULL DEFAULT 0, CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE());
                INSERT INTO LabRules (RuleText, [Order], CreatedAt) VALUES
                    ('No food, drinks, or smoking inside the computer laboratory.', 1, GETDATE()),
                    ('Students must log in using their official ID number.', 2, GETDATE()),
                    ('Use of computers is strictly for academic purposes only.', 3, GETDATE()),
                    ('Do not install unauthorized software or download inappropriate content.', 4, GETDATE()),
                    ('Handle all equipment with care. Report any damage immediately.', 5, GETDATE()),
                    ('Maintain cleanliness and orderliness at all times.', 6, GETDATE()),
                    ('Strictly observe silence and avoid making unnecessary noise.', 7, GETDATE()),
                    ('Mobile phones must be set to silent mode during laboratory hours.', 8, GETDATE()),
                    ('Students must sit in their assigned seats as designated by laboratory staff.', 9, GETDATE()),
                    ('Violations may result in suspension of laboratory privileges or disciplinary action.', 10, GETDATE());
            END
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Feedbacks')
                CREATE TABLE Feedbacks (Id INT IDENTITY(1,1) PRIMARY KEY, SitInRecordId INT NOT NULL REFERENCES SitInRecords(Id) ON DELETE CASCADE, IdNumber NVARCHAR(MAX) NOT NULL, FullName NVARCHAR(MAX) NOT NULL, Message NVARCHAR(MAX) NOT NULL, Rating INT NOT NULL DEFAULT 5, SubmittedAt DATETIME2 NOT NULL);
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Students') AND name = 'AccumulatedPoints')
                ALTER TABLE Students ADD AccumulatedPoints INT NOT NULL DEFAULT 0;
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PointRecords')
                CREATE TABLE PointRecords (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    IdNumber NVARCHAR(450) NOT NULL REFERENCES Students(IdNumber) ON DELETE CASCADE,
                    SitInRecordId INT NOT NULL REFERENCES SitInRecords(Id),
                    AwardedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                );

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Reservations')
                CREATE TABLE Reservations (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    IdNumber NVARCHAR(450) NOT NULL REFERENCES Students(IdNumber) ON DELETE CASCADE,
                    FullName NVARCHAR(MAX) NOT NULL,
                    Course NVARCHAR(MAX) NOT NULL,
                    YearLevel NVARCHAR(MAX) NOT NULL,
                    Room NVARCHAR(MAX) NOT NULL,
                    PcNumber NVARCHAR(MAX) NULL,
                    Reason NVARCHAR(MAX) NOT NULL,
                    ReservationDate DATETIME2 NOT NULL,
                    TimeSlot NVARCHAR(MAX) NOT NULL,
                    Status NVARCHAR(50) NOT NULL DEFAULT 'Pending',
                    AdminRemarks NVARCHAR(MAX) NULL,
                    RequestedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                    DecidedAt DATETIME2 NULL
                );
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PcOverrides')
                CREATE TABLE PcOverrides (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    Room NVARCHAR(MAX) NOT NULL,
                    PcNumber NVARCHAR(MAX) NOT NULL,
                    Status NVARCHAR(50) NOT NULL DEFAULT 'Free',
                    UpdatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                );
        ");
    }
    catch (Exception ex)
    {
        Console.WriteLine("DB patch warning: " + ex.Message);
    }
}

app.Run();
