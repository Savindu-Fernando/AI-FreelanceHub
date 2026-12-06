/* =========================================
   VIEW 01: CLIENT PROJECT SUMMARY
========================================= */

CREATE VIEW IF NOT EXISTS vw_ClientProjectSummary AS

SELECT
    c.ClientID,
    c.UserID,
    c.OrganizationName,
    c.ContactPerson,
    c.AccountStatus,

    COUNT(p.ProjectID) AS TotalProjects,

    SUM(CASE
        WHEN p.ProjectStatus = 'Open'
        THEN 1 ELSE 0
    END) AS OpenProjects,

    SUM(CASE
        WHEN p.ProjectStatus = 'Assigned'
        THEN 1 ELSE 0
    END) AS AssignedProjects,

    SUM(CASE
        WHEN p.ProjectStatus = 'In Progress'
        THEN 1 ELSE 0
    END) AS InProgressProjects,

    SUM(CASE
        WHEN p.ProjectStatus = 'Completed'
        THEN 1 ELSE 0
    END) AS CompletedProjects,

    SUM(CASE
        WHEN p.ProjectStatus = 'Cancelled'
        THEN 1 ELSE 0
    END) AS CancelledProjects,

    COALESCE(SUM(p.Budget), 0) AS TotalBudget

FROM Client c

LEFT JOIN Project p
    ON c.ClientID = p.ClientID

GROUP BY
    c.ClientID,
    c.UserID,
    c.OrganizationName,
    c.ContactPerson,
    c.AccountStatus;


-- =========================================
-- VIEW 02: FREELANCER DASHBOARD SUMMARY
-- =========================================

CREATE VIEW IF NOT EXISTS vw_FreelancerDashboardSummary AS

SELECT
    f.FreelancerID,
    f.UserID,
    f.FirstName,
    f.LastName,
    f.AccountStatus,
    f.HourlyRate,

    -- Total submitted proposals
    (
        SELECT COUNT(*)
        FROM Proposal p
        WHERE p.FreelancerID = f.FreelancerID
    ) AS TotalProposals,

    -- Pending proposals
    (
        SELECT COUNT(*)
        FROM Proposal p
        WHERE p.FreelancerID = f.FreelancerID
          AND p.ProposalStatus = 'Pending'
    ) AS PendingProposals,

    -- Accepted proposals
    (
        SELECT COUNT(*)
        FROM Proposal p
        WHERE p.FreelancerID = f.FreelancerID
          AND p.ProposalStatus = 'Accepted'
    ) AS AcceptedProposals,

    -- Active assignments
    (
        SELECT COUNT(*)
        FROM Assignment a
        WHERE a.FreelancerID = f.FreelancerID
          AND a.AssignmentStatus = 'Active'
    ) AS ActiveAssignments,

    -- Completed assignments
    (
        SELECT COUNT(*)
        FROM Assignment a
        WHERE a.FreelancerID = f.FreelancerID
          AND a.AssignmentStatus = 'Completed'
    ) AS CompletedProjects,

    -- Registered AI skills
    (
        SELECT COUNT(*)
        FROM FreelancerSkill fs
        WHERE fs.FreelancerID = f.FreelancerID
    ) AS TotalSkills,

    -- Profile completion check
    CASE
        WHEN f.HourlyRate > 0
         AND TRIM(COALESCE(f.Bio, '')) <> ''
         AND EXISTS (
             SELECT 1
             FROM FreelancerSkill fs
             WHERE fs.FreelancerID = f.FreelancerID
         )
        THEN 1
        ELSE 0
    END AS IsProfileComplete

FROM Freelancer f;
