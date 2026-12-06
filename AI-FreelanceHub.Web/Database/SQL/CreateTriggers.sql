-- Trigger 01: Reject competing pending proposals when one is accepted.
CREATE TRIGGER IF NOT EXISTS trg_Proposal_AfterAccept
AFTER UPDATE OF ProposalStatus ON Proposal
WHEN NEW.ProposalStatus = 'Accepted' AND OLD.ProposalStatus = 'Pending'
BEGIN
    UPDATE Proposal SET ProposalStatus = 'Rejected'
    WHERE ProjectID = NEW.ProjectID AND ProposalID <> NEW.ProposalID
      AND ProposalStatus = 'Pending';
END;

-- Trigger 02: Synchronize the project status with a new assignment.
CREATE TRIGGER IF NOT EXISTS trg_Assignment_AfterInsert
AFTER INSERT ON Assignment
WHEN NEW.AssignmentStatus = 'Active'
BEGIN
    UPDATE Project SET ProjectStatus = 'Assigned'
    WHERE ProjectID = NEW.ProjectID AND ProjectStatus = 'Open';
END;
