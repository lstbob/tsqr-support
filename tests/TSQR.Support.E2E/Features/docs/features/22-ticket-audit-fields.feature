@e2e
Feature: Tickets record who resolved, closed and last changed them
  Support staff change a ticket's status. The ticket records the staff member's sub claim
  as the resolver, the closer and the last modifier, and the time of the last change.
  The fields are not shown in API responses; the @api scenarios are proven by the
  integration tests, which call the API and read the stored ticket row.

  @api @REQ-1 @REQ-3 @REQ-8
  Scenario: A staff member resolves a ticket over the API
    Given a member has submitted a ticket
    And staff member S1 has started work on the ticket
    When staff member S1 sets the ticket to resolved
    Then the response status is 200
    And the stored ticket is resolved by the sub of S1
    And the stored ticket was last modified by the sub of S1

  @api @REQ-2 @REQ-3 @REQ-8
  Scenario: A different staff member closes the ticket over the API
    Given a member has submitted a ticket
    And staff member S1 has resolved the ticket
    When staff member S2 sets the ticket to closed
    Then the response status is 200
    And the stored ticket is closed by the sub of S2
    And the stored ticket is still resolved by the sub of S1
    And the stored ticket was last modified by the sub of S2

  @api @REQ-4 @REQ-8
  Scenario: Reopening over the API clears the stored resolver
    Given a member has submitted a ticket
    And staff member S1 has resolved the ticket
    When staff member S2 sets the ticket to in progress
    Then the response status is 200
    And the stored ticket has no resolver and no resolution time
    And the stored ticket was last modified by the sub of S2
