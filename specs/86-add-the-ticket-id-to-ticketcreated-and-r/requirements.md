# Requirements

- REQ-1 (ubiquitous): The Ticket aggregate shall raise no domain event when a ticket is created by the validating factory.
- REQ-2 (event): When a ticket that has a persisted id is submitted, the Ticket aggregate shall raise a TicketCreatedDomainEvent that carries that ticket id.
- REQ-3 (unwanted): If a ticket without a persisted id is submitted, then the Ticket aggregate shall return a validation error and raise no event.
- REQ-4 (unwanted): If a ticket that was already submitted is submitted again, then the Ticket aggregate shall return a validation error and raise no event.
- REQ-5 (event): When a ticket is submitted through the support service, the submit-ticket handler shall dispatch a TicketCreatedDomainEvent after the save that carries the id of the saved ticket row.
- REQ-6 (event): When a contact message creates a ticket, the submit-contact handler shall dispatch a TicketCreatedDomainEvent after the save that carries the id of the saved ticket row.
- REQ-7 (unwanted): If saving the new ticket fails, then the submit-ticket handler shall dispatch no TicketCreatedDomainEvent.
