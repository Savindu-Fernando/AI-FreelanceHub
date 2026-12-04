/* =====================================================================
   AI Projects and Services Freelancing Platform
   Database : AIFreelanceDB      (SQL Server / SSMS)
   Script   : Create database + all 17 tables with constraints
   Run each section (separated by GO) in order.
   ===================================================================== */

-- ---------------------------------------------------------------------
-- 0. DATABASE
-- ---------------------------------------------------------------------
IF DB_ID('AIFreelanceDB') IS NULL
    CREATE DATABASE AIFreelanceDB;
GO

USE AIFreelanceDB;
GO

/* =====================================================================
   1. LOGIN + STAFF TABLES (created first because other tables reference them)
   ===================================================================== */

-- 1.1 UserAccount (login credentials + role) ---------------------------
CREATE TABLE UserAccount (
    UserID        INT IDENTITY(1,1) NOT NULL,
    Email         NVARCHAR(100)     NOT NULL,
    PasswordHash  NVARCHAR(255)     NOT NULL,
    UserRole      NVARCHAR(15)      NOT NULL,
    IsActive      BIT               NOT NULL CONSTRAINT DF_UserAccount_Active  DEFAULT (1),
    CreatedDate   DATE              NOT NULL CONSTRAINT DF_UserAccount_Created DEFAULT (GETDATE()),
    LastLogin     DATETIME          NULL,
    CONSTRAINT PK_UserAccount       PRIMARY KEY (UserID),
    CONSTRAINT UQ_UserAccount_Email UNIQUE (Email),
    CONSTRAINT CK_UserAccount_Role  CHECK (UserRole IN ('Admin','Manager','Client','Freelancer'))
);
GO

-- 1.2 Admin (manages users, payments, disputes, categories) ------------
CREATE TABLE Admin (
    AdminID     INT IDENTITY(1,1)  NOT NULL,
    UserID      INT                NOT NULL,
    FirstName   NVARCHAR(50)       NOT NULL,
    LastName    NVARCHAR(50)       NOT NULL,
    Phone       NVARCHAR(20)       NULL,
    HireDate    DATE               NOT NULL CONSTRAINT DF_Admin_HireDate DEFAULT (GETDATE()),
    Status      NVARCHAR(10)       NOT NULL CONSTRAINT DF_Admin_Status   DEFAULT ('Active'),
    CONSTRAINT PK_Admin        PRIMARY KEY (AdminID),
    CONSTRAINT UQ_Admin_User   UNIQUE (UserID),
    CONSTRAINT FK_Admin_User   FOREIGN KEY (UserID) REFERENCES UserAccount(UserID),
    CONSTRAINT CK_Admin_Status CHECK (Status IN ('Active','Inactive'))
);
GO

-- 1.3 Manager (views analytics, creates reports) -----------------------
CREATE TABLE Manager (
    ManagerID   INT IDENTITY(1,1)  NOT NULL,
    UserID      INT                NOT NULL,
    FirstName   NVARCHAR(50)       NOT NULL,
    LastName    NVARCHAR(50)       NOT NULL,
    Phone       NVARCHAR(20)       NULL,
    Department  NVARCHAR(50)       NOT NULL,
    HireDate    DATE               NOT NULL CONSTRAINT DF_Manager_HireDate DEFAULT (GETDATE()),
    Status      NVARCHAR(10)       NOT NULL CONSTRAINT DF_Manager_Status   DEFAULT ('Active'),
    CONSTRAINT PK_Manager        PRIMARY KEY (ManagerID),
    CONSTRAINT UQ_Manager_User   UNIQUE (UserID),
    CONSTRAINT FK_Manager_User   FOREIGN KEY (UserID) REFERENCES UserAccount(UserID),
    CONSTRAINT CK_Manager_Status CHECK (Status IN ('Active','Inactive'))
);
GO

/* =====================================================================
   2. USER TABLES
   ===================================================================== */

-- 2.1 Freelancer -------------------------------------------------------
CREATE TABLE Freelancer (
    FreelancerID      INT IDENTITY(1,1) NOT NULL,
    FirstName         NVARCHAR(50)      NOT NULL,
    LastName          NVARCHAR(50)      NOT NULL,
    UserID            INT               NOT NULL,
    Phone             NVARCHAR(20)      NULL,
    Country           NVARCHAR(50)      NOT NULL,
    HourlyRate        DECIMAL(10,2)     NOT NULL,
    Bio               NVARCHAR(500)     NULL,
    JoinDate          DATE              NOT NULL CONSTRAINT DF_Freelancer_JoinDate DEFAULT (GETDATE()),
    AccountStatus     NVARCHAR(15)      NOT NULL CONSTRAINT DF_Freelancer_Status   DEFAULT ('Pending'),
    ApprovedByAdminID INT               NULL,
    CONSTRAINT PK_Freelancer         PRIMARY KEY (FreelancerID),
    CONSTRAINT UQ_Freelancer_User    UNIQUE (UserID),
    CONSTRAINT FK_Freelancer_User    FOREIGN KEY (UserID) REFERENCES UserAccount(UserID),
    CONSTRAINT CK_Freelancer_Rate    CHECK (HourlyRate >= 0),
    CONSTRAINT CK_Freelancer_Status  CHECK (AccountStatus IN ('Pending','Active','Suspended','Closed')),
    CONSTRAINT FK_Freelancer_Admin   FOREIGN KEY (ApprovedByAdminID) REFERENCES Admin(AdminID)
);
GO

-- 2.2 Client -----------------------------------------------------------
CREATE TABLE Client (
    ClientID          INT IDENTITY(1,1) NOT NULL,
    OrganizationName  NVARCHAR(100)     NOT NULL,
    ContactPerson     NVARCHAR(100)     NOT NULL,
    UserID            INT               NOT NULL,
    Phone             NVARCHAR(20)      NULL,
    Country           NVARCHAR(50)      NOT NULL,
    Industry          NVARCHAR(50)      NULL,
    JoinDate          DATE              NOT NULL CONSTRAINT DF_Client_JoinDate DEFAULT (GETDATE()),
    AccountStatus     NVARCHAR(15)      NOT NULL CONSTRAINT DF_Client_Status   DEFAULT ('Pending'),
    ApprovedByAdminID INT               NULL,
    CONSTRAINT PK_Client          PRIMARY KEY (ClientID),
    CONSTRAINT UQ_Client_User     UNIQUE (UserID),
    CONSTRAINT FK_Client_User     FOREIGN KEY (UserID) REFERENCES UserAccount(UserID),
    CONSTRAINT CK_Client_Status   CHECK (AccountStatus IN ('Pending','Active','Suspended','Closed')),
    CONSTRAINT FK_Client_Admin    FOREIGN KEY (ApprovedByAdminID) REFERENCES Admin(AdminID)
);
GO

/* =====================================================================
   3. AI SKILL / SERVICE TABLES
   ===================================================================== */

-- 3.1 AISkillCategory --------------------------------------------------
CREATE TABLE AISkillCategory (
    CategoryID    INT IDENTITY(1,1) NOT NULL,
    CategoryName  NVARCHAR(50)      NOT NULL,
    Description   NVARCHAR(200)     NULL,
    CONSTRAINT PK_AISkillCategory      PRIMARY KEY (CategoryID),
    CONSTRAINT UQ_AISkillCategory_Name UNIQUE (CategoryName)
);
GO

-- 3.2 AISkill ----------------------------------------------------------
CREATE TABLE AISkill (
    SkillID     INT IDENTITY(1,1) NOT NULL,
    CategoryID  INT               NOT NULL,
    SkillName   NVARCHAR(80)      NOT NULL,
    CONSTRAINT PK_AISkill          PRIMARY KEY (SkillID),
    CONSTRAINT UQ_AISkill_Name     UNIQUE (SkillName),
    CONSTRAINT FK_AISkill_Category FOREIGN KEY (CategoryID) REFERENCES AISkillCategory(CategoryID)
);
GO

-- 3.3 AIService --------------------------------------------------------
CREATE TABLE AIService (
    ServiceID    INT IDENTITY(1,1) NOT NULL,
    CategoryID   INT               NOT NULL,
    ServiceName  NVARCHAR(100)     NOT NULL,
    Description  NVARCHAR(300)     NULL,
    BasePrice    DECIMAL(10,2)     NOT NULL,
    CONSTRAINT PK_AIService          PRIMARY KEY (ServiceID),
    CONSTRAINT UQ_AIService_Name     UNIQUE (ServiceName),
    CONSTRAINT CK_AIService_Price    CHECK (BasePrice > 0),
    CONSTRAINT FK_AIService_Category FOREIGN KEY (CategoryID) REFERENCES AISkillCategory(CategoryID)
);
GO

-- 3.4 FreelancerSkill (junction: Freelancer M:N AISkill) ----------------
CREATE TABLE FreelancerSkill (
    FreelancerID     INT          NOT NULL,
    SkillID          INT          NOT NULL,
    ProficiencyLevel NVARCHAR(15) NOT NULL,
    YearsExperience  INT          NOT NULL CONSTRAINT DF_FSkill_Years DEFAULT (0),
    CONSTRAINT PK_FreelancerSkill       PRIMARY KEY (FreelancerID, SkillID),
    CONSTRAINT FK_FSkill_Freelancer     FOREIGN KEY (FreelancerID) REFERENCES Freelancer(FreelancerID),
    CONSTRAINT FK_FSkill_Skill          FOREIGN KEY (SkillID)      REFERENCES AISkill(SkillID),
    CONSTRAINT CK_FSkill_Level          CHECK (ProficiencyLevel IN ('Beginner','Intermediate','Advanced','Expert')),
    CONSTRAINT CK_FSkill_Years          CHECK (YearsExperience >= 0)
);
GO

-- 3.5 FreelancerService (junction: Freelancer M:N AIService) -------------
CREATE TABLE FreelancerService (
    FreelancerID INT           NOT NULL,
    ServiceID    INT           NOT NULL,
    CustomRate   DECIMAL(10,2) NOT NULL,
    CONSTRAINT PK_FreelancerService    PRIMARY KEY (FreelancerID, ServiceID),
    CONSTRAINT FK_FService_Freelancer  FOREIGN KEY (FreelancerID) REFERENCES Freelancer(FreelancerID),
    CONSTRAINT FK_FService_Service     FOREIGN KEY (ServiceID)    REFERENCES AIService(ServiceID),
    CONSTRAINT CK_FService_Rate        CHECK (CustomRate > 0)
);
GO

/* =====================================================================
   4. PROJECT TABLES
   ===================================================================== */

-- 4.1 Project ----------------------------------------------------------
CREATE TABLE Project (
    ProjectID     INT IDENTITY(1,1) NOT NULL,
    ClientID      INT               NOT NULL,
    Title         NVARCHAR(150)     NOT NULL,
    Description   NVARCHAR(1000)    NULL,
    Budget        DECIMAL(12,2)     NOT NULL,
    PostedDate    DATE              NOT NULL CONSTRAINT DF_Project_Posted DEFAULT (GETDATE()),
    Deadline      DATE              NOT NULL,
    ProjectStatus NVARCHAR(15)      NOT NULL CONSTRAINT DF_Project_Status DEFAULT ('Open'),
    CONSTRAINT PK_Project          PRIMARY KEY (ProjectID),
    CONSTRAINT FK_Project_Client   FOREIGN KEY (ClientID) REFERENCES Client(ClientID),
    CONSTRAINT CK_Project_Budget   CHECK (Budget > 0),
    CONSTRAINT CK_Project_Deadline CHECK (Deadline >= PostedDate),
    CONSTRAINT CK_Project_Status   CHECK (ProjectStatus IN ('Open','Assigned','In Progress','Completed','Cancelled'))
);
GO

-- 4.2 ProjectRequirement (skills required by a project) -----------------
CREATE TABLE ProjectRequirement (
    RequirementID  INT IDENTITY(1,1) NOT NULL,
    ProjectID      INT               NOT NULL,
    SkillID        INT               NOT NULL,
    RequiredLevel  NVARCHAR(15)      NOT NULL,
    Notes          NVARCHAR(200)     NULL,
    CONSTRAINT PK_ProjectRequirement  PRIMARY KEY (RequirementID),
    CONSTRAINT FK_PReq_Project        FOREIGN KEY (ProjectID) REFERENCES Project(ProjectID),
    CONSTRAINT FK_PReq_Skill          FOREIGN KEY (SkillID)   REFERENCES AISkill(SkillID),
    CONSTRAINT UQ_PReq_Project_Skill  UNIQUE (ProjectID, SkillID),
    CONSTRAINT CK_PReq_Level          CHECK (RequiredLevel IN ('Beginner','Intermediate','Advanced','Expert'))
);
GO

-- 4.3 Proposal ---------------------------------------------------------
CREATE TABLE Proposal (
    ProposalID      INT IDENTITY(1,1) NOT NULL,
    ProjectID       INT               NOT NULL,
    FreelancerID    INT               NOT NULL,
    BidAmount       DECIMAL(12,2)     NOT NULL,
    EstimatedDays   INT               NOT NULL,
    CoverLetter     NVARCHAR(1000)    NULL,
    SubmittedDate   DATE              NOT NULL CONSTRAINT DF_Proposal_Submitted DEFAULT (GETDATE()),
    ProposalStatus  NVARCHAR(10)      NOT NULL CONSTRAINT DF_Proposal_Status    DEFAULT ('Pending'),
    CONSTRAINT PK_Proposal             PRIMARY KEY (ProposalID),
    CONSTRAINT FK_Proposal_Project     FOREIGN KEY (ProjectID)    REFERENCES Project(ProjectID),
    CONSTRAINT FK_Proposal_Freelancer  FOREIGN KEY (FreelancerID) REFERENCES Freelancer(FreelancerID),
    CONSTRAINT UQ_Proposal_Proj_Free   UNIQUE (ProjectID, FreelancerID),
    CONSTRAINT CK_Proposal_Bid         CHECK (BidAmount > 0),
    CONSTRAINT CK_Proposal_Days        CHECK (EstimatedDays > 0),
    CONSTRAINT CK_Proposal_Status      CHECK (ProposalStatus IN ('Pending','Accepted','Rejected','Withdrawn'))
);
GO

-- 4.4 Assignment -------------------------------------------------------
CREATE TABLE Assignment (
    AssignmentID      INT IDENTITY(1,1) NOT NULL,
    ProjectID         INT               NOT NULL,
    FreelancerID      INT               NOT NULL,
    ProposalID        INT               NOT NULL,
    StartDate         DATE              NOT NULL,
    EndDate           DATE              NULL,
    AgreedAmount      DECIMAL(12,2)     NOT NULL,
    AssignmentStatus  NVARCHAR(15)      NOT NULL CONSTRAINT DF_Assign_Status DEFAULT ('Active'),
    CONSTRAINT PK_Assignment            PRIMARY KEY (AssignmentID),
    CONSTRAINT FK_Assign_Project        FOREIGN KEY (ProjectID)    REFERENCES Project(ProjectID),
    CONSTRAINT FK_Assign_Freelancer     FOREIGN KEY (FreelancerID) REFERENCES Freelancer(FreelancerID),
    CONSTRAINT FK_Assign_Proposal       FOREIGN KEY (ProposalID)   REFERENCES Proposal(ProposalID),
    CONSTRAINT UQ_Assign_Project        UNIQUE (ProjectID),      -- one freelancer per project
    CONSTRAINT UQ_Assign_Proposal       UNIQUE (ProposalID),     -- a proposal is used once
    CONSTRAINT CK_Assign_Amount         CHECK (AgreedAmount > 0),
    CONSTRAINT CK_Assign_Dates          CHECK (EndDate IS NULL OR EndDate >= StartDate),
    CONSTRAINT CK_Assign_Status         CHECK (AssignmentStatus IN ('Active','Completed','Terminated'))
);
GO

/* =====================================================================
   5. PAYMENT / REVIEW / COMPLAINT TABLES
   ===================================================================== */

-- 5.1 Payment ----------------------------------------------------------
CREATE TABLE Payment (
    PaymentID          INT IDENTITY(1,1) NOT NULL,
    AssignmentID       INT               NOT NULL,
    Amount             DECIMAL(12,2)     NOT NULL,
    PlatformFee        DECIMAL(10,2)     NOT NULL CONSTRAINT DF_Payment_Fee    DEFAULT (0),
    PaymentDate        DATE              NOT NULL CONSTRAINT DF_Payment_Date   DEFAULT (GETDATE()),
    PaymentMethod      NVARCHAR(20)      NOT NULL,
    PaymentStatus      NVARCHAR(10)      NOT NULL CONSTRAINT DF_Payment_Status DEFAULT ('Pending'),
    VerifiedByAdminID  INT               NULL,
    CONSTRAINT PK_Payment             PRIMARY KEY (PaymentID),
    CONSTRAINT FK_Payment_Assignment  FOREIGN KEY (AssignmentID)      REFERENCES Assignment(AssignmentID),
    CONSTRAINT FK_Payment_Admin       FOREIGN KEY (VerifiedByAdminID) REFERENCES Admin(AdminID),
    CONSTRAINT CK_Payment_Amount      CHECK (Amount > 0),
    CONSTRAINT CK_Payment_Fee         CHECK (PlatformFee >= 0),
    CONSTRAINT CK_Payment_Method      CHECK (PaymentMethod IN ('Credit Card','Bank Transfer','PayPal')),
    CONSTRAINT CK_Payment_Status      CHECK (PaymentStatus IN ('Pending','Paid','Failed','Refunded'))
);
GO

-- 5.2 Review -----------------------------------------------------------
CREATE TABLE Review (
    ReviewID      INT IDENTITY(1,1) NOT NULL,
    AssignmentID  INT               NOT NULL,
    ReviewerType  NVARCHAR(10)      NOT NULL,
    Rating        TINYINT           NOT NULL,
    Comment       NVARCHAR(500)     NULL,
    ReviewDate    DATE              NOT NULL CONSTRAINT DF_Review_Date DEFAULT (GETDATE()),
    CONSTRAINT PK_Review              PRIMARY KEY (ReviewID),
    CONSTRAINT FK_Review_Assignment   FOREIGN KEY (AssignmentID) REFERENCES Assignment(AssignmentID),
    CONSTRAINT UQ_Review_Assign_Type  UNIQUE (AssignmentID, ReviewerType),
    CONSTRAINT CK_Review_Type         CHECK (ReviewerType IN ('Client','Freelancer')),
    CONSTRAINT CK_Review_Rating       CHECK (Rating BETWEEN 1 AND 5)
);
GO

-- 5.3 Complaint --------------------------------------------------------
CREATE TABLE Complaint (
    ComplaintID         INT IDENTITY(1,1) NOT NULL,
    AssignmentID        INT               NOT NULL,
    RaisedByType        NVARCHAR(10)      NOT NULL,
    RaisedByClientID    INT               NULL,
    RaisedByFreelancerID INT              NULL,
    Description         NVARCHAR(500)     NOT NULL,
    ComplaintStatus     NVARCHAR(15)      NOT NULL CONSTRAINT DF_Complaint_Status DEFAULT ('Open'),
    DateRaised          DATE              NOT NULL CONSTRAINT DF_Complaint_Date   DEFAULT (GETDATE()),
    ResolvedDate        DATE              NULL,
    ResolutionNotes     NVARCHAR(500)     NULL,
    HandledByAdminID    INT               NULL,
    CONSTRAINT PK_Complaint             PRIMARY KEY (ComplaintID),
    CONSTRAINT FK_Complaint_Assignment  FOREIGN KEY (AssignmentID)         REFERENCES Assignment(AssignmentID),
    CONSTRAINT FK_Complaint_Client      FOREIGN KEY (RaisedByClientID)     REFERENCES Client(ClientID),
    CONSTRAINT FK_Complaint_Freelancer  FOREIGN KEY (RaisedByFreelancerID) REFERENCES Freelancer(FreelancerID),
    CONSTRAINT FK_Complaint_Admin       FOREIGN KEY (HandledByAdminID)     REFERENCES Admin(AdminID),
    CONSTRAINT CK_Complaint_Type        CHECK (RaisedByType IN ('Client','Freelancer')),
    CONSTRAINT CK_Complaint_Status      CHECK (ComplaintStatus IN ('Open','Under Review','Resolved','Dismissed')),
    CONSTRAINT CK_Complaint_Dates       CHECK (ResolvedDate IS NULL OR ResolvedDate >= DateRaised),
    -- exactly one complainant must be filled, matching RaisedByType
    CONSTRAINT CK_Complaint_Raiser      CHECK (
        (RaisedByType = 'Client'     AND RaisedByClientID IS NOT NULL AND RaisedByFreelancerID IS NULL) OR
        (RaisedByType = 'Freelancer' AND RaisedByFreelancerID IS NOT NULL AND RaisedByClientID IS NULL)
    )
);
GO

/* =====================================================================
   6. QUICK CHECK - list all tables created
   ===================================================================== */
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_NAME;
GO
