/*
    AI-FreelanceHub SQLite schema
    Converted from the supplied SQL Server Create Tables script.
    Foreign-key enforcement must also be enabled on every application connection.
*/
PRAGMA foreign_keys = ON;

/* =====================================================================
   AI Projects and Services Freelancing Platform
   Database : AIFreelanceDB      (SQLite)
   Script   : Create all 17 tables with constraints
   Run this script to create all tables.
   ===================================================================== */

/* =====================================================================
   1. LOGIN + STAFF TABLES (created first because other tables reference them)
   ===================================================================== */

-- 1.1 UserAccount (login credentials + role) ---------------------------
CREATE TABLE UserAccount (
    UserID        INTEGER NOT NULL,
    Email         TEXT     NOT NULL,
    PasswordHash  TEXT     NOT NULL,
    UserRole      TEXT      NOT NULL,
    IsActive      INTEGER               NOT NULL DEFAULT (1),
    CreatedDate   TEXT              NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    LastLogin     TEXT          NULL,
    CONSTRAINT PK_UserAccount       PRIMARY KEY (UserID),
    CONSTRAINT UQ_UserAccount_Email UNIQUE (Email),
    CONSTRAINT CK_UserAccount_Role  CHECK (UserRole IN ('Admin','Manager','Client','Freelancer'))
);

-- 1.2 Admin (manages users, payments, disputes, categories) ------------
CREATE TABLE Admin (
    AdminID     INTEGER  NOT NULL,
    UserID      INT                NOT NULL,
    FirstName   TEXT       NOT NULL,
    LastName    TEXT       NOT NULL,
    Phone       TEXT       NULL,
    HireDate    TEXT               NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    Status      TEXT       NOT NULL DEFAULT ('Active'),
    CONSTRAINT PK_Admin        PRIMARY KEY (AdminID),
    CONSTRAINT UQ_Admin_User   UNIQUE (UserID),
    CONSTRAINT FK_Admin_User   FOREIGN KEY (UserID) REFERENCES UserAccount(UserID),
    CONSTRAINT CK_Admin_Status CHECK (Status IN ('Active','Inactive'))
);

-- 1.3 Manager (views analytics, creates reports) -----------------------
CREATE TABLE Manager (
    ManagerID   INTEGER  NOT NULL,
    UserID      INT                NOT NULL,
    FirstName   TEXT       NOT NULL,
    LastName    TEXT       NOT NULL,
    Phone       TEXT       NULL,
    Department  TEXT       NOT NULL,
    HireDate    TEXT               NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    Status      TEXT       NOT NULL DEFAULT ('Active'),
    CONSTRAINT PK_Manager        PRIMARY KEY (ManagerID),
    CONSTRAINT UQ_Manager_User   UNIQUE (UserID),
    CONSTRAINT FK_Manager_User   FOREIGN KEY (UserID) REFERENCES UserAccount(UserID),
    CONSTRAINT CK_Manager_Status CHECK (Status IN ('Active','Inactive'))
);

/* =====================================================================
   2. USER TABLES
   ===================================================================== */

-- 2.1 Freelancer -------------------------------------------------------
CREATE TABLE Freelancer (
    FreelancerID      INTEGER NOT NULL,
    FirstName         TEXT      NOT NULL,
    LastName          TEXT      NOT NULL,
    UserID            INT               NOT NULL,
    Phone             TEXT      NULL,
    Country           TEXT      NOT NULL,
    HourlyRate        NUMERIC     NOT NULL,
    Bio               TEXT     NULL,
    JoinDate          TEXT              NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    AccountStatus     TEXT      NOT NULL DEFAULT ('Pending'),
    ApprovedByAdminID INT               NULL,
    CONSTRAINT PK_Freelancer         PRIMARY KEY (FreelancerID),
    CONSTRAINT UQ_Freelancer_User    UNIQUE (UserID),
    CONSTRAINT FK_Freelancer_User    FOREIGN KEY (UserID) REFERENCES UserAccount(UserID),
    CONSTRAINT CK_Freelancer_Rate    CHECK (HourlyRate >= 0),
    CONSTRAINT CK_Freelancer_Status  CHECK (AccountStatus IN ('Pending','Active','Suspended','Closed')),
    CONSTRAINT FK_Freelancer_Admin   FOREIGN KEY (ApprovedByAdminID) REFERENCES Admin(AdminID)
);

-- 2.2 Client -----------------------------------------------------------
CREATE TABLE Client (
    ClientID          INTEGER NOT NULL,
    OrganizationName  TEXT     NOT NULL,
    ContactPerson     TEXT     NOT NULL,
    UserID            INT               NOT NULL,
    Phone             TEXT      NULL,
    Country           TEXT      NOT NULL,
    Industry          TEXT      NULL,
    JoinDate          TEXT              NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    AccountStatus     TEXT      NOT NULL DEFAULT ('Pending'),
    ApprovedByAdminID INT               NULL,
    CONSTRAINT PK_Client          PRIMARY KEY (ClientID),
    CONSTRAINT UQ_Client_User     UNIQUE (UserID),
    CONSTRAINT FK_Client_User     FOREIGN KEY (UserID) REFERENCES UserAccount(UserID),
    CONSTRAINT CK_Client_Status   CHECK (AccountStatus IN ('Pending','Active','Suspended','Closed')),
    CONSTRAINT FK_Client_Admin    FOREIGN KEY (ApprovedByAdminID) REFERENCES Admin(AdminID)
);

/* =====================================================================
   3. AI SKILL / SERVICE TABLES
   ===================================================================== */

-- 3.1 AISkillCategory --------------------------------------------------
CREATE TABLE AISkillCategory (
    CategoryID    INTEGER NOT NULL,
    CategoryName  TEXT      NOT NULL,
    Description   TEXT     NULL,
    CONSTRAINT PK_AISkillCategory      PRIMARY KEY (CategoryID),
    CONSTRAINT UQ_AISkillCategory_Name UNIQUE (CategoryName)
);

-- 3.2 AISkill ----------------------------------------------------------
CREATE TABLE AISkill (
    SkillID     INTEGER NOT NULL,
    CategoryID  INT               NOT NULL,
    SkillName   TEXT      NOT NULL,
    CONSTRAINT PK_AISkill          PRIMARY KEY (SkillID),
    CONSTRAINT UQ_AISkill_Name     UNIQUE (SkillName),
    CONSTRAINT FK_AISkill_Category FOREIGN KEY (CategoryID) REFERENCES AISkillCategory(CategoryID)
);

-- 3.3 AIService --------------------------------------------------------
CREATE TABLE AIService (
    ServiceID    INTEGER NOT NULL,
    CategoryID   INT               NOT NULL,
    ServiceName  TEXT     NOT NULL,
    Description  TEXT     NULL,
    BasePrice    NUMERIC     NOT NULL,
    CONSTRAINT PK_AIService          PRIMARY KEY (ServiceID),
    CONSTRAINT UQ_AIService_Name     UNIQUE (ServiceName),
    CONSTRAINT CK_AIService_Price    CHECK (BasePrice > 0),
    CONSTRAINT FK_AIService_Category FOREIGN KEY (CategoryID) REFERENCES AISkillCategory(CategoryID)
);

-- 3.4 FreelancerSkill (junction: Freelancer M:N AISkill) ----------------
CREATE TABLE FreelancerSkill (
    FreelancerID     INT          NOT NULL,
    SkillID          INT          NOT NULL,
    ProficiencyLevel TEXT NOT NULL,
    YearsExperience  INT          NOT NULL DEFAULT (0),
    CONSTRAINT PK_FreelancerSkill       PRIMARY KEY (FreelancerID, SkillID),
    CONSTRAINT FK_FSkill_Freelancer     FOREIGN KEY (FreelancerID) REFERENCES Freelancer(FreelancerID),
    CONSTRAINT FK_FSkill_Skill          FOREIGN KEY (SkillID)      REFERENCES AISkill(SkillID),
    CONSTRAINT CK_FSkill_Level          CHECK (ProficiencyLevel IN ('Beginner','Intermediate','Advanced','Expert')),
    CONSTRAINT CK_FSkill_Years          CHECK (YearsExperience >= 0)
);

-- 3.5 FreelancerService (junction: Freelancer M:N AIService) -------------
CREATE TABLE FreelancerService (
    FreelancerID INT           NOT NULL,
    ServiceID    INT           NOT NULL,
    CustomRate   NUMERIC NOT NULL,
    CONSTRAINT PK_FreelancerService    PRIMARY KEY (FreelancerID, ServiceID),
    CONSTRAINT FK_FService_Freelancer  FOREIGN KEY (FreelancerID) REFERENCES Freelancer(FreelancerID),
    CONSTRAINT FK_FService_Service     FOREIGN KEY (ServiceID)    REFERENCES AIService(ServiceID),
    CONSTRAINT CK_FService_Rate        CHECK (CustomRate > 0)
);

/* =====================================================================
   4. PROJECT TABLES
   ===================================================================== */

-- 4.1 Project ----------------------------------------------------------
CREATE TABLE Project (
    ProjectID     INTEGER NOT NULL,
    ClientID      INT               NOT NULL,
    Title         TEXT     NOT NULL,
    Description   TEXT    NULL,
    Budget        NUMERIC     NOT NULL,
    PostedDate    TEXT              NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    Deadline      TEXT              NOT NULL,
    ProjectStatus TEXT      NOT NULL DEFAULT ('Open'),
    CONSTRAINT PK_Project          PRIMARY KEY (ProjectID),
    CONSTRAINT FK_Project_Client   FOREIGN KEY (ClientID) REFERENCES Client(ClientID),
    CONSTRAINT CK_Project_Budget   CHECK (Budget > 0),
    CONSTRAINT CK_Project_Deadline CHECK (Deadline >= PostedDate),
    CONSTRAINT CK_Project_Status   CHECK (ProjectStatus IN ('Open','Assigned','In Progress','Completed','Cancelled'))
);

-- 4.2 ProjectRequirement (skills required by a project) -----------------
CREATE TABLE ProjectRequirement (
    RequirementID  INTEGER NOT NULL,
    ProjectID      INT               NOT NULL,
    SkillID        INT               NOT NULL,
    RequiredLevel  TEXT      NOT NULL,
    Notes          TEXT     NULL,
    CONSTRAINT PK_ProjectRequirement  PRIMARY KEY (RequirementID),
    CONSTRAINT FK_PReq_Project        FOREIGN KEY (ProjectID) REFERENCES Project(ProjectID),
    CONSTRAINT FK_PReq_Skill          FOREIGN KEY (SkillID)   REFERENCES AISkill(SkillID),
    CONSTRAINT UQ_PReq_Project_Skill  UNIQUE (ProjectID, SkillID),
    CONSTRAINT CK_PReq_Level          CHECK (RequiredLevel IN ('Beginner','Intermediate','Advanced','Expert'))
);

-- 4.3 Proposal ---------------------------------------------------------
CREATE TABLE Proposal (
    ProposalID      INTEGER NOT NULL,
    ProjectID       INT               NOT NULL,
    FreelancerID    INT               NOT NULL,
    BidAmount       NUMERIC     NOT NULL,
    EstimatedDays   INT               NOT NULL,
    CoverLetter     TEXT    NULL,
    SubmittedDate   TEXT              NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    ProposalStatus  TEXT      NOT NULL DEFAULT ('Pending'),
    CONSTRAINT PK_Proposal             PRIMARY KEY (ProposalID),
    CONSTRAINT FK_Proposal_Project     FOREIGN KEY (ProjectID)    REFERENCES Project(ProjectID),
    CONSTRAINT FK_Proposal_Freelancer  FOREIGN KEY (FreelancerID) REFERENCES Freelancer(FreelancerID),
    CONSTRAINT UQ_Proposal_Proj_Free   UNIQUE (ProjectID, FreelancerID),
    CONSTRAINT CK_Proposal_Bid         CHECK (BidAmount > 0),
    CONSTRAINT CK_Proposal_Days        CHECK (EstimatedDays > 0),
    CONSTRAINT CK_Proposal_Status      CHECK (ProposalStatus IN ('Pending','Accepted','Rejected','Withdrawn'))
);

-- 4.4 Assignment -------------------------------------------------------
CREATE TABLE Assignment (
    AssignmentID      INTEGER NOT NULL,
    ProjectID         INT               NOT NULL,
    FreelancerID      INT               NOT NULL,
    ProposalID        INT               NOT NULL,
    StartDate         TEXT              NOT NULL,
    EndDate           TEXT              NULL,
    AgreedAmount      NUMERIC     NOT NULL,
    AssignmentStatus  TEXT      NOT NULL DEFAULT ('Active'),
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

/* =====================================================================
   5. PAYMENT / REVIEW / COMPLAINT TABLES
   ===================================================================== */

-- 5.1 Payment ----------------------------------------------------------
CREATE TABLE Payment (
    PaymentID          INTEGER NOT NULL,
    AssignmentID       INT               NOT NULL,
    Amount             NUMERIC     NOT NULL,
    PlatformFee        NUMERIC     NOT NULL DEFAULT (0),
    PaymentDate        TEXT              NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    PaymentMethod      TEXT      NOT NULL,
    PaymentStatus      TEXT      NOT NULL DEFAULT ('Pending'),
    VerifiedByAdminID  INT               NULL,
    CONSTRAINT PK_Payment             PRIMARY KEY (PaymentID),
    CONSTRAINT FK_Payment_Assignment  FOREIGN KEY (AssignmentID)      REFERENCES Assignment(AssignmentID),
    CONSTRAINT FK_Payment_Admin       FOREIGN KEY (VerifiedByAdminID) REFERENCES Admin(AdminID),
    CONSTRAINT CK_Payment_Amount      CHECK (Amount > 0),
    CONSTRAINT CK_Payment_Fee         CHECK (PlatformFee >= 0),
    CONSTRAINT CK_Payment_Method      CHECK (PaymentMethod IN ('Credit Card','Bank Transfer','PayPal')),
    CONSTRAINT CK_Payment_Status      CHECK (PaymentStatus IN ('Pending','Paid','Failed','Refunded'))
);

-- 5.2 Review -----------------------------------------------------------
CREATE TABLE Review (
    ReviewID      INTEGER NOT NULL,
    AssignmentID  INT               NOT NULL,
    ReviewerType  TEXT      NOT NULL,
    Rating        INTEGER           NOT NULL,
    Comment       TEXT     NULL,
    ReviewDate    TEXT              NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT PK_Review              PRIMARY KEY (ReviewID),
    CONSTRAINT FK_Review_Assignment   FOREIGN KEY (AssignmentID) REFERENCES Assignment(AssignmentID),
    CONSTRAINT UQ_Review_Assign_Type  UNIQUE (AssignmentID, ReviewerType),
    CONSTRAINT CK_Review_Type         CHECK (ReviewerType IN ('Client','Freelancer')),
    CONSTRAINT CK_Review_Rating       CHECK (Rating BETWEEN 1 AND 5)
);

-- 5.3 Complaint --------------------------------------------------------
CREATE TABLE Complaint (
    ComplaintID         INTEGER NOT NULL,
    AssignmentID        INT               NOT NULL,
    RaisedByType        TEXT      NOT NULL,
    RaisedByClientID    INT               NULL,
    RaisedByFreelancerID INT              NULL,
    Description         TEXT     NOT NULL,
    ComplaintStatus     TEXT      NOT NULL DEFAULT ('Open'),
    DateRaised          TEXT              NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    ResolvedDate        TEXT              NULL,
    ResolutionNotes     TEXT     NULL,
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

