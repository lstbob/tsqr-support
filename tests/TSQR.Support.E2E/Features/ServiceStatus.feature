Feature: Service status
  A caller reads the status of the platform services and the health of the support service.

  @e2e @api @REQ-14
  Scenario: A caller lists the service statuses
    Given I am signed in as the admin
    When I send a GET request to "/api/uptime/services"
    Then the response status is 200
    And the response JSON has "0.name"
    And the response JSON has "0.state"

  @e2e @api @REQ-15
  Scenario: The support service is healthy
    When I send a GET request to "/api/support/health"
    Then the response status is 200
    And the response JSON "status" is "ok"
