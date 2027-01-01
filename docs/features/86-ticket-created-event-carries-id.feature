Feature: The ticket created event carries the ticket id
  A consumer of the created event must be able to find the ticket.
  The event is raised after the insert gives the id, and it is dispatched after the save.

  @unit @REQ-1
  Scenario: Creating a ticket raises no event
    When a ticket is created with valid input
    Then the ticket is open
    And the ticket has raised no domain event

  @unit @REQ-2
  Scenario: Submitting a saved ticket raises the created event with its id
    Given a new ticket that the repository saved with id 17
    When the ticket is submitted
    Then the submission succeeds
    And the ticket raises one created event
    And the created event has ticket id 17
    And the created event has the subject, priority and community of the ticket

  @unit @REQ-3
  Scenario: Submitting a ticket that is not saved is rejected
    Given a new ticket that has no saved id
    When the ticket is submitted
    Then the submission fails with a validation error on "Id"
    And the ticket has raised no domain event

  @unit @REQ-4
  Scenario: A ticket cannot be submitted twice
    Given a new ticket that the repository saved with id 17
    And the ticket was submitted once
    When the ticket is submitted again
    Then the submission fails with a validation error on "Status"
    And the ticket raises no further domain event

  @unit @REQ-5
  Scenario: Submitting a ticket dispatches the created event with the saved id
    Given the repository will save the next ticket with id 42
    When a member submits a valid ticket
    Then the result is the id 42
    And one created event is dispatched after the save
    And the dispatched created event has ticket id 42

  @unit @REQ-6
  Scenario: A contact message dispatches the created event with the saved id
    Given the repository will save the next ticket with id 10
    When a visitor sends a valid contact message
    Then the contact result has ticket id 10
    And one created event is dispatched after the save
    And the dispatched created event has ticket id 10

  @unit @REQ-7
  Scenario: A failed save dispatches no created event
    Given saving changes will fail
    When a member submits a valid ticket
    Then the submission fails
    And no created event is dispatched
