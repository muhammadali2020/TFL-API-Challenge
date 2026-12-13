Feature: Users

  Scenario: Count all users whose hair colour is Red
    Given I have counted red-haired users in the unfiltered dataset
    When I filter users by red hair
    Then the API returns status 200
    And the filtered users and total match the independently counted users

  Scenario: Add a user with hair details and a complete address
    Given a new synthetic user with hair and full address details
    When I add that user
    Then the API returns status 201
    And the response contains a generated ID and all the submitted details
