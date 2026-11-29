@e2e
Feature: Service health
  The gateway routes the health check to this service.

  @api @REQ-15
  Scenario: The service is healthy
    When I send a GET request to "/api/support/health"
    Then the response status is 200
