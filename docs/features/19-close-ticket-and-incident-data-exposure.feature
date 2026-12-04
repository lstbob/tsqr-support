Feature: Ticket and incident data is visible only to the right callers
  Ticket reads require sign-in. A member sees only the tickets they submitted.
  Support staff with support.manage see every ticket of their community.
  A caller without a community claim never falls back to community 1.
  Incidents shown to non-staff callers leave out the internal findings and assigned team.

  @api @REQ-1
  Scenario: A caller who is not signed in cannot list tickets
    Given I am not signed in
    When I request the ticket list
    Then the response status is 401

  @api @REQ-1
  Scenario: A caller who is not signed in cannot read a ticket
    Given a member has submitted a ticket
    And I am not signed in
    When I request that ticket by its id
    Then the response status is 401

  @api @REQ-2
  Scenario: A member sees only their own tickets
    Given member Alice and member Bob belong to the same community
    And Alice has submitted the ticket "Alice's printer"
    And Bob has submitted the ticket "Bob's login"
    When Alice requests the ticket list
    Then the list contains "Alice's printer"
    And the list does not contain "Bob's login"

  @api @REQ-3
  Scenario: A member cannot read another member's ticket
    Given member Alice and member Bob belong to the same community
    And Bob has submitted the ticket "Bob's login"
    When Alice requests Bob's ticket by its id
    Then the response status is 404
    And the error code is "TicketNotFound"

  @api @REQ-4
  Scenario: Support staff see every ticket of their community
    Given member Alice and member Bob belong to the same community
    And Alice has submitted the ticket "Alice's printer"
    And Bob has submitted the ticket "Bob's login"
    When a support manager of that community requests the ticket list
    Then the list contains "Alice's printer"
    And the list contains "Bob's login"

  @api @REQ-5
  Scenario: A token without a community claim cannot list tickets
    Given I am signed in with a token that has no community claim
    When I request the ticket list
    Then the response status is 403

  @api @REQ-5
  Scenario: A token without a community claim cannot read a ticket of community 1
    Given a member of community 1 has submitted a ticket
    And I am signed in with a token that has no community claim
    When I request that ticket by its id
    Then the response status is 403

  @unit @REQ-6
  Scenario: A caller without a community claim has no community
    Given a caller whose token has no community claim
    When the service reads the caller's community
    Then the caller has no community
    And the caller is not placed in community 1

  @api @REQ-7
  Scenario: A member sees incidents without internal details
    Given support staff have reported an incident with findings in my community
    And I am signed in as a member of that community without support.manage
    When I request the incident list
    Then the response status is 200
    And the listed incident has no findings field
    And the listed incident has no assigned team field

  @unit @REQ-7
  Scenario: The public incident view has no internal fields
    Given an incident with findings and an assigned team
    When the incident is converted to its public view
    Then the public view keeps the service, status, description and dates
    And the public view has no findings and no assigned team

  @api @REQ-8
  Scenario: Support staff see incidents with internal details
    Given support staff have reported an incident with findings in my community
    And I am signed in as support staff of that community
    When I request the incident list
    Then the listed incident shows its findings and assigned team

  @api @REQ-9
  Scenario: A caller without a community claim sees no incidents
    Given support staff have reported an incident in community 1
    And I am not signed in
    When I request the incident list
    Then the response status is 200
    And the incident list is empty

  @api @REQ-10
  Scenario: A contact message without a community claim is refused
    Given I am not signed in
    When I send a contact message
    Then the response status is 403
    And no contact ticket is stored in community 1
