Feature: Products

  Scenario: Check the listed price of the iPhone 13 Pro
    When I search for "iPhone 13 Pro"
    Then the API returns status 200
    And the exact product "iPhone 13 Pro" costs 1099.99

  Scenario: Retrieve only the fifteenth product using pagination
    When I request one product after skipping 14
    Then the API returns status 200
    And the response contains only product 15 "Wooden Bathroom Sink With Mirror" at 799.99

  Scenario: Update the title of product 121
    When I update product 121 to title "Updated title for product 121"
    Then the API returns status 200
    And product 121 has title "Updated title for product 121" in the response
