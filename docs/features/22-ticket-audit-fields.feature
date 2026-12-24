Feature: Tickets record who resolved, closed and last changed them
  Support staff change a ticket's status. The ticket records the staff member's sub claim
  as the resolver, the closer and the last modifier, and the time of the last change.
  The fields are not shown in API responses; the @api scenarios are proven by the
  integration tests, which call the API and read the stored ticket row.

  @unit @REQ-1 @REQ-3
  Scenario: Resolving a ticket records the resolver
    Given an in-progress ticket
    When staff member "staff-a" resolves the ticket
    Then the ticket is resolved by "staff-a"
    And the ticket was last modified by "staff-a" at the resolution time

  @unit @REQ-2 @REQ-3
  Scenario: Closing a ticket records the closer
    Given a ticket resolved by "staff-a"
    When staff member "staff-b" closes the ticket
    Then the ticket is closed by "staff-b"
    And the ticket is still resolved by "staff-a"
    And the ticket was last modified by "staff-b"

  @unit @REQ-3
  Scenario: Starting work on a ticket records the last modifier
    Given an open ticket
    When staff member "staff-a" starts work on the ticket
    Then the ticket was last modified by "staff-a"
    And the ticket has a last-modified time

  @unit @REQ-4 @REQ-3
  Scenario: Reopening a ticket clears the resolver
    Given a ticket resolved by "staff-a"
    When staff member "staff-b" reopens the ticket
    Then the ticket has no resolver and no resolution time
    And the ticket was last modified by "staff-b"

  @unit @REQ-5
  Scenario Outline: A status change without a valid actor is rejected
    Given an in-progress ticket
    When the ticket is resolved by the actor <actor>
    Then the change is rejected with the code "Actor"
    And the ticket is still in progress with no resolver and no last modifier

    Examples:
      | actor                    |
      | none                     |
      | blank                    |
      | of 201 characters        |

  @unit @REQ-5
  Scenario: Closing without an actor is rejected
    Given a ticket resolved by "staff-a"
    When the ticket is closed without an actor
    Then the change is rejected with the code "Actor"
    And the ticket is still resolved with no closer

  @unit @REQ-6
  Scenario: A new ticket has no audit values
    When a member submits a ticket
    Then the ticket has no resolver, no closer and no last modifier

  @unit @REQ-7
  Scenario: Resolving an already resolved ticket keeps the first resolver
    Given a ticket resolved by "staff-a"
    When staff member "staff-b" asks to set the ticket to resolved
    Then the request succeeds
    And the ticket is still resolved by "staff-a"
    And the ticket was last modified by "staff-a"

  @unit @REQ-8
  Scenario: Audit values survive a reload
    Given a stored ticket resolved by "staff-a" and closed by "staff-b"
    When the ticket is loaded again
    Then the ticket is resolved by "staff-a" and closed by "staff-b"
    And the ticket keeps its last modifier and last-modified time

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
