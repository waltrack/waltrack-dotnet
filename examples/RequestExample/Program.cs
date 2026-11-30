using Waltrack;

using var client = new WaltrackClient(); // reads WALTRACK_API_KEY
try
{
    var response = await client.RequestAsync("GET", "/account");
    Console.WriteLine(response.Text);
}
catch (WaltrackApiException exception)
{
    Console.Error.WriteLine($"HTTP {exception.StatusCode}: {exception.Message}");
}
