# Requirements

- REQ-1 (event): When a caller with the support.manage permission resolves an in-progress ticket, the Support service shall store the caller's sub claim as the ticket's ResolvedBy.
- REQ-2 (event): When a caller with the support.manage permission closes a resolved ticket, the Support service shall store the caller's sub claim as the ticket's ClosedBy.
- REQ-3 (event): When a ticket's status successfully changes (moved to in progress or assigned, resolved, reopened or closed), the Support service shall store the acting caller's sub claim as LastModifiedBy and the time of the change as LastModifiedAt.
- REQ-4 (event): When a resolved ticket is reopened, the Support service shall clear the ticket's ResolvedBy together with its ResolvedAt.
- REQ-5 (unwanted): If the actor of a ticket status change is missing, blank or longer than 200 characters, then the Support service shall reject the change with a validation error with the code Actor and leave the ticket unchanged.
- REQ-6 (event): When a ticket is submitted, the Support service shall leave its ResolvedBy, ClosedBy, LastModifiedAt and LastModifiedBy empty.
- REQ-7 (event): When a status change asks for the status the ticket already has (Open, Resolved or Closed), the Support service shall keep the stored ResolvedBy, ClosedBy, LastModifiedAt and LastModifiedBy unchanged.
- REQ-8 (ubiquitous): The Support service shall persist ResolvedBy, ClosedBy, LastModifiedAt and LastModifiedBy in the Tickets columns added by the tsqr-deploy migration 0003_ticket_audit_fields.sql and restore them when the ticket is loaded.
