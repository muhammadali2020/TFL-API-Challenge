# TfL Senior Test Analyst | API coding challenge

Nine executable Gherkin scenarios for the public [DummyJSON API](https://dummyjson.com/docs), covering authentication, users, products and carts.

## Run the suite

Install the **.NET 8 SDK**, extract the project and open PowerShell or a VS Code terminal in the folder containing `TfL.Api.Tests.csproj`. Then run:

```powershell
dotnet --version
dotnet test
```

An IDE is not required to run the tests. Network access to NuGet and DummyJSON is required. If the files are on GitHub, the **Actions → API tests** workflow runs them after a push and can also be run manually. Ensure the repository includes the hidden `.github` folder for this workflow.

## What is tested

| Feature | Scenarios |
| --- | --- |
| Auth | Login and retain the access token; use that token to check the current user's ID and name. |
| Users | Compare the red-hair filter with a count from the full unfiltered cohort; add a synthetic user and check the full returned data, including the nested address. |
| Products | Assert the exact iPhone 13 Pro price; fetch only the fifteenth result using `skip=14&limit=1` and check ID, title and price; update product 121's title. |
| Carts | Add five distinct products and independently verify the effective discount percentage; delete a known cart and validate the deletion flag and timestamp. |

## Design decisions

- **C# and HttpClient** keep the HTTP layer small. **Reqnroll** binds Given–When–Then steps to code, with **NUnit** assertions and `dotnet test` as the entry point. The API client handles transport; the bindings express the checks.
- Each scenario has its own state. The current-user scenario logs in independently and uses a bearer header for that request only. The login credentials in the code are DummyJSON's published demo credentials; no personal credentials are needed. New-user details are synthetic.
- The red-hair test independently counts the unfiltered dataset and compares IDs, count, total and colour with the filtered response. The product price and pagination checks intentionally assert the known demo catalogue values; they will flag dataset changes.
- Cart discount is a **percentage**, not the discounted monetary total. The test derives the effective rate as `(total - discountedTotal) / total * 100` and compares it with the rate calculated independently from catalogue prices and per-item rates. Live add-cart responses may expose whole-unit `discountedPrice` rather than the documented cents-based line `discountedTotal`; the test validates the observed representation and its rounding explicitly. The rates are not added together: a price-weighted rate represents the whole cart.
- DummyJSON simulates writes. Tests validate the immediate result, without expecting later reads to retain updates or deletes. The last item says “Delete a Card” under Cart; this is interpreted as **delete a cart**.
- The public API is the default. Set `DUMMYJSON_BASE_URL` only if you intentionally want to point the suite at a compatible test endpoint.

## AI disclosure

OpenAI ChatGPT was used to generate this project, including the C# client and step bindings, the Gherkin features, the workflow and this README.
