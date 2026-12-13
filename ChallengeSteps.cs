using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using NUnit.Framework;
using Reqnroll;

namespace TfL.Api.Tests;

[Binding]
public sealed class ChallengeSteps
{
    private ApiResponse? _response;
    private string? _token;
    private Dictionary<int, (decimal Price, decimal Rate, int Quantity)> _items = new();
    private int[] _redIds = [];
    private int _pageOffset;
    private JsonObject? _newUser;
    private const int UserId = 1;

    private JsonNode Data => (_response ?? throw new InvalidOperationException("No API request made.")).Data;
    private static int Int(JsonNode? n) => n!.GetValue<int>();
    private static decimal Money(JsonNode? n) => n!.GetValue<decimal>();
    private static string Str(JsonNode? n) => n!.GetValue<string>();
    private static decimal Round(decimal n) => Math.Round(n, 2, MidpointRounding.AwayFromZero);

    [Given("the public demo account")]
    public void UseDemoAccount() { } // The documented public account is selected in Authenticate.

    [When("I authenticate")]
    public async Task Authenticate()
    {
        _response = await ApiClient.SendAsync(HttpMethod.Post, "auth/login",
            new { username = "emilys", password = "emilyspass", expiresInMins = 30 });
        _token = _response.Json?["accessToken"]?.GetValue<string>();
    }

    [Given("I have authenticated the public demo account")]
    public async Task HaveAuthenticated()
    {
        await Authenticate();
        CheckStatus(200);
        TokenStored();
    }

    [Then("the access token is stored")]
    public void TokenStored() => Assert.That(_token, Is.Not.Null.And.Not.Empty);

    [When("I request the authenticated user's profile")]
    public async Task CurrentUser() =>
        _response = await ApiClient.SendAsync(HttpMethod.Get, "auth/me", bearer: _token);

    [Then("the profile identifies user {int} {string} {string}")]
    public void Profile(int id, string first, string last)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Int(Data["id"]), Is.EqualTo(id));
            Assert.That(Str(Data["firstName"]), Is.EqualTo(first));
            Assert.That(Str(Data["lastName"]), Is.EqualTo(last));
        });
    }

    [Given("I have counted red-haired users in the unfiltered dataset")]
    public async Task CountRedIndependently()
    {
        _response = await ApiClient.SendAsync(HttpMethod.Get, "users?limit=0&select=id,hair");
        CheckStatus(200);
        var users = Data["users"]!.AsArray();
        Assert.That(users.Count, Is.EqualTo(Int(Data["total"])), "The counting source must be the full dataset.");
        _redIds = users.Where(u => Str(u!["hair"]!["color"]) == "Red")
                       .Select(u => Int(u!["id"])).ToArray();
        Assert.That(_redIds, Is.Not.Empty, "The demo data should contain a red-haired cohort.");
    }

    [When("I filter users by red hair")]
    public async Task FilterRed() =>
        _response = await ApiClient.SendAsync(HttpMethod.Get, "users/filter?key=hair.color&value=Red&limit=0&select=id,hair");

    [Then("the filtered users and total match the independently counted users")]
    public void VerifyRed()
    {
        var users = Data["users"]!.AsArray();
        Assert.Multiple(() =>
        {
            Assert.That(users.Count, Is.EqualTo(_redIds.Length));
            Assert.That(Int(Data["total"]), Is.EqualTo(_redIds.Length));
            Assert.That(users.Select(u => Int(u!["id"])), Is.EquivalentTo(_redIds));
            Assert.That(users.Select(u => Str(u!["hair"]!["color"])), Is.All.EqualTo("Red"));
        });
    }

    [Given("a new synthetic user with hair and full address details")]
    public void NewUser() => _newUser = JsonSerializer.SerializeToNode(new
    {
        firstName = "Robin", lastName = "Taylor", age = 31, gender = "female",
        hair = new { color = "Red", type = "Straight" },
        address = new
        {
            address = "10 Test Lane", city = "London", state = "Greater London",
            stateCode = "LND", postalCode = "SW1A 1AA", country = "United Kingdom",
            coordinates = new { lat = 51.5074m, lng = -0.1278m }
        }
    })!.AsObject();

    [When("I add that user")]
    public async Task AddUser() =>
        _response = await ApiClient.SendAsync(HttpMethod.Post, "users/add", _newUser);

    [Then("the response contains a generated ID and all the submitted details")]
    public void VerifyNewUser()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Int(Data["id"]), Is.Positive);
            foreach (var (key, expected) in _newUser!)
                Assert.That(JsonNode.DeepEquals(Data[key], expected), Is.True, $"Response field '{key}' should echo the submitted data.");
        });
    }

    [When("I search for {string}")]
    public async Task SearchProduct(string title) =>
        _response = await ApiClient.SendAsync(HttpMethod.Get,
            $"products/search?q={Uri.EscapeDataString(title)}&limit=0&select=id,title,price");

    [Then(@"^the exact product ""([^""]+)"" costs ([0-9.]+)$")]
    public void VerifyNamedPrice(string title, string price)
    {
        var matches = Data["products"]!.AsArray().Where(p => Str(p!["title"]) == title).ToList();
        Assert.That(matches, Has.Count.EqualTo(1));
        Assert.That(Money(matches[0]!["price"]), Is.EqualTo(decimal.Parse(price, CultureInfo.InvariantCulture)));
    }

    [When("I request one product after skipping {int}")]
    public async Task Paginate(int skip)
    {
        _pageOffset = skip;
        _response = await ApiClient.SendAsync(HttpMethod.Get, $"products?limit=1&skip={skip}&select=id,title,price");
    }

    [Then(@"^the response contains only product (\d+) ""([^""]+)"" at ([0-9.]+)$")]
    public void VerifyPage(int id, string title, string price)
    {
        var products = Data["products"]!.AsArray();
        Assert.That(products, Has.Count.EqualTo(1));
        var p = products[0]!;
        Assert.Multiple(() =>
        {
            Assert.That(Int(Data["skip"]), Is.EqualTo(_pageOffset));
            Assert.That(Int(Data["limit"]), Is.EqualTo(1));
            Assert.That(Int(p["id"]), Is.EqualTo(id));
            Assert.That(Str(p["title"]), Is.EqualTo(title));
            Assert.That(Money(p["price"]), Is.EqualTo(decimal.Parse(price, CultureInfo.InvariantCulture)));
        });
    }

    [When("I update product {int} to title {string}")]
    public async Task UpdateTitle(int id, string title) =>
        _response = await ApiClient.SendAsync(HttpMethod.Put, $"products/{id}", new { title });

    [Then("product {int} has title {string} in the response")]
    public void VerifyUpdatedTitle(int id, string title)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Int(Data["id"]), Is.EqualTo(id));
            Assert.That(Str(Data["title"]), Is.EqualTo(title));
        });
    }

    [Given("five catalogue products with known unit prices and discount rates")]
    public async Task GetCartFixtures()
    {
        _response = await ApiClient.SendAsync(HttpMethod.Get, "products?limit=5&select=id,price,discountPercentage");
        CheckStatus(200);
        var products = Data["products"]!.AsArray();
        Assert.That(products, Has.Count.EqualTo(5));
        foreach (var p in products)
            _items.Add(Int(p!["id"]), (Money(p["price"]), Money(p["discountPercentage"]), 1));
    }

    [When("I add all five products to a cart")]
    public async Task AddCart() =>
        _response = await ApiClient.SendAsync(HttpMethod.Post, "carts/add",
            new { userId = UserId, products = _items.Select(p => new { id = p.Key, quantity = p.Value.Quantity }).ToArray() });

    [Then("the cart discount percentage matches the price-weighted catalogue rates")]
    public void VerifyCartDiscount()
    {
        var lines = Data["products"]!.AsArray();
        Assert.That(lines, Has.Count.EqualTo(5));
        Assert.That(lines.Select(p => Int(p!["id"])), Is.EquivalentTo(_items.Keys));
        var expectedTotal = _items.Values.Sum(p => p.Price * p.Quantity);
        // The live add-cart endpoint returns whole-unit discountedPrice values.
        // The documented alternative is a discountedTotal line value rounded to cents.
        var wholeUnitLines = lines.All(p => p!["discountedPrice"] is not null);
        var centLines = lines.All(p => p!["discountedTotal"] is not null);
        Assert.That(wholeUnitLines || centLines, Is.True, "Every cart line must expose a supported discounted amount.");
        decimal ExpectedLine((decimal Price, decimal Rate, int Quantity) p) => wholeUnitLines
            ? Math.Round(p.Price * (1 - p.Rate / 100), 0, MidpointRounding.AwayFromZero) * p.Quantity
            : Round(p.Price * p.Quantity * (1 - p.Rate / 100));
        var expectedNet = _items.Values.Sum(ExpectedLine);
        var expectedRate = 100 * (expectedTotal - expectedNet) / expectedTotal;
        var actualTotal = Money(Data["total"]);
        var actualNet = Money(Data["discountedTotal"]);
        Assert.That(actualTotal, Is.Positive);
        var actualRate = 100 * (actualTotal - actualNet) / actualTotal;
        Assert.Multiple(() =>
        {
            Assert.That(Int(Data["id"]), Is.Positive);
            Assert.That(Int(Data["userId"]), Is.EqualTo(UserId));
            Assert.That(Int(Data["totalProducts"]), Is.EqualTo(5));
            Assert.That(Int(Data["totalQuantity"]), Is.EqualTo(_items.Values.Sum(p => p.Quantity)));
            Assert.That(actualTotal, Is.EqualTo(expectedTotal));
            // The API may round each line and/or the aggregate. Allow a few cents.
            Assert.That(actualNet, Is.EqualTo(expectedNet).Within(0.03m));
            Assert.That(actualRate, Is.EqualTo(expectedRate).Within(0.05m), "Effective cart discount in percentage points.");
            foreach (var line in lines)
            {
                var item = _items[Int(line!["id"])];
                Assert.That(Int(line["quantity"]), Is.EqualTo(item.Quantity));
                Assert.That(Money(line["price"]), Is.EqualTo(item.Price));
                Assert.That(Money(line["discountPercentage"]), Is.EqualTo(item.Rate));
                var actualLineNet = wholeUnitLines
                    ? Money(line["discountedPrice"]) * item.Quantity
                    : Money(line["discountedTotal"]);
                Assert.That(actualLineNet, Is.EqualTo(ExpectedLine(item)).Within(wholeUnitLines ? 0m : 0.01m));
            }
        });
    }

    [Given("cart {int} exists")]
    public async Task ExistingCart(int id)
    {
        _response = await ApiClient.SendAsync(HttpMethod.Get, $"carts/{id}");
        CheckStatus(200);
        Assert.That(Int(Data["id"]), Is.EqualTo(id));
    }

    [When("I delete cart {int}")]
    public async Task DeleteCart(int id) =>
        _response = await ApiClient.SendAsync(HttpMethod.Delete, $"carts/{id}");

    [Then("cart {int} is marked as deleted with a valid timestamp")]
    public void VerifyDeleted(int id)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Int(Data["id"]), Is.EqualTo(id));
            Assert.That(Data["isDeleted"]!.GetValue<bool>(), Is.True);
            Assert.That(DateTimeOffset.TryParse(Str(Data["deletedOn"]), CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _), Is.True);
        });
    }

    [Then("the API returns status {int}")]
    public void CheckStatus(int status)
    {
        Assert.That(_response, Is.Not.Null, "No API response to check.");
        Assert.That(_response!.Status, Is.EqualTo(status), _response.Request);
        Assert.That(_response.Json, Is.Not.Null, $"{_response.Request} must return a JSON payload.");
    }
}
