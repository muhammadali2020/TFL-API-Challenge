Feature: Carts

  Scenario: Add five products and validate the cart discount percentage
    Given five catalogue products with known unit prices and discount rates
    When I add all five products to a cart
    Then the API returns status 201
    And the cart discount percentage matches the price-weighted catalogue rates

  Scenario: Delete an existing cart
    Given cart 1 exists
    When I delete cart 1
    Then the API returns status 200
    And cart 1 is marked as deleted with a valid timestamp
