# Requirements

- REQ-1 (event): When the submitter of a ticket, or a caller with the support.manage permission in the ticket's community, posts a comment with a valid body to that ticket, the Support service shall store the comment with the author's member id, the trimmed body and the creation time and return HTTP 200 with the id of the new comment.
- REQ-2 (unwanted): If a signed-in caller without the support.manage permission who did not submit the ticket posts a comment to it, then the Support service shall return HTTP 404 with the code TicketNotFound and store no comment.
- REQ-3 (unwanted): If the comment body is empty or only white space, then the Support service shall return HTTP 400 and store no comment.
- REQ-4 (unwanted): If the trimmed comment body is longer than 2000 characters, then the Support service shall return HTTP 400 and store no comment.
- REQ-5 (unwanted): If a comment is posted to a closed ticket, then the Support service shall return HTTP 400 and store no comment.
- REQ-6 (event): When the submitter of a ticket, or a caller with the support.manage permission, lists the comments of a ticket, the Support service shall return the comments oldest first, limited to the requested page and page size.
- REQ-7 (unwanted): If a signed-in caller without the support.manage permission who did not submit the ticket lists its comments, then the Support service shall return HTTP 404 with the code TicketNotFound.
- REQ-8 (unwanted): If a caller without a valid token posts or lists ticket comments, then the Support service shall return HTTP 401.
- REQ-9 (unwanted): If the ticket does not exist or belongs to another community, then the Support service shall return HTTP 404 with the code TicketNotFound when a comment is posted or listed.
- REQ-10 (unwanted): If a signed-in caller's token has no valid community_id claim, then the Support service shall return HTTP 403 when the caller posts or lists ticket comments.
- REQ-11 (event): When a comment is added to a ticket, the Support service shall leave the ticket's status, assignee and resolution time unchanged.
- REQ-12 (ubiquitous): The Support service shall store ticket comments in a TicketComments table that the tsqr-deploy support init script 42-support-ticket-comments.sql creates and that the init scripts can create again without error.
