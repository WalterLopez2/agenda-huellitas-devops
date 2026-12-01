namespace TelcoNet.Sms;

public sealed class TelcoNetException(string message) : Exception(message);

public static class TelcoNetClient
{
    public static TimeSpan Latencia { get; set; } = TimeSpan.FromSeconds(2);

    public static async Task SendAsync(string msisdn, string body)
    {
        await Task.Delay(Latencia);

        if (Environment.GetEnvironmentVariable("TELCONET_CAIDO") == "1")
            throw new TelcoNetException("TelcoNet no responde (503 Service Unavailable).");

        Console.WriteLine($"[TelcoNet] SMS a +{msisdn}: {body}");
    }
}
