# Waltrack .NET SDK

The official .NET SDK for the [Waltrack](https://www.waltrack.dev) Walmart price tracking API.

Track Walmart prices and products with a scheduled watchlist, price history and alerts.

The SDK exposes **9 typed async methods**, one per documented endpoint (with `required` properties checked at compile time), plus `ClearTargetPriceAsync` and a generic `RequestAsync`.

## Requirements

- .NET 8 or newer

## Installation

```sh
dotnet add package Waltrack
```

## Get your API key

[Sign up for Waltrack](https://www.waltrack.dev/signup) or sign in, then copy your API key from the [dashboard](https://www.waltrack.dev/app). `new WaltrackClient()` reads the `WALTRACK_API_KEY` environment variable.

## Quick start

```csharp
using Waltrack;

using var client = new WaltrackClient();
var response = await client.SearchWalmartAsync(new SearchWalmartParams { Query = "air fryer" });
Console.WriteLine(response.Json);
```

Parameter classes mirror the [API reference](https://www.waltrack.dev/docs). Use `response.Deserialize<MyType>()` to map the JSON onto your own types.

## HTTP methods

Each method uses the HTTP verb of its endpoint. `GET` and `DELETE` send parameters in the query string; `POST` and `PATCH` send them as a JSON body, except `wait` on `/products/{id}/check`, which stays in the query string. Null values are never sent: to remove a product's target price, call `ClearTargetPriceAsync(id)`, which sends `{"target_price": null}`.

## Any endpoint

```csharp
var response = await client.RequestAsync("GET", "/account");
```

## Errors

```csharp
try
{
    await client.SearchWalmartAsync(new SearchWalmartParams { Query = "air fryer" });
}
catch (WaltrackApiException exception)
{
    Console.Error.WriteLine($"{exception.StatusCode} {exception.ErrorCode}: {exception.Message}");
}
```

`ErrorCode` is the API's `error.code` (such as `insufficient_credits`, `product_limit` or `not_found`), or null when the body has none.

| Exception | When |
| --- | --- |
| `WaltrackConfigurationException` | Missing API key, invalid options or unsupported method. |
| `WaltrackSerializationException` | A required parameter is missing or a value can't be sent. |
| `WaltrackTransportException` | Network failure or timeout. |
| `WaltrackApiException` | Non-2xx status (`StatusCode`, `ErrorMessage`, `ErrorCode`, `ResponseBody`, `RawResponse`). |
| `WaltrackResponseDecodingException` | A success response could not be decoded. |

All of them derive from `WaltrackException`. Caller cancellation surfaces as `OperationCanceledException`.

## Retries

Requests are retried up to 3 times after a network error, a `408`, `500`, `502`, `503` or `504`. Other statuses, such as `400`, `401`, `402`, `404` or `429`, and client-side timeouts are not retried: the API's rate limits last until the hour (or the day) is over, and on the free plan every retry would count as a request. The delay starts at 1 second and grows 1.5× per retry (capped at 30 seconds); a `Retry-After` header wins.

```csharp
using var client = new WaltrackClient(new WaltrackClientOptions { MaxRetries = 5, RetryDelay = TimeSpan.FromMilliseconds(500) });
await client.SearchWalmartAsync(new SearchWalmartParams { Query = "air fryer" }, new RequestOptions { MaxRetries = 0 }); // one request without retries
```

## Batch requests

`BatchAsync` runs a function per item with at most 10 in flight (`concurrency`) and returns one `BatchResult` per item, in input order. A failing item never stops the others.

```csharp
string[] inputs = { "air fryer", "wireless earbuds", "robot vacuum" };
var results = await client.BatchAsync(inputs, (value, ct) =>
    client.SearchWalmartAsync(new SearchWalmartParams { Query = value }, cancellationToken: ct), concurrency: 5);
foreach (var result in results)
{
    if (result.Ok)
    {
        Console.WriteLine(result.Value!.Json);
    }
    else
    {
        Console.Error.WriteLine($"{inputs[result.Index]}: {result.Error!.Message}");
    }
}
```

| Constant | Default | Description |
| --- | --- | --- |
| `WaltrackClient.DefaultConcurrency` | `10` | Tasks run at the same time by batch |
| `WaltrackClient.DefaultTimeout` | `TimeSpan.FromSeconds(120)` | Request timeout |
| `WaltrackClient.MaxRetries` | `3` | Retry attempts after a network error, a 408/5xx |
| `WaltrackClient.RetryBackoffFactor` | `1.5` | Exponential backoff multiplier |
| `WaltrackClient.DefaultRetryDelay` | `TimeSpan.FromSeconds(1)` | Delay before the first retry |

## Configuration

```csharp
using var client = new WaltrackClient(new WaltrackClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("WALTRACK_API_KEY"),
    Timeout = TimeSpan.FromSeconds(60), // default 120 s
    HttpClient = myHttpClient,           // optional, you keep ownership
});
```

## Endpoints

9 methods, generated from the [OpenAPI document](https://www.waltrack.dev/openapi.json), plus `ClearTargetPriceAsync`.

| Method | HTTP | Description |
| --- | --- | --- |
| `CheckProductAsync` | POST `/products/{id}/check` | Asks for a check right away (1 credit), at most once per 5 minutes; earlier calls return the product unchanged. A paused product has to be… |
| `ClearTargetPriceAsync` | PATCH `/products/{id}` | Removes the product's target price (sends `{"target_price": null}`). |
| `DeleteProductAsync` | DELETE `/products/{id}` | Removes the product and its price history. |
| `GetAccountAsync` | GET `/account` | Your plan, the credits left (monthly allowance and packs), how many products you track and the credits they use per month, the credits each… |
| `GetItemHistoryAsync` | GET `/history` | Every price Waltrack read for an item ID on a marketplace over the period, whoever tracks it, oldest first, with the lowest, highest and av… |
| `GetProductAsync` | GET `/products/{id}` | The product's latest state and every price read of the period, oldest first. The history covers every read of this item ID on this marketpl… |
| `ListProductsAsync` | GET `/products` | Your watchlist, newest first, with each product's latest state and its recent prices (trend). Filter with item_id (and marketplace) to know… |
| `SearchWalmartAsync` | GET `/search` | Walmart search results (sponsored included), to find the item ID of a product. Free, limited to 30 searches per hour. |
| `TrackProductAsync` | POST `/products` | Adds an item ID, a Walmart link or a short link (walmrt.us) to your watchlist. The first check runs in the background within seconds (check… |
| `UpdateProductAsync` | PATCH `/products/{id}` | Target price, drop alerts, check interval, or pause. Send only what changes. On the free plan, alerts (price drop, back in stock, target pr… |

## All Waltrack SDKs

| SDK | Package | Install |
| --- | --- | --- |
| Node.js | [`@waltrack/sdk`](https://www.npmjs.com/package/@waltrack/sdk) | `npm install @waltrack/sdk` |
| Python | [`waltrack`](https://pypi.org/project/waltrack/) | `pip install waltrack` |
| Go | [`waltrack-go`](https://pkg.go.dev/github.com/waltrack/waltrack-go) | `go get github.com/waltrack/waltrack-go` |
| .NET | [`Waltrack`](https://www.nuget.org/packages/Waltrack) | `dotnet add package Waltrack` |
| Ruby | [`waltrack`](https://rubygems.org/gems/waltrack) | `gem install waltrack` |
| PHP | [`waltrack/sdk`](https://packagist.org/packages/waltrack/sdk) | `composer require waltrack/sdk` |
| Java | [`waltrack-java`](https://github.com/waltrack/waltrack-java) | build from source, see its README |
| CLI | [`@waltrack/cli`](https://www.npmjs.com/package/@waltrack/cli) | `npm install -g @waltrack/cli` |
| MCP server | [`@waltrack/mcp`](https://www.npmjs.com/package/@waltrack/mcp) | `npx -y @waltrack/mcp` |

## Trademarks

Walmart® is a registered trademark of Walmart Apollo, LLC. Waltrack is not affiliated with, endorsed or sponsored by Walmart.

## License

MIT — see [LICENSE](LICENSE).
