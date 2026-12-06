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