Feature: Ticket retrieval and paging
  A caller reads one ticket or a page of tickets.

  @e2e @api @REQ-4
  Scenario: A caller reads a ticket by its id
    Given I have submitted a ticket with subject "E2E: read a ticket"
    When I send a GET request to the submitted ticket
    Then the response status is 200
    And the response JSON "id" is the id of the submitted ticket
    And the response JSON "subject" is "E2E: read a ticket"
    And the response JSON "status" is "Open"
    And the response JSON "priority" is "2"
    And the response JSON "description" is "A ticket from the e2e suite."

  @e2e @api @REQ-5
  Scenario: A caller reads a ticket that does not exist
    Given I am signed in as the admin
    When I send a GET request to "/api/tickets/2147483647"
    Then the response status is 404
    And the response JSON "code" is "TicketNotFound"

  @e2e @api @REQ-6
  Scenario: The page size limits the list
    Given I have submitted 5 tickets
    When I send a GET request to "/api/tickets?page=1&pageSize=2"
    Then the response status is 200
    And the response JSON array has 2 items

  @e2e @api @REQ-7
  Scenario: Page 2 does not repeat the tickets of page 1
    Given I have submitted 5 tickets
    When I send a GET request to "/api/tickets?page=1&pageSize=2"
    And I remember the ticket ids in the response
    And I send a GET request to "/api/tickets?page=2&pageSize=2"
    Then the response status is 200
    And the response JSON array has 2 items
    And none of the remembered ticket ids is in the response

  @e2e @api @REQ-8
  Scenario: The status filter lists an in-progress ticket
    Given I have submitted a ticket with subject "E2E: filter by status"
    When I change the submitted ticket to status 2
    Then the response status is 200
    When I send a GET request to "/api/tickets?status=2"
    Then the response status is 200
    And the response JSON array contains the submitted ticket
