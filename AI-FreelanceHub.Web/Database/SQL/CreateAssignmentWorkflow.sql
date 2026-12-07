-- Completion requests are separate from the existing assignment status constraint.
CREATE TABLE IF NOT EXISTS AssignmentCompletionRequest (
    AssignmentID INTEGER PRIMARY KEY REFERENCES Assignment(AssignmentID),
    RequestedDate TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    DeliveryNotes TEXT NOT NULL CHECK (length(trim(DeliveryNotes)) BETWEEN 1 AND 5000),
    ConfirmedDate TEXT NULL
);
