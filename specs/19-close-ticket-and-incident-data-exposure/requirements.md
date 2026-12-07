# Requirements

- REQ-1 (unwanted): If a caller without a valid token requests the ticket list or a ticket by id, then the Support service shall return HTTP 401.
- REQ-2 (event): When a signed-in caller without the support.manage permission lists tickets, the Support service shall return only the tickets of the caller's community whose submitter member id equals the caller's sub claim.
- REQ-3 (event): When a signed-in caller without the support.manage permission requests a ticket that another member submitted, the Support service shall return HTTP 404 with the code TicketNotFound.
- REQ-4 (event): When a caller with the support.manage permission lists tickets, the Support service shall return every ticket of the caller's community.
- REQ-5 (unwanted): If a signed-in caller's token has no valid community_id claim, then the Support service shall return HTTP 403 on the ticket list and ticket detail endpoints.
- REQ-6 (unwanted): If the caller has no valid community_id claim, then the Support service shall report no community for the caller instead of community 1.
- REQ-7 (event): When a caller without the support.manage permission lists incidents, the Support service shall return incidents without the findings and assignedTeam fields.
- REQ-8 (event): When a caller with the support.manage permission lists incidents, the Support service shall return incidents with the findings and assignedTeam fields.
- REQ-9 (unwanted): If a caller without a valid community_id claim lists incidents, then the Support service shall return HTTP 200 with an empty list.
- REQ-10 (unwanted): If a caller without a valid community_id claim submits a contact message without a positive communityId in the body, then the Support service shall return HTTP 403 and store nothing. (Changed by #48.)
