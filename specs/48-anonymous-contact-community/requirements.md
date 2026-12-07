# Requirements
- REQ-1 (event): When a caller without a valid `community_id` claim submits a contact message with a positive `communityId` in the body, the Support service shall store the message and its ticket in that community and return HTTP 200.
- REQ-2 (unwanted): If a caller without a valid `community_id` claim submits a contact message without a positive `communityId` in the body, then the Support service shall return HTTP 403 and store nothing.
- REQ-3 (event): When a caller with a valid `community_id` claim submits a contact message, the Support service shall store the message in the community of the claim and ignore the `communityId` of the body.

The ticket list, ticket detail and incident rules of #19 do not change.
