using Waltrack;

using var client = new WaltrackClient(); // reads WALTRACK_API_KEY
var response = await client.SearchWalmartAsync(new SearchWalmartParams { Query = "air fryer" });
Console.WriteLine(response.Json);
