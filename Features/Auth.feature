Feature: Authentication

  Scenario: Authenticate the public demo user and store the access token
    Given the public demo account
    When I authenticate
    Then the API returns status 200
    And the access token is stored

  Scenario: Read the identity of the authenticated user
    Given I have authenticated the public demo account
    When I request the authenticated user's profile
    Then the API returns status 200
    And the profile identifies user 1 "Emily" "Johnson"
